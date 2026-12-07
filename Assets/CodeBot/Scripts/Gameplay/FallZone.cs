using CodeBot.Core;
using UnityEngine;

namespace CodeBot.Gameplay
{
    /// <summary>
    /// Volum trigger mare sub hartă. Când robotul (devenit corp dinamic cu gravitație) cade în el,
    /// raportează evenimentul „Fall”.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class FallZone : MonoBehaviour
    {
        public PhysicsEventSync Sync { get; set; }

        private void Awake()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Sync == null || other.GetComponent<RobotView>() == null) return;
            Sync.Report(SimEventType.Fall, null);
        }
    }
}
