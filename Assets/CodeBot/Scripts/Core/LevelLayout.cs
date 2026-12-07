using System;
using System.Collections.Generic;
using UnityEngine;

namespace CodeBot.Core
{
    /// <summary>Comportamentul de bază al unei celule.</summary>
    public enum CellKind
    {
        Floor,        // podea normală (inclusiv start, destinație, lasere, teleportoare)
        Wall,         // zid / copac / utilaj: blochează mersul și saltul
        Void,         // gol: robotul cade
        Water,        // apă: robotul cade (vizual diferit de gol)
        LowObstacle,  // obstacol jos (ladă, piatră): blochează mersul, dar se poate sări peste el
        Console,      // consolă: blochează mersul și saltul, se activează cu Interacțiune
        Gate,         // poartă: blochează când e închisă
        Bridge        // pod retractabil: podea când e extins, gol când e retras
    }

    /// <summary>Ritmul unui grup de lasere. Activ când (t + Offset) mod Period &lt; OnSteps.</summary>
    [Serializable]
    public struct LaserTiming
    {
        public char Key;
        public int Period;
        public int OnSteps;
        public int Offset;

        public LaserTiming(char key, int period, int onSteps, int offset)
        {
            Key = key; Period = period; OnSteps = onSteps; Offset = offset;
        }

        /// <summary>Starea laserului după pasul t (t = 0 înainte de execuție).</summary>
        public bool IsActiveAt(int t)
        {
            if (Period <= 0) return false;
            int phase = ((t + Offset) % Period + Period) % Period;
            return phase < OnSteps;
        }
    }

    public struct Cell
    {
        public CellKind Kind;
        /// <summary>Grupul mecanismului (0..2) pentru consolă/poartă/pod, altfel -1.</summary>
        public int Group;
        /// <summary>Poartă: deschisă la început. Pod: extins la început.</summary>
        public bool InitiallyActive;
        public bool HasEnergy;
        public bool IsGoal;
        public bool IsStart;
        /// <summary>Indexul în <see cref="LevelLayout.Lasers"/>, sau -1.</summary>
        public int LaserIndex;
        /// <summary>Litera perechii de teleportare ('T', 'U') sau '\0'.</summary>
        public char TeleportKey;
        /// <summary>Caracterul original din hartă (pentru depanare).</summary>
        public char Symbol;
    }

    /// <summary>
    /// Harta unui nivel, parsată din textul din LevelData.
    ///
    /// Legenda hărții:
    ///   .  podea           #  zid/copac        _  gol           ~  apă
    ///   S  start           G  destinație       e  celulă de energie
    ///   o  obstacol jos (se poate sări peste)
    ///   1 2 3  consolă care comută grupul 1/2/3
    ///   A B C  poartă închisă la început (grup 1/2/3)    a b c  poartă deschisă la început
    ///   X Y Z  pod retras la început (grup 1/2/3)        x y z  pod extins la început
    ///   L M N  laser (ritmul se configurează per literă)
    ///   T U    teleportoare (câte o pereche pentru fiecare literă)
    /// Coordonate: x = coloana, y = rândul (0 = sus).
    /// </summary>
    public class LevelLayout
    {
        public int Width { get; private set; }
        public int Height { get; private set; }
        public Vector2Int Start { get; private set; }
        public Direction StartDirection { get; private set; }
        public Vector2Int Goal { get; private set; }

        /// <summary>Pozițiile celulelor de energie, în ordinea citirii (sus-jos, stânga-dreapta).</summary>
        public List<Vector2Int> EnergyCells { get; } = new List<Vector2Int>();
        public List<LaserTiming> Lasers { get; } = new List<LaserTiming>();
        public List<Vector2Int> Consoles { get; } = new List<Vector2Int>();
        public List<Vector2Int> Gates { get; } = new List<Vector2Int>();
        public List<Vector2Int> Bridges { get; } = new List<Vector2Int>();
        public List<Vector2Int> LaserCells { get; } = new List<Vector2Int>();
        public List<Vector2Int> Teleporters { get; } = new List<Vector2Int>();

        private Cell[,] _cells;
        private readonly Dictionary<Vector2Int, Vector2Int> _teleportPartner = new Dictionary<Vector2Int, Vector2Int>();

        public const int GroupCount = 3;

        public Cell this[Vector2Int p] => InBounds(p) ? _cells[p.x, p.y] : OutOfBoundsCell;
        public Cell this[int x, int y] => this[new Vector2Int(x, y)];

        private static readonly Cell OutOfBoundsCell = new Cell { Kind = CellKind.Void, Group = -1, LaserIndex = -1, Symbol = '_' };

        public bool InBounds(Vector2Int p) => p.x >= 0 && p.y >= 0 && p.x < Width && p.y < Height;

        public bool TryGetTeleportPartner(Vector2Int p, out Vector2Int partner) => _teleportPartner.TryGetValue(p, out partner);

        /// <summary>Construiește harta. Aruncă FormatException cu un mesaj clar dacă datele sunt greșite.</summary>
        public static LevelLayout Parse(IList<string> rows, Direction startDirection, IList<LaserTiming> lasers)
        {
            if (rows == null || rows.Count == 0) throw new FormatException("Harta nivelului este goală.");
            var layout = new LevelLayout();
            layout.Height = rows.Count;
            int w = 0;
            foreach (var r in rows) w = Math.Max(w, r.Length);
            layout.Width = w;
            layout._cells = new Cell[w, rows.Count];
            layout.StartDirection = startDirection;
            if (lasers != null) layout.Lasers.AddRange(lasers);

            bool hasStart = false, hasGoal = false;
            var teleGroups = new Dictionary<char, List<Vector2Int>>();

            for (int y = 0; y < rows.Count; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    char c = x < rows[y].Length ? rows[y][x] : '_';
                    var p = new Vector2Int(x, y);
                    var cell = new Cell { Kind = CellKind.Floor, Group = -1, LaserIndex = -1, Symbol = c };
                    switch (c)
                    {
                        case '.': break;
                        case '#': cell.Kind = CellKind.Wall; break;
                        case '_': case ' ': cell.Kind = CellKind.Void; break;
                        case '~': cell.Kind = CellKind.Water; break;
                        case 'o': cell.Kind = CellKind.LowObstacle; break;
                        case 'S': cell.IsStart = true; layout.Start = p; hasStart = true; break;
                        case 'G': cell.IsGoal = true; layout.Goal = p; hasGoal = true; break;
                        case 'e': cell.HasEnergy = true; layout.EnergyCells.Add(p); break;
                        case '1': case '2': case '3':
                            cell.Kind = CellKind.Console; cell.Group = c - '1'; layout.Consoles.Add(p); break;
                        case 'A': case 'B': case 'C':
                            cell.Kind = CellKind.Gate; cell.Group = c - 'A'; cell.InitiallyActive = false; layout.Gates.Add(p); break;
                        case 'a': case 'b': case 'c':
                            cell.Kind = CellKind.Gate; cell.Group = c - 'a'; cell.InitiallyActive = true; layout.Gates.Add(p); break;
                        case 'X': case 'Y': case 'Z':
                            cell.Kind = CellKind.Bridge; cell.Group = c - 'X'; cell.InitiallyActive = false; layout.Bridges.Add(p); break;
                        case 'x': case 'y': case 'z':
                            cell.Kind = CellKind.Bridge; cell.Group = c - 'x'; cell.InitiallyActive = true; layout.Bridges.Add(p); break;
                        case 'L': case 'M': case 'N':
                            int li = layout.Lasers.FindIndex(l => l.Key == c);
                            if (li < 0) throw new FormatException($"Laserul „{c}” de la ({x},{y}) nu are ritm configurat.");
                            cell.LaserIndex = li; layout.LaserCells.Add(p); break;
                        case 'T': case 'U':
                            cell.TeleportKey = c;
                            if (!teleGroups.TryGetValue(c, out var list)) teleGroups[c] = list = new List<Vector2Int>();
                            list.Add(p); layout.Teleporters.Add(p); break;
                        default:
                            throw new FormatException($"Simbol necunoscut „{c}” la ({x},{y}).");
                    }
                    layout._cells[x, y] = cell;
                }
            }

            if (!hasStart) throw new FormatException("Harta nu are poziție de start (S).");
            if (!hasGoal) throw new FormatException("Harta nu are destinație (G).");
            foreach (var kv in teleGroups)
            {
                if (kv.Value.Count != 2) throw new FormatException($"Teleportorul „{kv.Key}” trebuie să apară exact de două ori.");
                layout._teleportPartner[kv.Value[0]] = kv.Value[1];
                layout._teleportPartner[kv.Value[1]] = kv.Value[0];
            }
            return layout;
        }
    }
}
