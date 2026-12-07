using CodeBot.Core;
using UnityEngine;

namespace CodeBot.Gameplay
{
    /// <summary>Conversia între coordonatele logice ale grilei și poziția în lume.</summary>
    public static class GridSpace
    {
        /// <summary>Latura unei celule în unități Unity.</summary>
        public const float CellSize = 1f;

        /// <summary>Celula (x, y) -> lume (x, 0, -y). Rândul 0 este cel mai îndepărtat (nord = +Z).</summary>
        public static Vector3 ToWorld(Vector2Int cell, float height = 0f) => new Vector3(cell.x * CellSize, height, -cell.y * CellSize);

        public static Vector2Int ToCell(Vector3 world) => new Vector2Int(Mathf.RoundToInt(world.x / CellSize), Mathf.RoundToInt(-world.z / CellSize));

        public static Quaternion ToRotation(Direction d) => Quaternion.Euler(0f, d.ToYaw(), 0f);
    }
}
