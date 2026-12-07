using UnityEngine;

namespace CodeBot.Gameplay
{
    /// <summary>
    /// Pod retractabil. Extins = podea cu BoxCollider; retras = placa se strânge sub nivelul apei
    /// și coliziunea se dezactivează (robotul ar cădea).
    /// </summary>
    public class BridgeView : CellObject
    {
        [SerializeField] private Transform deck;
        [SerializeField] private Collider deckCollider;
        [SerializeField] private Renderer[] groupRenderers;
        [SerializeField] private float speed = 5f;

        private Vector3 _extendedScale;
        private Vector3 _targetScale;
        private bool _initialized;

        public bool IsExtended { get; private set; }

        private void Init()
        {
            if (_initialized || deck == null) return;
            _extendedScale = deck.localScale;
            _initialized = true;
        }

        public void SetGroupMaterial(Material m)
        {
            if (m == null || groupRenderers == null) return;
            foreach (var r in groupRenderers) if (r != null) r.sharedMaterial = m;
        }

        public void SetExtended(bool extended, bool instant)
        {
            Init();
            IsExtended = extended;
            _targetScale = extended ? _extendedScale : new Vector3(_extendedScale.x * 0.05f, _extendedScale.y, _extendedScale.z);
            if (deckCollider != null) deckCollider.enabled = extended;
            if (deck != null)
            {
                if (instant) deck.localScale = _targetScale;
                deck.gameObject.SetActive(true);
            }
        }

        private void Update()
        {
            if (deck == null || !_initialized) return;
            deck.localScale = Vector3.MoveTowards(deck.localScale, _targetScale, speed * Time.deltaTime);
        }
    }
}
