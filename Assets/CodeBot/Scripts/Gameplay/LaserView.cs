using CodeBot.Core;
using UnityEngine;

namespace CodeBot.Gameplay
{
    /// <summary>
    /// Barieră laser. Starea se schimbă doar la finalul fiecărui pas de simulare (ritm determinist):
    ///   stins   – emițătoare verzi, fără fascicul, trigger dezactivat;
    ///   avertizare – stins acum, dar se aprinde după pasul următor: emițătoare portocalii care clipesc;
    ///   activ   – fascicul roșu, trigger activ: dacă robotul este în celulă, raportează „LaserHit”.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class LaserView : CellObject
    {
        [SerializeField] private GameObject beams;
        [SerializeField] private Renderer[] emitters;
        [SerializeField] private Color offColor = new Color(0.2f, 1f, 0.45f);
        [SerializeField] private Color warnColor = new Color(1f, 0.55f, 0.05f);
        [SerializeField] private Color onColor = new Color(1f, 0.1f, 0.1f);

        private BoxCollider _trigger;
        private MaterialPropertyBlock _block;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public bool IsActive { get; private set; }
        public bool IsWarning { get; private set; }

        private void Awake()
        {
            _trigger = GetComponent<BoxCollider>();
            _trigger.isTrigger = true;
            _block = new MaterialPropertyBlock();
        }

        public void SetState(bool active, bool warning)
        {
            if (_trigger == null) Awake();
            IsActive = active;
            IsWarning = !active && warning;
            if (beams != null) beams.SetActive(active);
            _trigger.enabled = active;
        }

        private void Update()
        {
            Color c = IsActive ? onColor : (IsWarning ? warnColor : offColor);
            float intensity = IsActive ? 3f : (IsWarning ? (Mathf.PingPong(Time.time * 4f, 1f) * 3f + 0.5f) : 0.8f);
            if (emitters == null) return;
            foreach (var r in emitters)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, c);
                _block.SetColor(EmissionId, c * intensity);
                r.SetPropertyBlock(_block);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsActive || Sync == null || other.GetComponent<RobotView>() == null) return;
            Sync.Report(SimEventType.LaserHit, cell);
        }

        private void OnTriggerStay(Collider other)
        {
            // dacă laserul s-a aprins exact peste robot, OnTriggerEnter poate apărea un frame mai târziu;
            // Stay acoperă și acest caz. Report ignoră duplicatele.
            if (!IsActive || Sync == null || other.GetComponent<RobotView>() == null) return;
            Sync.Report(SimEventType.LaserHit, cell);
        }
    }
}
