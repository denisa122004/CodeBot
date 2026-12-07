using CodeBot.Core;
using UnityEngine;

namespace CodeBot.Gameplay
{
    /// <summary>
    /// Celula de energie. Are un SphereCollider de tip trigger: când corpul robotului intră în el,
    /// raportează evenimentul „Collected” către sincronizare. Colectarea propriu-zisă (ascundere,
    /// particule, sunet, contor) se face în <see cref="Collect"/>, apelată o singură dată pe încercare.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class EnergyCellView : CellObject
    {
        [SerializeField] private Transform visual;
        [SerializeField] private float spinSpeed = 90f;
        [SerializeField] private float bobHeight = 0.08f;

        private Vector3 _visualBase;
        private SphereCollider _trigger;

        public bool IsCollected { get; private set; }

        private void Awake()
        {
            _trigger = GetComponent<SphereCollider>();
            _trigger.isTrigger = true;
            if (visual != null) _visualBase = visual.localPosition;
        }

        private void Update()
        {
            if (visual == null || IsCollected) return;
            visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
            visual.localPosition = _visualBase + Vector3.up * (Mathf.Sin(Time.time * 2.5f + cell.x) * bobHeight);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsCollected || Sync == null) return;
            // doar corpul principal al robotului (nu senzorul din față)
            if (other.GetComponent<RobotView>() == null) return;
            Sync.Report(SimEventType.Collected, cell);
        }

        public void Collect()
        {
            if (IsCollected) return;
            IsCollected = true;
            if (visual != null) visual.gameObject.SetActive(false);
            _trigger.enabled = false;
        }

        public void ResetView()
        {
            IsCollected = false;
            if (visual != null)
            {
                visual.gameObject.SetActive(true);
                visual.localPosition = _visualBase;
            }
            _trigger.enabled = true;
        }
    }
}
