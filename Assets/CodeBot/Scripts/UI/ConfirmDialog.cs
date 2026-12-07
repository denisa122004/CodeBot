using System;
using CodeBot.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBot.UI
{
    /// <summary>Dialog „Ești sigur?” – folosit înainte de acțiuni ireversibile (resetarea progresului).</summary>
    [RequireComponent(typeof(OverlayPanel))]
    public class ConfirmDialog : MonoBehaviour
    {
        [SerializeField] private TMP_Text message;
        [SerializeField] private Button yesButton;
        [SerializeField] private Button noButton;

        private Action _onYes;
        private OverlayPanel _panel;

        private void Awake()
        {
            _panel = GetComponent<OverlayPanel>();
            yesButton.onClick.AddListener(() =>
            {
                AudioManager.Play(Sfx.Click);
                var a = _onYes; _onYes = null;
                _panel.Hide();
                a?.Invoke();
            });
            noButton.onClick.AddListener(Cancel);
        }

        public bool IsOpen => _panel != null && _panel.IsVisible;

        public void Ask(string text, Action onYes)
        {
            if (_panel == null) _panel = GetComponent<OverlayPanel>();
            message.text = text;
            _onYes = onYes;
            _panel.Show();
        }

        public void Cancel()
        {
            AudioManager.Play(Sfx.Click);
            _onYes = null;
            _panel.Hide();
        }
    }
}
