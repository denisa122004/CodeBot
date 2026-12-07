using System.Collections.Generic;
using CodeBot.Audio;
using CodeBot.Data;
using CodeBot.Game;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CodeBot.UI
{
    /// <summary>
    /// Meniul principal: Joacă/Continuă, Selectare nivel, Cum se joacă, Setări, Ieșire.
    /// Panourile se deschid peste meniu; Esc închide panoul curent.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private LevelCatalog catalog;

        [Header("Meniu")]
        [SerializeField] private Button playButton;
        [SerializeField] private TMP_Text playLabel;
        [SerializeField] private Button levelsButton;
        [SerializeField] private Button howToButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private TMP_Text progressText;

        [Header("Selectare nivel")]
        [SerializeField] private OverlayPanel levelsPanel;
        [SerializeField] private RectTransform[] zoneColumns;
        [SerializeField] private LevelButtonView levelButtonTemplate;
        [SerializeField] private Button levelsBack;
        [SerializeField] private Color[] zoneColors = { new Color(0.2f, 0.7f, 1f), new Color(0.35f, 0.85f, 0.45f), new Color(1f, 0.55f, 0.15f) };

        [Header("Cum se joacă")]
        [SerializeField] private OverlayPanel howToPanel;
        [SerializeField] private TMP_Text howToBody;
        [SerializeField] private TMP_Text howToPage;
        [SerializeField] private Button howToPrev;
        [SerializeField] private Button howToNext;
        [SerializeField] private Button howToBack;

        [Header("Setări")]
        [SerializeField] private OverlayPanel settingsPanel;
        [SerializeField] private SettingsPanelUI settings;
        [SerializeField] private Button resetProgressButton;
        [SerializeField] private Button settingsBack;
        [SerializeField] private ConfirmDialog confirm;

        private readonly List<LevelButtonView> _levelButtons = new List<LevelButtonView>();
        private int _page;

        private void Start()
        {
            Time.timeScale = 1f;
            playButton.onClick.AddListener(() => { Click(); GameSession.PlayLevel(SaveSystem.ContinueLevelIndex()); });
            levelsButton.onClick.AddListener(OpenLevels);
            howToButton.onClick.AddListener(OpenHowTo);
            settingsButton.onClick.AddListener(() => { Click(); settings.Refresh(); settingsPanel.Show(); });
            quitButton.onClick.AddListener(() => { Click(); GameSession.Quit(); });
            quitButton.gameObject.SetActive(GameSession.CanQuit);

            levelsBack.onClick.AddListener(() => { Click(); levelsPanel.Hide(); });
            howToPrev.onClick.AddListener(() => ShowPage(_page - 1));
            howToNext.onClick.AddListener(() => ShowPage(_page + 1));
            howToBack.onClick.AddListener(() => { Click(); howToPanel.Hide(); });
            settingsBack.onClick.AddListener(() => { Click(); settingsPanel.Hide(); });
            resetProgressButton.onClick.AddListener(() =>
            {
                Click();
                confirm.Ask("Sigur vrei să ștergi progresul? Toate nivelurile, în afară de primul, vor fi blocate din nou. Setările audio rămân.", () =>
                {
                    SaveSystem.ResetProgress();
                    RefreshMain();
                    RefreshLevels();
                });
            });

            levelButtonTemplate.gameObject.SetActive(false);
            BuildLevelButtons();

            foreach (var p in new[] { levelsPanel, howToPanel, settingsPanel })
                p.HideImmediate();
            confirm.GetComponent<OverlayPanel>().HideImmediate();

            RefreshMain();
            if (GameSession.MenuPanelOnReturn == "levels") OpenLevels();
            GameSession.MenuPanelOnReturn = null;

            // aplică setarea de ecran complet salvată (desktop)
            if (Application.platform != RuntimePlatform.WebGLPlayer && !Application.isEditor)
                Screen.fullScreen = SaveSystem.Data.fullscreen;
        }

        private static void Click() => AudioManager.Play(Sfx.Click);

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
            if (confirm.IsOpen) { confirm.Cancel(); return; }
            if (levelsPanel.IsVisible) { Click(); levelsPanel.Hide(); return; }
            if (howToPanel.IsVisible) { Click(); howToPanel.Hide(); return; }
            if (settingsPanel.IsVisible) { Click(); settingsPanel.Hide(); }
        }

        private void RefreshMain()
        {
            bool progress = SaveSystem.HasProgress;
            playLabel.text = progress ? "Continuă" : "Joacă";
            int done = 0;
            for (int i = 0; i < SaveSystem.LevelCount; i++) if (SaveSystem.IsCompleted(i)) done++;
            progressText.text = progress
                ? $"Progres: {done} / {SaveSystem.LevelCount} niveluri terminate · Continuă la nivelul {SaveSystem.ContinueLevelIndex() + 1}"
                : "Începe cu nivelul 1 – Primii pași";
        }

        private void BuildLevelButtons()
        {
            for (int i = 0; i < catalog.Count; i++)
            {
                var data = catalog.Get(i);
                int zone = Mathf.Clamp((int)data.zone, 0, zoneColumns.Length - 1);
                var b = Instantiate(levelButtonTemplate, zoneColumns[zone]);
                b.gameObject.SetActive(true);
                int index = i;
                b.Button.onClick.AddListener(() => { Click(); GameSession.PlayLevel(index); });
                _levelButtons.Add(b);
            }
            RefreshLevels();
        }

        private void RefreshLevels()
        {
            for (int i = 0; i < _levelButtons.Count; i++)
            {
                var data = catalog.Get(i);
                var color = zoneColors[Mathf.Clamp((int)data.zone, 0, zoneColors.Length - 1)];
                _levelButtons[i].Set(data.number, data.title, SaveSystem.IsUnlocked(i), SaveSystem.IsCompleted(i), SaveSystem.BestBlocks(i), color);
            }
        }

        private void OpenLevels()
        {
            Click();
            RefreshLevels();
            levelsPanel.Show();
        }

        private void OpenHowTo()
        {
            Click();
            ShowPage(0);
            howToPanel.Show();
        }

        private void ShowPage(int page)
        {
            int n = HelpTexts.Pages.Length;
            if (page != _page) Click();
            _page = Mathf.Clamp(page, 0, n - 1);
            howToBody.text = HelpTexts.Pages[_page];
            howToPage.text = $"{_page + 1} / {n}";
            howToPrev.interactable = _page > 0;
            howToNext.interactable = _page < n - 1;
        }
    }
}
