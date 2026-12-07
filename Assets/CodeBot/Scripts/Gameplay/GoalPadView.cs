using CodeBot.Core;
using UnityEngine;

namespace CodeBot.Gameplay
{
    /// <summary>
    /// Platforma de destinație. Culoarea arată dacă este „blocată” (lipsesc celule de energie)
    /// sau „activă”. Trigger-ul raportează sosirea robotului doar când simulatorul a decis câștigul.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class GoalPadView : CellObject
    {
        [SerializeField] private Renderer ring;
        [SerializeField] private Transform beam;
        [SerializeField] private Light padLight;
        [SerializeField] private Color lockedColor = new Color(1f, 0.45f, 0.1f);
        [SerializeField] private Color unlockedColor = new Color(0.25f, 1f, 0.6f);

        private MaterialPropertyBlock _block;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private bool _unlocked;
        private float _celebrate;

        private void Awake()
        {
            GetComponent<BoxCollider>().isTrigger = true;
            _block = new MaterialPropertyBlock();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Sync == null || other.GetComponent<RobotView>() == null) return;
            Sync.Report(SimEventType.GoalReached, cell);
        }

        public void SetUnlocked(bool unlocked)
        {
            _unlocked = unlocked;
            ApplyColor(unlocked ? unlockedColor : lockedColor, 1f);
        }

        public void Celebrate() => _celebrate = 1f;

        public void ResetView()
        {
            _celebrate = 0f;
            if (beam != null) beam.localScale = new Vector3(1f, 0.05f, 1f);
        }

        private void Update()
        {
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 3f);
            ApplyColor(_unlocked ? unlockedColor : lockedColor, pulse + _celebrate * 2f);
            if (beam != null)
            {
                float target = _celebrate > 0f ? 1f : (_unlocked ? 0.35f : 0.05f);
                var s = beam.localScale;
                s.y = Mathf.MoveTowards(s.y, target, Time.deltaTime * 2f);
                beam.localScale = s;
            }
        }

        private void ApplyColor(Color c, float intensity)
        {
            if (ring != null)
            {
                ring.GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, c);
                _block.SetColor(EmissionId, c * intensity * 2f);
                ring.SetPropertyBlock(_block);
            }
            if (padLight != null) padLight.color = c;
        }
    }
}
