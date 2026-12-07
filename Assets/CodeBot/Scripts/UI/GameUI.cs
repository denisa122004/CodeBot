using CodeBot.Audio;
using CodeBot.Core;
using CodeBot.Data;
using CodeBot.Game;
using CodeBot.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBot.UI
{
    /// <summary>
    /// Interfața scenei de joc: HUD-ul de sus (nivel, zonă, obiectiv, energie, încercări),
    /// panourile modale (prezentare, reușită, eșec, pauză, ajutor, final de joc) și legarea lor
    /// la evenimentele din LevelController.
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        [SerializeField] private LevelController controller;
        [SerializeField] private CameraRig cameraRig;
        [SerializeField] private ProgramPanelUI programPanel;
        [SerializeField] private LaserTimelineUI laserTimeline;

        [Header("HUD")]
        [SerializeField] private RectTransform topBar;
        [SerializeField] private RectTransform rightPanel;
        [SerializeField] private RectTransform bottomLeft;
        [SerializeField] private TMP_Text zoneText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text objectiveText;
        [SerializeField] private TMP_Text energyText;
        [SerializeField] private TMP_Text attemptsText;
        [SerializeField] private TMP_Text stepText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button helpButton;
        [SerializeField] private Button hintButton;

        [Header("Prezentare nivel")]
        [SerializeField] private OverlayPanel introPanel;
        [SerializeField] private TMP_Text introZone;
        [SerializeField] private TMP_Text introTitle;
        [SerializeField] private TMP_Text introObjective;
        [SerializeField] private TMP_Text introBody;
        [SerializeField] private Button introStart;

        [Header("Reușită")]
        [SerializeField] private OverlayPanel winPanel;
        [SerializeField] private TMP_Text winTitle;
        [SerializeField] private TMP_Text winStats;
        [SerializeField] private Button winNext;
        [SerializeField] private Button winReplay;
        [SerializeField] private Button winMenu;

        [Header("Eșec")]
        [SerializeField] private OverlayPanel failPanel;
        [SerializeField] private TMP_Text failTitle;
        [SerializeField] private TMP_Text failBody;
        [SerializeField] private Button failRetry;
        [SerializeField] private Button failMenu;

        [Header("Pauză")]
        [SerializeField] private OverlayPanel pausePanel;
        [SerializeField] private Button pauseResume;
        [SerializeField] private Button pauseRestart;
        [SerializeField] private Button pauseHelp;
        [SerializeField] private Button pauseMenu;
        [SerializeField] private SettingsPanelUI pauseSettings;

        [Header("Ajutor / indiciu")]
        [SerializeField] private OverlayPanel helpPanel;
        [SerializeField] private TMP_Text helpBody;
        [SerializeField] private Button helpClose;
        [SerializeField] private OverlayPanel hintPanel;
        [SerializeField] private TMP_Text hintBody;
        [SerializeField] private Button hintClose;

        [Header("Finalul jocului")]
        [SerializeField] private OverlayPanel completePanel;
        [SerializeField] private TMP_Text completeBody;
        [SerializeField] private Button completeLevels;
        [SerializeField] private Button completeMenu;

        private float _statusTimer;
        private bool _wasRunningBeforePause;

        public ProgramPanelUI ProgramPanel => programPanel;
        public LevelController Controller => controller;

        private void Start()
        {
            var data = controller.Data;
            zoneText.text = ZoneNames.FullName(data.zone);
            levelText.text = $"Nivelul {data.number}: {data.title}";
            objectiveText.text = data.objective;

            programPanel.Bind(controller);
            if (laserTimeline != null) laserTimeline.Bind(controller);

            controller.EnergyChanged += RefreshHud;
            controller.StateChanged += RefreshHud;
            controller.StepStarted += _ => RefreshHud();
            controller.StatusMessage += ShowStatus;
            controller.Won += OnWon;
            controller.Failed += OnFailed;

            pauseButton.onClick.AddListener(OpenPause);
            helpButton.onClick.AddListener(OpenHelp);
            hintButton.onClick.AddListener(OpenHint);
            hintButton.gameObject.SetActive(!string.IsNullOrEmpty(data.hint));

            introStart.onClick.AddListener(() => { Click(); introPanel.Hide(); });
            winNext.onClick.AddListener(() => { Click(); GameSession.PlayLevel(controller.LevelIndex + 1); });
            winReplay.onClick.AddListener(() => { Click(); winPanel.Hide(); controller.Retry(); });
            winMenu.onClick.AddListener(() => { Click(); GameSession.ReturnToMenu(); });
            failRetry.onClick.AddListener(() => { Click(); failPanel.Hide(); controller.Retry(); });
            failMenu.onClick.AddListener(() => { Click(); GameSession.ReturnToMenu(); });
            pauseResume.onClick.AddListener(ClosePause);
            pauseRestart.onClick.AddListener(() => { Click(); ClosePause(); controller.StopAndReset(); });
            pauseHelp.onClick.AddListener(() => { Click(); OpenHelp(); });
            pauseMenu.onClick.AddListener(() => { Click(); GameSession.ReturnToMenu(); });
            helpClose.onClick.AddListener(() => { Click(); helpPanel.Hide(); });
            hintClose.onClick.AddListener(() => { Click(); hintPanel.Hide(); });
            completeLevels.onClick.AddListener(() => { Click(); GameSession.ReturnToMenu("levels"); });
            completeMenu.onClick.AddListener(() => { Click(); GameSession.ReturnToMenu(); });

            if (helpBody != null) helpBody.text = HelpTexts.GameHelp;
            if (hintBody != null) hintBody.text = data.hint;

            foreach (var p in new[] { winPanel, failPanel, pausePanel, helpPanel, hintPanel, completePanel })
                if (p != null) p.HideImmediate();
            ShowIntro();
            RefreshHud();
            ShowStatus("Construiește programul, apoi apasă „Execută” (Enter).", false);
            UpdateCameraInsets();
        }

        private void OnDestroy()
        {
            if (controller == null) return;
            controller.EnergyChanged -= RefreshHud;
            controller.StateChanged -= RefreshHud;
            controller.StatusMessage -= ShowStatus;
            controller.Won -= OnWon;
            controller.Failed -= OnFailed;
        }

        private static void Click() => AudioManager.Play(Sfx.Click);

        private int _lastW, _lastH;

        private void Update()
        {
            if (Screen.width != _lastW || Screen.height != _lastH) UpdateCameraInsets();
            if (_statusTimer > 0f)
            {
                _statusTimer -= Time.unscaledDeltaTime;
                if (_statusTimer <= 0f && statusText != null) statusText.text = "";
            }
            if (cameraRig != null) cameraRig.InputLocked = OverlayPanel.AnyOpen;
        }

        /// <summary>Spune camerei ce parte din ecran e acoperită de UI, ca harta să fie încadrată în rest.</summary>
        private void UpdateCameraInsets()
        {
            _lastW = Screen.width; _lastH = Screen.height;
            if (cameraRig == null) return;
            Canvas.ForceUpdateCanvases();
            float right = ScreenFraction(rightPanel, true);
            float top = ScreenFraction(topBar, false);
            float bottom = bottomLeft != null && bottomLeft.gameObject.activeInHierarchy ? ScreenFraction(bottomLeft, false) : 0.03f;
            cameraRig.SetInsets(0.02f, right + 0.01f, bottom + 0.01f, top + 0.01f);
        }

        private static float ScreenFraction(RectTransform rt, bool horizontal)
        {
            if (rt == null) return 0f;
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners); // pentru Canvas Screen Space Overlay: coordonate în pixeli
            float size = horizontal ? corners[2].x - corners[0].x : corners[2].y - corners[0].y;
            return Mathf.Clamp01(size / (horizontal ? Screen.width : Screen.height));
        }

        private void RefreshHud()
        {
            int total = controller.Layout.EnergyCells.Count;
            energyText.text = total > 0 ? $"Energie: {controller.CollectedShown} / {total}" : "Energie: –";
            attemptsText.text = $"Încercări: {controller.Attempts}";
            stepText.text = controller.State == RunState.Editing
                ? "Pas: –"
                : $"Pas: {controller.CurrentStepNumber} / {controller.TotalSteps}";
        }

        private void ShowStatus(string text, bool isError)
        {
            if (statusText == null) return;
            statusText.text = text;
            statusText.color = isError ? new Color(1f, 0.5f, 0.45f) : new Color(0.85f, 0.92f, 1f);
            _statusTimer = isError ? 7f : 5f;
        }

        // ------------------------------------------------------------------ panouri

        private void ShowIntro()
        {
            var d = controller.Data;
            introZone.text = ZoneNames.FullName(d.zone);
            introTitle.text = $"Nivelul {d.number} – {d.title}";
            introObjective.text = d.objective;
            string commands = "";
            foreach (CommandType t in System.Enum.GetValues(typeof(CommandType)))
            {
                if (t == CommandType.RepeatEnd || !d.Allows(t)) continue;
                bool isNew = (d.newCommands & CommandInfo.ToSet(t)) != 0;
                commands += (commands.Length > 0 ? ", " : "") + (isNew ? $"<color=#FFB347><b>{CommandInfo.Label(t)} (nou)</b></color>" : CommandInfo.Label(t));
            }
            string limit = d.blockLimit > 0 ? $"\n<b>Limită:</b> {d.blockLimit} blocuri (un grup „Repetă” = 1 bloc + comenzile din el)." : "";
            introBody.text = $"{d.introduction}\n\n<b>Comenzi disponibile:</b> {commands}{limit}";
            introPanel.Show();
        }

        private void OnWon(WinInfo info)
        {
            if (info.IsLastLevel)
            {
                completeBody.text =
                    "Toate cele 12 sisteme sunt online. Reactorul principal a pornit, iar stația de cercetare funcționează din nou!\n\n" +
                    $"Ultimul program: {info.BlocksUsed} blocuri, {info.StepsExecuted} pași (încercări: {info.Attempts}).\n\n" +
                    "Mulțumim că ai jucat CodeBot. Poți reveni oricând la niveluri ca să găsești programe mai scurte.";
                completePanel.Show();
                return;
            }
            winTitle.text = "Nivel reușit!";
            string limit = controller.Data.blockLimit > 0 ? $" (limita: {controller.Data.blockLimit})" : "";
            winStats.text = $"Blocuri folosite: <b>{info.BlocksUsed}</b>{limit}\nPași executați: <b>{info.StepsExecuted}</b>\nÎncercări: <b>{info.Attempts}</b>";
            winNext.gameObject.SetActive(info.HasNextLevel);
            winPanel.Show();
        }

        private void OnFailed(FailInfo info)
        {
            failTitle.text = info.Title;
            failBody.text = info.Explanation + "\n\nProgramul tău a fost păstrat: corectează-l și încearcă din nou.";
            failPanel.Show();
        }

        public void OpenPause()
        {
            if (pausePanel.IsVisible) return;
            Click();
            _wasRunningBeforePause = controller.State == RunState.Running;
            if (_wasRunningBeforePause) controller.SetPaused(true);
            if (pauseSettings != null) pauseSettings.Refresh();
            pausePanel.Show();
        }

        public void ClosePause()
        {
            if (!pausePanel.IsVisible) return;
            Click();
            pausePanel.Hide();
            if (_wasRunningBeforePause && controller.State == RunState.Paused) controller.SetPaused(false);
            _wasRunningBeforePause = false;
        }

        public void OpenHelp()
        {
            Click();
            helpPanel.Show();
        }

        public void OpenHint()
        {
            Click();
            hintPanel.Show();
        }

        /// <summary>Esc: închide panoul deschis cel mai de sus sau deschide pauza.</summary>
        public void HandleEscape()
        {
            if (helpPanel.IsVisible) { Click(); helpPanel.Hide(); return; }
            if (hintPanel.IsVisible) { Click(); hintPanel.Hide(); return; }
            if (pausePanel.IsVisible) { ClosePause(); return; }
            if (introPanel.IsVisible) { Click(); introPanel.Hide(); return; }
            if (winPanel.IsVisible || failPanel.IsVisible || completePanel.IsVisible) return;
            OpenPause();
        }
    }
}
