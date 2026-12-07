using System;
using System.Collections;
using System.Collections.Generic;
using CodeBot.Audio;
using CodeBot.Core;
using CodeBot.Data;
using CodeBot.Game;
using UnityEngine;

namespace CodeBot.Gameplay
{
    public enum RunState
    {
        Editing,   // jucătorul construiește programul
        Running,   // programul se execută
        Paused,    // execuție în pauză
        Finished   // câștig sau eșec afișat; se așteaptă Reîncearcă / Următorul nivel
    }

    /// <summary>Informații afișate în panoul de eșec.</summary>
    public struct FailInfo
    {
        public FailReason Reason;
        public string Title;
        public string Explanation;
        public int StepNumber;
        public int BlockNumber;
    }

    /// <summary>Informații afișate în panoul de reușită.</summary>
    public struct WinInfo
    {
        public int BlocksUsed;
        public int StepsExecuted;
        public int Attempts;
        public bool IsLastLevel;
        public bool HasNextLevel;
    }

    /// <summary>
    /// Coordonează un nivel: construiește scena, ține programul jucătorului, rulează execuția pas cu pas
    /// și leagă logica (GridSimulator) de prezentare (robot, mecanisme, efecte, UI prin evenimente).
    ///
    /// Fluxul unui pas:
    ///   1. simulatorul calculează rezultatul (sursa de adevăr, determinist);
    ///   2. evenimentele „fizice” (colectare, destinație, laser, cădere, lovire, teleportare, consolă)
    ///      sunt înregistrate în PhysicsEventSync;
    ///   3. robotul se animă, iar trigger-ele/raycast-urile Unity confirmă evenimentele;
    ///   4. la final laserele trec în noua stare, iar evenimentele neconfirmate se aplică ca rezervă.
    /// </summary>
    public class LevelController : MonoBehaviour
    {
        [SerializeField] private GameResources resources;
        [SerializeField] private Transform levelRoot;
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private Light sun;
        [Tooltip("Pentru testare din editor: nivelul încărcat când scena Game e pornită direct (-1 = din GameSession).")]
        [SerializeField] private int editorLevelOverride = -1;

        public static LevelController Current { get; private set; }

        public LevelData Data { get; private set; }
        public LevelLayout Layout { get; private set; }
        public GridSimulator Sim { get; private set; }
        public ProgramModel Program { get; } = new ProgramModel();
        public LevelView View { get; private set; }
        public PhysicsEventSync Sync { get; } = new PhysicsEventSync();
        public int LevelIndex { get; private set; }
        public RunState State { get; private set; } = RunState.Editing;
        public int Attempts { get; private set; }
        public int CollectedShown { get; private set; }
        public float Speed { get; private set; } = 1f;
        public ExecStep? CurrentStep { get; private set; }
        public int CurrentStepNumber { get; private set; }
        public int TotalSteps { get; private set; }
        public bool IsLastLevel => resources != null && LevelIndex == resources.catalog.Count - 1;
        public GameResources Resources => resources;

        public bool CanEdit => State == RunState.Editing;

        public event Action StateChanged;
        public event Action EnergyChanged;
        public event Action<ExecStep> StepStarted;
        public event Action<string, bool> StatusMessage;   // text, isError
        public event Action<ValidationResult> ValidationFailed;
        public event Action<WinInfo> Won;
        public event Action<FailInfo> Failed;
        public event Action WorldReset;

        private Coroutine _run;
        private List<ExecStep> _steps;

        private void Awake()
        {
            Current = this;
            int index = GameSession.CurrentLevelIndex;
#if UNITY_EDITOR
            if (editorLevelOverride >= 0) index = editorLevelOverride;
#endif
            LoadLevel(index);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
            Sync.Applied -= OnEventApplied;
            Time.timeScale = 1f;
        }

        /// <summary>Construiește nivelul. Apelată o singură dată (fiecare nivel reîncarcă scena).</summary>
        public void LoadLevel(int index)
        {
            LevelIndex = Mathf.Clamp(index, 0, resources.catalog.Count - 1);
            Data = resources.catalog.Get(LevelIndex);
            Layout = Data.BuildLayout();
            Sim = new GridSimulator(Layout);
            Sync.Applied -= OnEventApplied;
            Sync.Applied += OnEventApplied;
            View = LevelBuilder.Build(Data, Layout, resources, levelRoot != null ? levelRoot : transform, Sync);
            ApplyTheme(resources.Theme(Data.zone));
            if (cameraRig != null) cameraRig.Frame(View.Bounds, true);
            ResetWorld();
        }

        // ------------------------------------------------------------------ editare program

        public bool TryInsert(CommandType type, int index)
        {
            if (!CanEdit || !Data.Allows(type)) return false;
            return Program.Insert(type, index) >= 0;
        }

        public bool TryRemove(int index) => CanEdit && Program.RemoveAt(index);
        public bool TryRemoveLast() => CanEdit && Program.RemoveLast();

        public bool TryClear()
        {
            if (!CanEdit || Program.Count == 0) return false;
            Program.Clear();
            return true;
        }

        public bool TrySetRepeat(int index, int count) => CanEdit && Program.SetRepeatCount(index, count);

        // ------------------------------------------------------------------ control execuție

        /// <summary>Validează și pornește programul. Nu permite execuții simultane.</summary>
        public bool Execute()
        {
            if (State != RunState.Editing || _run != null) return false;
            var v = Program.Validate(Data.allowedCommands, Data.blockLimit);
            if (!v.IsValid)
            {
                AudioManager.Play(Sfx.Error);
                ValidationFailed?.Invoke(v);
                StatusMessage?.Invoke(v.Message, true);
                return false;
            }
            ResetWorld();
            Attempts++;
            _steps = ProgramCompiler.Compile(Program);
            TotalSteps = _steps.Count;
            Sync.ResetCounters();
            SetState(RunState.Running);
            AudioManager.Play(Sfx.Run);
            _run = StartCoroutine(RunProgram());
            return true;
        }

        public void TogglePause()
        {
            if (State == RunState.Running) SetPaused(true);
            else if (State == RunState.Paused) SetPaused(false);
        }

        public void SetPaused(bool paused)
        {
            if (State != RunState.Running && State != RunState.Paused) return;
            SetState(paused ? RunState.Paused : RunState.Running);
            if (View.Robot != null) View.Robot.Paused = paused;
            StatusMessage?.Invoke(paused ? "Execuție în pauză." : "Execuția continuă.", false);
        }

        /// <summary>Oprește execuția (dacă rulează) și readuce nivelul la starea inițială. Programul se păstrează.</summary>
        public void StopAndReset()
        {
            if (_run != null)
            {
                StopCoroutine(_run);
                _run = null;
            }
            ResetWorld();
            SetState(RunState.Editing);
            StatusMessage?.Invoke("Nivel resetat. Programul a fost păstrat.", false);
        }

        /// <summary>Reîncearcă după eșec: aceeași acțiune ca resetarea (programul rămâne pentru corectare).</summary>
        public void Retry() => StopAndReset();

        public void SetSpeed(float speed)
        {
            Speed = Mathf.Clamp(speed, 0.5f, 4f);
            if (View.Robot != null) View.Robot.SpeedMultiplier = Speed;
            StateChanged?.Invoke();
        }

        private void SetState(RunState s)
        {
            State = s;
            StateChanged?.Invoke();
        }

        // ------------------------------------------------------------------ resetare

        /// <summary>Readuce robotul, colectabilele, porțile, podurile, laserele și consolele la starea inițială.</summary>
        public void ResetWorld()
        {
            Sync.Clear();                // niciun trigger nu mai este acceptat în timpul resetării
            Sim.Reset();
            CurrentStep = null;
            CurrentStepNumber = 0;
            CollectedShown = 0;
            if (View.Robot != null)
            {
                View.Robot.Paused = false;
                View.Robot.SpeedMultiplier = Speed;
                View.Robot.Place(Layout.Start, Layout.StartDirection);
            }
            foreach (var e in View.Energy.Values) e.ResetView();
            foreach (var kv in View.Gates) kv.Value.SetOpen(Sim.IsGateOpen(kv.Key), true);
            foreach (var kv in View.Bridges) kv.Value.SetExtended(Sim.IsBridgeExtended(kv.Key), true);
            foreach (var c in View.Consoles.Values) c.ResetView();
            if (View.Goal != null)
            {
                View.Goal.ResetView();
                View.Goal.SetUnlocked(Layout.EnergyCells.Count == 0);
            }
            UpdateLasers(0);
            Physics.SyncTransforms();
            EnergyChanged?.Invoke();
            WorldReset?.Invoke();
        }

        private void UpdateLasers(int t)
        {
            foreach (var kv in View.Lasers)
            {
                bool active = Sim.IsLaserActive(kv.Key, t);
                bool next = Sim.IsLaserActive(kv.Key, t + 1);
                kv.Value.SetState(active, next);
            }
        }

        /// <summary>Timpul curent al simulării (folosit de bara de ritm a laserelor).</summary>
        public int SimTime => Sim != null ? Sim.Time : 0;

        // ------------------------------------------------------------------ execuție

        private float StepDuration => RobotView.BaseMoveDuration;

        private IEnumerator RunProgram()
        {
            for (int i = 0; i < _steps.Count; i++)
            {
                yield return WaitWhilePaused();
                var step = _steps[i];
                CurrentStep = step;
                CurrentStepNumber = i + 1;
                StepStarted?.Invoke(step);

                var outcome = Sim.Step(step.Command);
                yield return PlayStep(outcome);

                if (outcome.Result == StepResult.Win)
                {
                    yield return HandleWin(i + 1);
                    _run = null;
                    yield break;
                }
                if (outcome.Result == StepResult.Fail)
                {
                    yield return HandleFail(outcome.Reason, i + 1, step.BlockIndex + 1);
                    _run = null;
                    yield break;
                }
                yield return View.Robot.Wait(0.05f);
            }
            // programul s-a terminat fără câștig
            yield return HandleFail(Sim.EndOfProgramReason(), 0, 0);
            _run = null;
        }

        private IEnumerator WaitWhilePaused()
        {
            while (State == RunState.Paused) yield return null;
        }

        /// <summary>Așteaptă confirmarea fizică a unui eveniment; după timeout îl aplică ca rezervă.</summary>
        private IEnumerator WaitFor(SimEventType type, float timeout)
        {
            float t = 0f;
            while (Sync.IsPending(type) && t < timeout)
            {
                if (State != RunState.Paused) t += Time.deltaTime;
                yield return null;
            }
            Sync.Force(type);
        }

        private IEnumerator WaitForAll(float timeout)
        {
            float t = 0f;
            while (!Sync.AllDone && t < timeout)
            {
                if (State != RunState.Paused) t += Time.deltaTime;
                yield return new WaitForFixedUpdate();
            }
            Sync.ForceAll();
        }

        private IEnumerator PlayStep(StepOutcome o)
        {
            Sync.Begin(o);
            var robot = View.Robot;
            float d = StepDuration;

            switch (o.Command)
            {
                case CommandType.TurnLeft:
                case CommandType.TurnRight:
                    AudioManager.Play(Sfx.Turn);
                    yield return robot.Turn(o.ToDir, d * 0.8f);
                    break;

                case CommandType.Wait:
                    AudioManager.Play(Sfx.Wait);
                    yield return robot.Wait(d * 0.8f);
                    break;

                case CommandType.Interact:
                    robot.PlayInteract();
                    yield return robot.Wait(d * 0.45f);
                    if (o.TryGet(SimEventType.Interacted, out var ie))
                    {
                        // Raycast real spre consola din față; confirmă evenimentul dacă lovește consola așteptată
                        var console = robot.RaycastConsole();
                        if (console != null) Sync.Report(SimEventType.Interacted, console.Cell);
                        Sync.Force(SimEventType.Interacted);
                    }
                    else if (o.Has(SimEventType.InteractRefused))
                    {
                        AudioManager.Play(Sfx.Error);
                        StatusMessage?.Invoke("Consola refuză: poarta s-ar închide peste robot.", true);
                    }
                    else
                    {
                        AudioManager.Play(Sfx.Error, 0.8f);
                        StatusMessage?.Invoke("Nu există nicio consolă în fața robotului – pasul a fost consumat.", false);
                    }
                    yield return robot.Wait(d * 0.5f);
                    if (o.Has(SimEventType.Fall))
                    {
                        robot.StartFalling();
                        yield return WaitFor(SimEventType.Fall, 1.6f);
                    }
                    break;

                case CommandType.Forward:
                case CommandType.Jump:
                    yield return PlayMovement(o, d);
                    break;
            }

            // finalul pasului: laserele trec în starea t+1
            UpdateLasers(o.TimeAfter);
            // trigger-ele (colectare, destinație, laser) au la dispoziție câteva cadre de fizică
            yield return WaitForAll(0.4f);
        }

        private IEnumerator PlayMovement(StepOutcome o, float d)
        {
            var robot = View.Robot;
            bool isJump = o.Command == CommandType.Jump;

            if (o.TryGet(SimEventType.Bump, out var bump))
            {
                AudioManager.Play(isJump ? Sfx.Jump : Sfx.Move);
                yield return robot.Bump(GridSpace.ToWorld(bump.Cell), d * 1.2f, isJump);
                yield return WaitFor(SimEventType.Bump, 0.3f);
                yield break;
            }

            Vector2Int dest = o.ToPos;
            if (o.TryGet(SimEventType.Moved, out var mv)) dest = mv.Cell;
            if (o.TryGet(SimEventType.Jumped, out var jp)) dest = jp.Cell;
            bool teleport = o.TryGet(SimEventType.Teleported, out var tp);
            // robotul lovit de laser în timpul mișcării se oprește în fascicul
            if (o.Reason == FailReason.Laser && !teleport && o.ToPos != dest) dest = o.ToPos;

            if (isJump)
            {
                AudioManager.Play(Sfx.Jump);
                yield return robot.JumpTo(GridSpace.ToWorld(dest), d * 1.35f);
                AudioManager.Play(Sfx.Land);
            }
            else
            {
                AudioManager.Play(Sfx.Move);
                yield return robot.MoveTo(GridSpace.ToWorld(dest), d);
            }

            if (teleport)
            {
                yield return WaitFor(SimEventType.Teleported, 0.3f);
                yield return robot.TeleportOut(0.22f);
                Spawn(resources.teleportFx, GridSpace.ToWorld(tp.Cell2, 0.1f));
                yield return robot.TeleportIn(GridSpace.ToWorld(tp.Cell2), 0.28f);
            }

            if (o.Has(SimEventType.Fall))
            {
                robot.StartFalling();
                yield return WaitFor(SimEventType.Fall, 1.6f);
            }
        }

        // ------------------------------------------------------------------ aplicarea evenimentelor

        /// <summary>Prezentarea unui eveniment confirmat (de fizică sau ca rezervă). Apelată o singură dată.</summary>
        private void OnEventApplied(SimEvent ev, bool viaPhysics)
        {
            var robot = View.Robot;
            switch (ev.Type)
            {
                case SimEventType.Collected:
                    if (View.Energy.TryGetValue(ev.Cell, out var energy)) energy.Collect();
                    Spawn(resources.collectFx, GridSpace.ToWorld(ev.Cell, 0.5f));
                    AudioManager.Play(Sfx.Collect, 1f + 0.08f * CollectedShown);
                    CollectedShown++;
                    if (View.Goal != null && CollectedShown >= Layout.EnergyCells.Count) View.Goal.SetUnlocked(true);
                    EnergyChanged?.Invoke();
                    break;

                case SimEventType.GoalReached:
                    if (View.Goal != null) View.Goal.Celebrate();
                    break;

                case SimEventType.LaserHit:
                    Spawn(resources.sparksFx, robot.transform.position + Vector3.up * 0.6f);
                    AudioManager.Play(Sfx.LaserZap);
                    robot.SetEyes(new Color(1f, 0.2f, 0.1f));
                    break;

                case SimEventType.Fall:
                {
                    bool water = Layout.InBounds(ev.Cell) && Layout[ev.Cell].Kind == CellKind.Water
                                 || (resources.Theme(Data.zone) != null && resources.Theme(Data.zone).waterBelow);
                    if (water)
                    {
                        Spawn(resources.splashFx, GridSpace.ToWorld(ev.Cell, -0.3f));
                        AudioManager.Play(Sfx.Splash);
                    }
                    else AudioManager.Play(Sfx.Fail, 0.7f);
                    break;
                }

                case SimEventType.Bump:
                {
                    Vector3 at = robot.Bumper != null && viaPhysics ? robot.Bumper.LastHitPoint : GridSpace.ToWorld(ev.Cell, 0.5f);
                    Spawn(resources.sparksFx, at);
                    AudioManager.Play(Sfx.Bump);
                    if (cameraRig != null) cameraRig.Shake(0.12f);
                    break;
                }

                case SimEventType.Teleported:
                    Spawn(resources.teleportFx, GridSpace.ToWorld(ev.Cell, 0.1f));
                    AudioManager.Play(Sfx.Teleport);
                    break;

                case SimEventType.Interacted:
                    if (View.Consoles.TryGetValue(ev.Cell, out var console)) console.Activate();
                    Spawn(resources.activateFx, GridSpace.ToWorld(ev.Cell, 1f));
                    AudioManager.Play(Sfx.Interact);
                    AudioManager.Play(Sfx.Mechanism);
                    // actualizează mecanismele grupului comutat, după starea din simulator
                    foreach (var kv in View.Gates)
                        if (Layout[kv.Key].Group == ev.Group) kv.Value.SetOpen(Sim.IsGateOpen(kv.Key), false);
                    foreach (var kv in View.Bridges)
                        if (Layout[kv.Key].Group == ev.Group) kv.Value.SetExtended(Sim.IsBridgeExtended(kv.Key), false);
                    break;
            }
        }

        private void Spawn(GameObject fx, Vector3 at)
        {
            if (fx == null) return;
            var go = Instantiate(fx, at, Quaternion.identity, View.Root);
            Destroy(go, 3f);
        }

        // ------------------------------------------------------------------ final

        private IEnumerator HandleWin(int stepsExecuted)
        {
            SetState(RunState.Finished);
            View.Robot.PlaySuccess();
            Spawn(resources.successFx, GridSpace.ToWorld(Layout.Goal, 0.3f));
            AudioManager.Play(IsLastLevel ? Sfx.GameComplete : Sfx.Success);
            SaveSystem.MarkCompleted(LevelIndex, Program.CountedBlocks);
            yield return View.Robot.Wait(1.3f);
            Won?.Invoke(new WinInfo
            {
                BlocksUsed = Program.CountedBlocks,
                StepsExecuted = stepsExecuted,
                Attempts = Attempts,
                IsLastLevel = IsLastLevel,
                HasNextLevel = LevelIndex + 1 < resources.catalog.Count
            });
        }

        private IEnumerator HandleFail(FailReason reason, int stepNumber, int blockNumber)
        {
            SetState(RunState.Finished);
            View.Robot.PlayFail();
            AudioManager.Play(Sfx.Fail);
            yield return View.Robot.Wait(0.9f);
            Failed?.Invoke(new FailInfo
            {
                Reason = reason,
                Title = FailText.Title(reason),
                Explanation = FailText.Explain(reason, stepNumber, blockNumber, Sim.CollectedCount, Sim.EnergyTotal),
                StepNumber = stepNumber,
                BlockNumber = blockNumber
            });
        }

        // ------------------------------------------------------------------ atmosfera zonei

        private void ApplyTheme(ZoneTheme theme)
        {
            if (theme == null) return;
            if (theme.skybox != null) RenderSettings.skybox = theme.skybox;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = theme.ambientSky;
            RenderSettings.ambientEquatorColor = theme.ambientEquator;
            RenderSettings.ambientGroundColor = theme.ambientGround;
            RenderSettings.fog = theme.fog;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = theme.fogColor;
            RenderSettings.fogStartDistance = theme.fogStart;
            RenderSettings.fogEndDistance = theme.fogEnd;
            if (sun != null)
            {
                sun.color = theme.sunColor;
                sun.intensity = theme.sunIntensity;
                sun.transform.rotation = Quaternion.Euler(theme.sunEuler);
                RenderSettings.sun = sun;
            }
            if (cameraRig != null) cameraRig.SetBackground(theme.cameraBackground);
        }
    }
}
