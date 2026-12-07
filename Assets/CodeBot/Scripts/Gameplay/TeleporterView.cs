using CodeBot.Core;
using UnityEngine;

namespace CodeBot.Gameplay
{
    /// <summary>
    /// Teleportor. Trigger-ul raportează sosirea robotului; prezentarea (particule, mutarea robotului
    /// pe perechea lui) este făcută de LevelController. Inelul se rotește continuu.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class TeleporterView : CellObject
    {
        [SerializeField] private Transform ring;
        [SerializeField] private float spin = 120f;

        private void Awake()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void Update()
        {
            if (ring != null) ring.Rotate(0f, spin * Time.deltaTime, 0f, Space.Self);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Sync == null || other.GetComponent<RobotView>() == null) return;
            Sync.Report(SimEventType.Teleported, cell);
        }
    }
}
