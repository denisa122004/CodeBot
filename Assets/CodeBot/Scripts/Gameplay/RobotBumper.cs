using CodeBot.Core;
using UnityEngine;

namespace CodeBot.Gameplay
{
    /// <summary>
    /// Senzorul din fața robotului: un SphereCollider mic de tip trigger. Când atinge un collider solid
    /// marcat cu <see cref="Obstacle"/> (zid, poartă închisă, consolă, ladă), raportează „Bump”.
    /// Rigidbody-ul cinematic al robotului face ca OnTriggerEnter să fie apelat și pentru collidere statice.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class RobotBumper : MonoBehaviour
    {
        public PhysicsEventSync Sync { get; set; }

        /// <summary>Ultimul obstacol atins (pentru efectul de scântei).</summary>
        public Vector3 LastHitPoint { get; private set; }

        private void Awake()
        {
            GetComponent<SphereCollider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Sync == null || other.isTrigger) return;
            var obstacle = other.GetComponentInParent<Obstacle>();
            if (obstacle == null) return;
            LastHitPoint = other.ClosestPoint(transform.position);
            Sync.Report(SimEventType.Bump, obstacle.Cell);
        }
    }
}
