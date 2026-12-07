using UnityEngine;

namespace CodeBot.Core
{
    /// <summary>
    /// Cele patru orientări ale robotului pe grilă.
    /// Coordonate logice: x crește spre dreapta (est), y = indexul rândului și crește în jos (sud),
    /// exact ca în harta text a nivelului. Nord = rândul de deasupra.
    /// </summary>
    public enum Direction
    {
        North = 0,
        East = 1,
        South = 2,
        West = 3
    }

    public static class DirectionExtensions
    {
        /// <summary>Deplasarea pe grilă pentru o celulă în direcția dată.</summary>
        public static Vector2Int ToOffset(this Direction d)
        {
            switch (d)
            {
                case Direction.North: return new Vector2Int(0, -1);
                case Direction.East: return new Vector2Int(1, 0);
                case Direction.South: return new Vector2Int(0, 1);
                default: return new Vector2Int(-1, 0);
            }
        }

        /// <summary>Rotire cu 90° spre stânga (sens trigonometric privit de sus).</summary>
        public static Direction TurnLeft(this Direction d) => (Direction)(((int)d + 3) % 4);

        /// <summary>Rotire cu 90° spre dreapta (sens orar privit de sus).</summary>
        public static Direction TurnRight(this Direction d) => (Direction)(((int)d + 1) % 4);

        /// <summary>Unghiul Y din lume (grade) folosit de vizualizare. Nord = +Z = 0°.</summary>
        public static float ToYaw(this Direction d) => (int)d * 90f;

        public static Direction Parse(char c)
        {
            switch (char.ToUpperInvariant(c))
            {
                case 'N': return Direction.North;
                case 'E': return Direction.East;
                case 'S': return Direction.South;
                default: return Direction.West;
            }
        }

        public static string ToRomanian(this Direction d)
        {
            switch (d)
            {
                case Direction.North: return "nord";
                case Direction.East: return "est";
                case Direction.South: return "sud";
                default: return "vest";
            }
        }
    }
}
