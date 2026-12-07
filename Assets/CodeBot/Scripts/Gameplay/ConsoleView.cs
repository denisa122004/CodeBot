using TMPro;
using UnityEngine;

namespace CodeBot.Gameplay
{
    /// <summary>
    /// Consola care comută un grup de mecanisme. Este un obstacol solid (robotul nu trece prin ea);
    /// robotul o „găsește” cu un Physics.Raycast în direcția în care privește (vezi RobotView).
    /// </summary>
    public class ConsoleView : Obstacle
    {
        [SerializeField] private Transform button;
        [SerializeField] private Renderer screen;
        [SerializeField] private TextMeshPro label;
        [SerializeField] private Renderer[] groupRenderers;

        public int Group { get; private set; }

        private float _press;
        private float _flash;
        private Vector3 _buttonBase;
        private MaterialPropertyBlock _block;
        private Color _groupColor = Color.white;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            if (button != null) _buttonBase = button.localPosition;
        }

        public void Configure(int group, Material groupMaterial, Color groupColor)
        {
            Group = group;
            _groupColor = groupColor;
            if (label != null) label.text = (group + 1).ToString();
            if (groupMaterial != null && groupRenderers != null)
                foreach (var r in groupRenderers) if (r != null) r.sharedMaterial = groupMaterial;
        }

        public void Activate()
        {
            _press = 1f;
            _flash = 1f;
        }

        public void ResetView()
        {
            _press = 0f;
            _flash = 0f;
        }

        private void Update()
        {
            _press = Mathf.MoveTowards(_press, 0f, Time.deltaTime * 3f);
            _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime * 1.5f);
            if (button != null) button.localPosition = _buttonBase + Vector3.down * (0.05f * _press);
            if (screen != null)
            {
                screen.GetPropertyBlock(_block);
                var c = Color.Lerp(_groupColor * 0.6f, Color.white, _flash * 0.6f);
                _block.SetColor(BaseColorId, c);
                _block.SetColor(EmissionId, c * (1.2f + 2.5f * _flash + 0.3f * Mathf.Sin(Time.time * 2f)));
                screen.SetPropertyBlock(_block);
            }
        }
    }
}
