using System;
using System.Collections.Generic;
using CodeBot.Core;
using UnityEngine;

namespace CodeBot.Data
{
    public enum Zone
    {
        Laboratory = 0,   // Zona 1 – Laboratorul
        Garden = 1,       // Zona 2 – Grădina tehnologică
        PowerPlant = 2    // Zona 3 – Centrala
    }

    public static class ZoneNames
    {
        public static string Name(Zone z)
        {
            switch (z)
            {
                case Zone.Laboratory: return "Laboratorul";
                case Zone.Garden: return "Grădina tehnologică";
                default: return "Centrala";
            }
        }

        public static string FullName(Zone z) => $"Zona {(int)z + 1} – {Name(z)}";
    }

    /// <summary>Ritmul unui grup de lasere, în formă serializabilă pentru inspector.</summary>
    [Serializable]
    public class LaserConfig
    {
        [Tooltip("Litera din hartă: L, M sau N")]
        public string key = "L";
        [Min(1)] public int period = 4;
        [Min(0)] public int onSteps = 2;
        [Min(0)] public int offset = 0;

        public LaserTiming ToTiming() => new LaserTiming(key[0], period, onSteps, offset);
    }

    /// <summary>
    /// Datele unui nivel (ScriptableObject). Sunt generate din Tools/levels.json de
    /// generatorul din editor, dar pot fi modificate și manual din inspector.
    /// Soluțiile NU sunt stocate aici, ca să nu ajungă la jucător.
    /// </summary>
    [CreateAssetMenu(menuName = "CodeBot/Level Data", fileName = "Level")]
    public class LevelData : ScriptableObject
    {
        [Header("Identificare")]
        public int number = 1;
        public Zone zone = Zone.Laboratory;
        public string title = "Nivel";
        [TextArea(2, 4)] public string objective = "Ajunge la destinație.";
        [TextArea(3, 8)] public string introduction = "";
        [TextArea(2, 5)] public string hint = "";

        [Header("Hartă (vezi legenda din LevelLayout)")]
        public string[] map = { "S.G" };
        public Direction startDirection = Direction.East;

        [Header("Reguli")]
        public CommandSet allowedCommands = CommandSet.Forward;
        [Tooltip("Comenzile introduse în acest nivel (evidențiate în prezentare).")]
        public CommandSet newCommands = CommandSet.None;
        [Tooltip("0 = fără limită de blocuri")]
        [Min(0)] public int blockLimit = 0;
        public List<LaserConfig> lasers = new List<LaserConfig>();

        public LevelLayout BuildLayout()
        {
            var timings = new List<LaserTiming>();
            foreach (var l in lasers) timings.Add(l.ToTiming());
            return LevelLayout.Parse(map, startDirection, timings);
        }

        public bool Allows(CommandType t) => (allowedCommands & CommandInfo.ToSet(t)) != 0;
    }
}
