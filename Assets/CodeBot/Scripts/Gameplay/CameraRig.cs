using UnityEngine;
using UnityEngine.InputSystem;

namespace CodeBot.Gameplay
{
    /// <summary>
    /// Camera izometrică (ortografică) a nivelului.
    ///  - Încadrare automată: calculează mărimea și poziția astfel încât harta să încapă în zona
    ///    de ecran rămasă liberă după panourile UI (marginile sunt date de interfață, în procente).
    ///  - Q / E rotesc vederea cu 90°, rotița mouse-ului face zoom (limitat).
    ///  - Camera stă departe, deasupra scenei, și nu poate intra în decor (proiecție ortografică).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraRig : MonoBehaviour
    {
        [SerializeField] private float pitch = 52f;
        [SerializeField] private float yaw = 35f;
        [SerializeField] private float distance = 40f;
        [SerializeField] private float padding = 0.6f;
        [SerializeField] private float smooth = 6f;

        private Camera _cam;
        private Bounds _bounds;
        private bool _hasBounds;
        private float _targetYaw;
        private float _zoom = 1f;
        private float _shake;
        private Vector3 _focusTarget;
        private float _sizeTarget = 5f;
        private Vector3 _focus;
        private float _size = 5f;

        /// <summary>Marginile ecranului ocupate de UI (fracțiuni 0..1): stânga, dreapta, jos, sus.</summary>
        public Vector4 Insets { get; private set; } = new Vector4(0f, 0.3f, 0.05f, 0.15f);

        /// <summary>Blocarea intrărilor (ex. când un panou modal este deschis).</summary>
        public bool InputLocked { get; set; }

        private bool _initialized;
        private float _defaultYaw;

        private void Awake() => Init();

        /// <summary>
        /// Inițializare sigură indiferent de ordinea Awake: LevelController poate apela Frame/SetBackground
        /// înaintea Awake-ului acestei componente.
        /// </summary>
        private void Init()
        {
            if (_initialized) return;
            _initialized = true;
            _cam = GetComponent<Camera>();
            _cam.orthographic = true;
            _defaultYaw = yaw;
            _targetYaw = yaw;
        }

        public void SetBackground(Color c)
        {
            Init();
            _cam.backgroundColor = c;
        }

        public void SetInsets(float left, float right, float bottom, float top)
        {
            Init();
            Insets = new Vector4(Mathf.Clamp01(left), Mathf.Clamp01(right), Mathf.Clamp01(bottom), Mathf.Clamp01(top));
            Recalculate();
        }

        public void Frame(Bounds b, bool instant)
        {
            Init();
            _bounds = b;
            _hasBounds = true;
            Recalculate();
            if (instant)
            {
                yaw = _targetYaw;
                _focus = _focusTarget;
                _size = _sizeTarget;
                Apply();
            }
        }

        public void Shake(float amount) => _shake = Mathf.Max(_shake, amount);

        private Quaternion Rotation => Quaternion.Euler(pitch, yaw, 0f);

        /// <summary>
        /// Proiectează colțurile hărții în spațiul camerei și alege mărimea ortografică minimă
        /// pentru care toate încap în zona liberă. Apoi decalează camera ca harta să fie centrată
        /// în acea zonă (nu în centrul ecranului, care e parțial acoperit de panoul de program).
        /// </summary>
        private void Recalculate()
        {
            if (!_hasBounds || _cam == null) return;
            var rot = Quaternion.Euler(pitch, _targetYaw, 0f);
            var inv = Quaternion.Inverse(rot);
            Vector3 min = new Vector3(float.MaxValue, float.MaxValue, 0f), max = new Vector3(float.MinValue, float.MinValue, 0f);
            Vector3 c = _bounds.center, e = _bounds.extents;
            for (int i = 0; i < 8; i++)
            {
                var corner = c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                var local = inv * (corner - c);
                min = Vector3.Min(min, local);
                max = Vector3.Max(max, local);
            }
            float width = (max.x - min.x) + padding * 2f;
            float height = (max.y - min.y) + padding * 2f;
            float freeW = Mathf.Max(0.2f, 1f - Insets.x - Insets.y);
            float freeH = Mathf.Max(0.2f, 1f - Insets.z - Insets.w);
            float aspect = _cam.aspect;
            float sizeForH = height / (2f * freeH);
            float sizeForW = width / (2f * freeW * aspect);
            _sizeTarget = Mathf.Max(sizeForH, sizeForW, 2.5f) / _zoom;

            // centrul zonei libere, în coordonate viewport (0..1)
            float cx = Insets.x + freeW * 0.5f;
            float cy = Insets.z + freeH * 0.5f;
            Vector3 right = rot * Vector3.right, up = rot * Vector3.up;
            Vector3 localCenter = (min + max) * 0.5f;
            Vector3 boundsCenterWorld = c + rot * new Vector3(localCenter.x, localCenter.y, 0f);
            // decalăm focalizarea astfel încât centrul hărții să apară în (cx, cy)
            _focusTarget = boundsCenterWorld
                           - right * ((cx - 0.5f) * 2f * _sizeTarget * aspect)
                           - up * ((cy - 0.5f) * 2f * _sizeTarget);
        }

        private void Update()
        {
            if (!InputLocked)
            {
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.qKey.wasPressedThisFrame) { _targetYaw -= 90f; Recalculate(); }
                    if (kb.eKey.wasPressedThisFrame) { _targetYaw += 90f; Recalculate(); }
                }
                var mouse = Mouse.current;
                if (mouse != null && IsPointerInFreeArea(mouse.position.ReadValue()))
                {
                    float scroll = mouse.scroll.ReadValue().y;
                    if (Mathf.Abs(scroll) > 0.01f)
                    {
                        _zoom = Mathf.Clamp(_zoom * (scroll > 0 ? 1.1f : 1f / 1.1f), 0.7f, 2.2f);
                        Recalculate();
                    }
                }
            }

            float k = 1f - Mathf.Exp(-smooth * Time.unscaledDeltaTime);
            yaw = Mathf.LerpAngle(yaw, _targetYaw, k);
            _focus = Vector3.Lerp(_focus, _focusTarget, k);
            _size = Mathf.Lerp(_size, _sizeTarget, k);
            _shake = Mathf.MoveTowards(_shake, 0f, Time.unscaledDeltaTime * 0.6f);
            Apply();
        }

        private bool IsPointerInFreeArea(Vector2 screenPos)
        {
            float x = screenPos.x / Mathf.Max(1, Screen.width), y = screenPos.y / Mathf.Max(1, Screen.height);
            return x > Insets.x && x < 1f - Insets.y && y > Insets.z && y < 1f - Insets.w;
        }

        private void Apply()
        {
            var rot = Rotation;
            Vector3 shake = _shake > 0f ? Random.insideUnitSphere * _shake : Vector3.zero;
            transform.SetPositionAndRotation(_focus - rot * Vector3.forward * distance + shake, rot);
            _cam.orthographicSize = _size;
            _cam.nearClipPlane = 0.3f;
            _cam.farClipPlane = distance * 2.5f;
        }

        /// <summary>Resetează zoom-ul și rotirea (tasta F / butonul de încadrare).</summary>
        public void ResetView()
        {
            _zoom = 1f;
            _targetYaw = _defaultYaw;
            Recalculate();
        }
    }
}
