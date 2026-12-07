using UnityEngine;

namespace CodeBot.Gameplay
{
    /// <summary>
    /// Poartă de laborator. Când e închisă, panoul are un BoxCollider solid și componenta Obstacle,
    /// deci senzorul robotului o detectează. Deschiderea coboară panoul în podea și dezactivează coliziunea.
    /// </summary>
    public class GateView : Obstacle
    {
        [SerializeField] private Transform door;
        [SerializeField] private Collider doorCollider;
        [SerializeField] private Renderer[] groupRenderers;
        [SerializeField] private float openDepth = -1.05f;
        [SerializeField] private float speed = 4f;

        private float _closedY;
        private float _targetY;
        private bool _initialized;

        public bool IsOpen { get; private set; }

        private void Init()
        {
            if (_initialized || door == null) return;
            _closedY = door.localPosition.y;
            _initialized = true;
        }

        public void SetGroupMaterial(Material m)
        {
            if (m == null || groupRenderers == null) return;
            foreach (var r in groupRenderers) if (r != null) r.sharedMaterial = m;
        }

        public void SetOpen(bool open, bool instant)
        {
            Init();
            IsOpen = open;
            _targetY = open ? _closedY + openDepth : _closedY;
            if (doorCollider != null) doorCollider.enabled = !open;
            if (instant && door != null)
            {
                var p = door.localPosition; p.y = _targetY; door.localPosition = p;
            }
        }

        private void Update()
        {
            if (door == null || !_initialized) return;
            var p = door.localPosition;
            if (Mathf.Approximately(p.y, _targetY)) return;
            p.y = Mathf.MoveTowards(p.y, _targetY, speed * Time.deltaTime);
            door.localPosition = p;
        }
    }
}
