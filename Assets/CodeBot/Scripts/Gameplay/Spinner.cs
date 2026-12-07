using UnityEngine;

namespace CodeBot.Gameplay
{
    /// <summary>Rotește continuu un obiect (decor de meniu, elice, inele).</summary>
    public class Spinner : MonoBehaviour
    {
        [SerializeField] private Vector3 degreesPerSecond = new Vector3(0f, 12f, 0f);

        private void Update() => transform.Rotate(degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
