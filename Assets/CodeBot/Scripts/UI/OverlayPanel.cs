using System.Collections.Generic;
using UnityEngine;

namespace CodeBot.UI
{
    /// <summary>
    /// Panou modal (pauză, reușită, eșec, ajutor...). Are un fundal care blochează click-urile
    /// către ce se află dedesubt. Cât timp un panou modal este deschis, scurtăturile de la tastatură
    /// și controlul camerei sunt dezactivate (vezi <see cref="AnyOpen"/>), deci nu există input accidental.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class OverlayPanel : MonoBehaviour
    {
        private static readonly List<OverlayPanel> Open = new List<OverlayPanel>();

        [SerializeField] private bool modal = true;
        [SerializeField] private float fadeSpeed = 8f;

        private CanvasGroup _group;
        private bool _visible;

        /// <summary>True dacă cel puțin un panou modal este deschis.</summary>
        public static bool AnyOpen
        {
            get
            {
                Open.RemoveAll(p => p == null);
                foreach (var p in Open) if (p.modal) return true;
                return false;
            }
        }

        public bool IsVisible => _visible;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
        }

        private void OnDestroy()
        {
            Open.Remove(this);
        }

        public void Show()
        {
            if (_group == null) _group = GetComponent<CanvasGroup>();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            _visible = true;
            _group.interactable = true;
            _group.blocksRaycasts = true;
            if (!Open.Contains(this)) Open.Add(this);
        }

        public void Hide()
        {
            if (_group == null) _group = GetComponent<CanvasGroup>();
            _visible = false;
            _group.interactable = false;
            _group.blocksRaycasts = false;
            Open.Remove(this);
            if (!gameObject.activeInHierarchy) return;
            if (fadeSpeed <= 0f) { _group.alpha = 0f; gameObject.SetActive(false); }
        }

        public void HideImmediate()
        {
            Hide();
            if (_group != null) _group.alpha = 0f;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            float target = _visible ? 1f : 0f;
            _group.alpha = Mathf.MoveTowards(_group.alpha, target, fadeSpeed * Time.unscaledDeltaTime);
            if (!_visible && _group.alpha <= 0f) gameObject.SetActive(false);
        }
    }
}
