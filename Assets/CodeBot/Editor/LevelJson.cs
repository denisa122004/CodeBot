using System;
using System.Collections.Generic;
using System.IO;
using CodeBot.Core;
using CodeBot.Data;
using UnityEngine;

namespace CodeBot.EditorTools
{
    /// <summary>
    /// Modelul fișierului Tools/levels.json – sursa unică a definițiilor de nivel
    /// (folosită de generator, de teste și de solverul Python din Tools/).
    /// Fișierul conține și soluțiile, dar el nu face parte din build.
    /// </summary>
    [Serializable]
    public class LevelJsonFile
    {
        public List<LevelJsonEntry> levels = new List<LevelJsonEntry>();
    }

    [Serializable]
    public class LevelJsonEntry
    {
        public int number;
        public int zone;
        public string title;
        public string objective;
        public string introduction;
        public string hint;
        public string dir;
        public string commands;
        public string newCommands;
        public int limit;
        public List<LaserConfig> lasers = new List<LaserConfig>();
        public string[] map;
        public string solution;

        public Direction StartDirection => DirectionExtensions.Parse(string.IsNullOrEmpty(dir) ? 'E' : dir[0]);

        public LevelLayout BuildLayout()
        {
            var timings = new List<LaserTiming>();
            foreach (var l in lasers) timings.Add(l.ToTiming());
            return LevelLayout.Parse(map, StartDirection, timings);
        }
    }

    public static class LevelJson
    {
        /// <summary>Calea absolută: &lt;proiect&gt;/Tools/levels.json</summary>
        public static string FilePath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Tools", "levels.json"));

        public static LevelJsonFile Load()
        {
            string path = FilePath;
            if (!File.Exists(path)) throw new FileNotFoundException("Nu găsesc definițiile nivelurilor", path);
            var file = JsonUtility.FromJson<LevelJsonFile>(File.ReadAllText(path));
            if (file == null || file.levels == null || file.levels.Count == 0)
                throw new InvalidDataException("Tools/levels.json nu conține niveluri.");
            return file;
        }

        /// <summary>Copiază o definiție JSON într-un asset LevelData (fără soluție).</summary>
        public static void CopyTo(LevelJsonEntry src, LevelData dst)
        {
            dst.number = src.number;
            dst.zone = (Zone)src.zone;
            dst.title = src.title;
            dst.objective = src.objective;
            dst.introduction = src.introduction;
            dst.hint = src.hint;
            dst.map = (string[])src.map.Clone();
            dst.startDirection = src.StartDirection;
            dst.allowedCommands = CommandInfo.ParseSet(src.commands ?? "");
            dst.newCommands = CommandInfo.ParseSet(src.newCommands ?? "");
            dst.blockLimit = src.limit;
            dst.lasers = new List<LaserConfig>();
            foreach (var l in src.lasers)
                dst.lasers.Add(new LaserConfig { key = l.key, period = l.period, onSteps = l.onSteps, offset = l.offset });
        }
    }
}
