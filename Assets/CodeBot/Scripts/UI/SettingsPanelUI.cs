using CodeBot.Audio;
using CodeBot.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBot.UI
{
    /// <summary>Setările audio și de ecran. Valorile se salvează imediat (SaveSystem).</summary>
    public class SettingsPanelUI : MonoBehaviour
    {
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private TMP_Text masterValue;
        [SerializeField] private TMP_Text musicValue;
        [SerializeField] private TMP_Text sfxValue;
        [SerializeField] private Toggle fullscreenToggle;

        private bool _refreshing;

        private void Awake()
        {
            masterSlider.onValueChanged.AddListener(_ => OnSliders());
            musicSlider.onValueChanged.AddListener(_ => OnSliders());
            sfxSlider.onValueChanged.AddListener(_ => OnSliders());
            if (fullscreenToggle != null)
            {
                fullscreenToggle.onValueChanged.AddListener(on =>
                {
                    if (_refreshing) return;
                    SaveSystem.SetFullscreen(on);
                    Screen.fullScreen = on;
                    AudioManager.Play(Sfx.Click);
                });
                // pe WebGL modul ecran complet e controlat de browser
                fullscreenToggle.gameObject.SetActive(Application.platform != RuntimePlatform.WebGLPlayer);
            }
            Refresh();
        }

        private void OnEnable() => Refresh();

        public void Refresh()
        {
            _refreshing = true;
            var d = SaveSystem.Data;
            masterSlider.SetValueWithoutNotify(d.masterVolume);
            musicSlider.SetValueWithoutNotify(d.musicVolume);
            sfxSlider.SetValueWithoutNotify(d.sfxVolume);
            if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(d.fullscreen);
            UpdateLabels();
            _refreshing = false;
        }

        private void OnSliders()
        {
            if (_refreshing) return;
            SaveSystem.SetVolumes(masterSlider.value, musicSlider.value, sfxSlider.value);
            UpdateLabels();
        }

        private void UpdateLabels()
        {
            if (masterValue != null) masterValue.text = $"{Mathf.RoundToInt(masterSlider.value * 100)}%";
            if (musicValue != null) musicValue.text = $"{Mathf.RoundToInt(musicSlider.value * 100)}%";
            if (sfxValue != null) sfxValue.text = $"{Mathf.RoundToInt(sfxSlider.value * 100)}%";
        }

        /// <summary>Redă un sunet de test când jucătorul eliberează sliderul de efecte.</summary>
        public void PreviewSfx() => AudioManager.Play(Sfx.Collect);
    }
}
