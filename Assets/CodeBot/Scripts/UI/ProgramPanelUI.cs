using System.Collections.Generic;
using CodeBot.Audio;
using CodeBot.Core;
using CodeBot.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBot.UI
{
    /// <summary>
    /// Editorul vizual de program (panoul din dreapta): paleta de comenzi, lista blocurilor,
    /// butoanele de editare și de execuție. Nu conține reguli: apelează LevelController,
    /// care refuză editarea în timpul execuției.
    /// </summary>
    public class ProgramPanelUI : MonoBehaviour
    {
        [SerializeField] private UISkin skin;
        [Header("Paletă")]
        [SerializeField] private CommandButtonView[] paletteButtons;
        [Header("Lista programului")]
        [SerializeField] private RectTransform listContent;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private CommandBlockView blockTemplate;
        [SerializeField] private GameObject emptyHint;
        [Header("Editare")]
        [SerializeField] private Button deleteSelectedButton;
        [SerializeField] private Button deleteLastButton;
        [SerializeField] private Button clearButton;
        [Header("Execuție")]
        [SerializeField] private Button runButton;
        [SerializeField] private Button pauseButton;
        [SerializeField] private TMP_Text pauseLabel;
        [SerializeField] private Button stopButton;
        [SerializeField] private Button speedButton;
        [SerializeField] private TMP_Text speedLabel;
        [Header("Texte")]
        [SerializeField] private TMP_Text blockCountText;
        [SerializeField] private TMP_Text currentCommandText;

        private LevelController _ctrl;
        private readonly List<CommandBlockView> _views = new List<CommandBlockView>();
        private int _selected = -1;
        private int _errorIndex = -1;

        public int SelectedIndex => _selected;

        public void Bind(LevelController ctrl)
        {
            _ctrl = ctrl;
            if (blockTemplate != null) blockTemplate.gameObject.SetActive(false);

            foreach (var b in paletteButtons)
            {
                if (b == null) continue;
                b.Apply(skin);
                bool allowed = ctrl.Data.Allows(b.Command);
                b.gameObject.SetActive(allowed);
                b.SetNew(allowed && (ctrl.Data.newCommands & CommandInfo.ToSet(b.Command)) != 0);
                var cmd = b.Command;
                b.Button.onClick.AddListener(() => AddCommand(cmd));
            }

            deleteSelectedButton.onClick.AddListener(DeleteSelected);
            deleteLastButton.onClick.AddListener(DeleteLast);
            clearButton.onClick.AddListener(ClearProgram);
            runButton.onClick.AddListener(() => { AudioManager.Play(Sfx.Click); _ctrl.Execute(); });
            pauseButton.onClick.AddListener(() => { AudioManager.Play(Sfx.Click); _ctrl.TogglePause(); });
            stopButton.onClick.AddListener(() => { AudioManager.Play(Sfx.Click); _ctrl.StopAndReset(); });
            speedButton.onClick.AddListener(ToggleSpeed);

            ctrl.Program.Changed += Rebuild;
            ctrl.StateChanged += RefreshControls;
            ctrl.StepStarted += OnStepStarted;
            ctrl.ValidationFailed += OnValidationFailed;
            ctrl.WorldReset += OnWorldReset;
            Rebuild();
            RefreshControls();
        }

        private void OnDestroy()
        {
            if (_ctrl == null) return;
            _ctrl.Program.Changed -= Rebuild;
            _ctrl.StateChanged -= RefreshControls;
            _ctrl.StepStarted -= OnStepStarted;
            _ctrl.ValidationFailed -= OnValidationFailed;
            _ctrl.WorldReset -= OnWorldReset;
        }

        // ------------------------------------------------------------------ acțiuni (și pentru scurtături)

        /// <summary>Adaugă comanda după blocul selectat (sau la final). Selecția trece pe blocul nou.</summary>
        public void AddCommand(CommandType type)
        {
            if (_ctrl == null || !_ctrl.CanEdit) return;
            if (!_ctrl.Data.Allows(type)) return;
            int at = _selected >= 0 ? _selected + 1 : -1;
            if (_ctrl.TryInsert(type, at))
            {
                _selected = at >= 0 ? at : -1;
                AudioManager.Play(Sfx.AddCommand);
                Rebuild();
                ScrollToSelectedOrEnd();
            }
            else AudioManager.Play(Sfx.Error);
        }

        public void DeleteSelected()
        {
            if (_ctrl == null || !_ctrl.CanEdit || _selected < 0) { AudioManager.Play(Sfx.Error); return; }
            int idx = _selected;
            if (_ctrl.TryRemove(idx))
            {
                _selected = Mathf.Min(idx, _ctrl.Program.Count - 1);
                if (_ctrl.Program.Count == 0) _selected = -1;
                AudioManager.Play(Sfx.RemoveCommand);
                Rebuild();
            }
        }

        public void DeleteLast()
        {
            if (_ctrl == null || !_ctrl.CanEdit) return;
            if (_ctrl.TryRemoveLast())
            {
                if (_selected >= _ctrl.Program.Count) _selected = _ctrl.Program.Count - 1;
                AudioManager.Play(Sfx.RemoveCommand);
                Rebuild();
            }
        }

        public void ClearProgram()
        {
            if (_ctrl == null || !_ctrl.CanEdit) return;
            if (_ctrl.TryClear())
            {
                _selected = -1;
                AudioManager.Play(Sfx.RemoveCommand);
                Rebuild();
            }
        }

        public void ToggleSpeed()
        {
            if (_ctrl == null) return;
            AudioManager.Play(Sfx.Click);
            _ctrl.SetSpeed(_ctrl.Speed >= 2f ? 1f : 2f);
        }

        // ------------------------------------------------------------------ afișare

        private void Select(int index)
        {
            if (!_ctrl.CanEdit) return;
            _selected = _selected == index ? -1 : index;
            AudioManager.Play(Sfx.Click);
            RefreshHighlights();
            RefreshControls();
        }

        private void ChangeRepeat(int index, int delta)
        {
            if (!_ctrl.CanEdit) return;
            var b = _ctrl.Program[index];
            if (_ctrl.TrySetRepeat(index, b.RepeatCount + delta)) AudioManager.Play(Sfx.Click);
            else AudioManager.Play(Sfx.Error);
        }

        private void Rebuild()
        {
            if (_ctrl == null) return;
            var program = _ctrl.Program;
            _errorIndex = -1;
            // reutilizăm rândurile existente; creăm doar cât lipsește
            while (_views.Count < program.Count)
            {
                var v = Instantiate(blockTemplate, listContent);
                _views.Add(v);
            }
            for (int i = 0; i < _views.Count; i++)
            {
                bool used = i < program.Count;
                _views[i].gameObject.SetActive(used);
                if (used) _views[i].Bind(i, program[i], program.IndentOf(i), skin, Select, ChangeRepeat);
            }
            if (_selected >= program.Count) _selected = program.Count - 1;
            if (emptyHint != null) emptyHint.SetActive(program.Count == 0);
            RefreshHighlights();
            RefreshControls();
        }

        private void RefreshHighlights()
        {
            var step = _ctrl.CurrentStep;
            bool running = _ctrl.State != RunState.Editing;
            for (int i = 0; i < _ctrl.Program.Count && i < _views.Count; i++)
            {
                Color c = Color.clear;
                if (i == _errorIndex) c = skin.errorColor;
                else if (running && step.HasValue && (step.Value.BlockIndex == i || step.Value.RepeatBlockIndex == i)) c = skin.runningColor;
                else if (!running && i == _selected) c = skin.selectedColor;
                _views[i].SetHighlight(c);
                var b = _ctrl.Program[i];
                if (b.Type == CommandType.RepeatStart)
                {
                    bool inThis = running && step.HasValue && step.Value.RepeatBlockIndex == i;
                    _views[i].SetRepeatProgress(inThis ? step.Value.Iteration : 0, inThis ? step.Value.IterationTotal : 0, b.RepeatCount);
                }
                _views[i].SetEditable(_ctrl.CanEdit);
            }
        }

        private void RefreshControls()
        {
            if (_ctrl == null) return;
            var state = _ctrl.State;
            bool editing = state == RunState.Editing;
            bool running = state == RunState.Running || state == RunState.Paused;

            foreach (var b in paletteButtons) if (b != null) b.Button.interactable = editing && _ctrl.Program.Count < ProgramModel.MaxBlocks;
            deleteSelectedButton.interactable = editing && _selected >= 0;
            deleteLastButton.interactable = editing && _ctrl.Program.Count > 0;
            clearButton.interactable = editing && _ctrl.Program.Count > 0;
            runButton.interactable = editing && _ctrl.Program.Count > 0;
            pauseButton.interactable = running;
            stopButton.interactable = state != RunState.Editing || _ctrl.Sim.Time > 0;
            if (pauseLabel != null) pauseLabel.text = state == RunState.Paused ? "Continuă" : "Pauză";
            if (speedLabel != null) speedLabel.text = _ctrl.Speed >= 2f ? "Viteză 2×" : "Viteză 1×";

            int counted = _ctrl.Program.CountedBlocks;
            int limit = _ctrl.Data.blockLimit;
            if (blockCountText != null)
            {
                blockCountText.text = limit > 0 ? $"Blocuri: {counted} / {limit}" : $"Blocuri: {counted}";
                blockCountText.color = limit > 0 && counted > limit ? skin.errorColor : Color.white;
            }
            if (editing && currentCommandText != null)
            {
                currentCommandText.text = _ctrl.Program.HasOpenRepeat
                    ? "Grupul „Repetă” este deschis – adaugă comenzi, apoi „Sfârșit repetare”."
                    : (_selected >= 0 ? $"Blocul #{_selected + 1} selectat: comenzile noi se adaugă după el." : "Adaugă comenzi din paleta de mai sus.");
            }
            RefreshHighlights();
        }

        private void OnStepStarted(ExecStep step)
        {
            if (currentCommandText != null)
            {
                string rep = step.RepeatBlockIndex >= 0 ? $" – repetarea {step.Iteration}/{step.IterationTotal}" : "";
                currentCommandText.text = $"Pasul {_ctrl.CurrentStepNumber}/{_ctrl.TotalSteps}: #{step.BlockIndex + 1} {CommandInfo.Label(step.Command)}{rep}";
            }
            RefreshHighlights();
            ScrollTo(step.BlockIndex);
        }

        private void OnValidationFailed(ValidationResult v)
        {
            _errorIndex = v.BlockIndex;
            RefreshHighlights();
            if (v.BlockIndex >= 0) ScrollTo(v.BlockIndex);
        }

        private void OnWorldReset()
        {
            _errorIndex = -1;
            RefreshControls();
        }

        private void ScrollToSelectedOrEnd()
        {
            ScrollTo(_selected >= 0 ? _selected : _ctrl.Program.Count - 1);
        }

        private void ScrollTo(int index)
        {
            if (scroll == null || index < 0 || index >= _views.Count) return;
            Canvas.ForceUpdateCanvases();
            var item = (RectTransform)_views[index].transform;
            float contentH = listContent.rect.height;
            float viewH = ((RectTransform)scroll.viewport.transform).rect.height;
            if (contentH <= viewH) { scroll.verticalNormalizedPosition = 1f; return; }
            float y = -item.anchoredPosition.y;                // distanța de la vârful listei
            float target = Mathf.Clamp(y - viewH * 0.4f, 0f, contentH - viewH);
            scroll.verticalNormalizedPosition = 1f - target / (contentH - viewH);
        }
    }
}
