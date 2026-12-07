using UnityEngine;

namespace CodeBot.Gameplay
{
    /// <summary>Componentă pusă pe orice obiect legat de o celulă a grilei.</summary>
    public class CellObject : MonoBehaviour
    {
        [SerializeField] protected Vector2Int cell;

        public Vector2Int Cell => cell;

        /// <summary>Sincronizarea curentă (setată de LevelController la construirea nivelului).</summary>
        public PhysicsEventSync Sync { get; private set; }

        public virtual void Setup(Vector2Int c, PhysicsEventSync sync)
        {
            cell = c;
            Sync = sync;
        }
    }
}
