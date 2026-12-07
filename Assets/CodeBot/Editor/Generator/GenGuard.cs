using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

namespace CodeBot.EditorTools
{
    /// <summary>
    /// Protecția generatorului împotriva suprascrierii modificărilor manuale.
    ///
    /// După fiecare generare se salvează amprenta (SHA-1) fiecărui fișier generat în
    /// Assets/CodeBot/Generated/generation_manifest.json. La rularea următoare, înainte de a rescrie un fișier,
    /// generatorul compară amprenta actuală cu cea salvată:
    ///   - identică → fișierul nu a fost modificat de mână și poate fi regenerat;
    ///   - diferită → fișierul a fost modificat manual: în editor se cere confirmarea,
    ///     în batch mode fișierul este păstrat (dacă nu se folosește -codebotForce).
    /// Asset-urile existente sunt actualizate pe loc (GUID-urile se păstrează), deci nu apar dubluri.
    /// </summary>
    public static class GenGuard
    {
        public const string ManifestPath = "Assets/CodeBot/Generated/generation_manifest.json";

        [Serializable]
        private class Manifest
        {
            public List<string> paths = new List<string>();
            public List<string> hashes = new List<string>();
        }

        private static Dictionary<string, string> _hashes;
        private static bool? _overwriteAll;
        public static readonly List<string> Skipped = new List<string>();

        public static bool Force =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-codebotForce") >= 0;

        public static void Begin()
        {
            _hashes = new Dictionary<string, string>();
            _overwriteAll = Force ? true : (bool?)null;
            Skipped.Clear();
            if (File.Exists(ManifestPath))
            {
                var m = JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
                if (m != null)
                    for (int i = 0; i < m.paths.Count && i < m.hashes.Count; i++) _hashes[m.paths[i]] = m.hashes[i];
            }
        }

        /// <summary>True dacă fișierul poate fi (re)scris de generator.</summary>
        public static bool CanWrite(string assetPath)
        {
            if (_hashes == null) Begin();
            if (!File.Exists(assetPath)) return true;
            if (!_hashes.TryGetValue(assetPath, out var known))
            {
                // fișier existent, dar negenerat de noi (sau manifest șters) – îl tratăm ca manual
                return Decide(assetPath, "nu apare în manifestul generatorului");
            }
            if (Hash(assetPath) == known) return true;
            return Decide(assetPath, "a fost modificat după ultima generare");
        }

        private static bool Decide(string path, string why)
        {
            if (_overwriteAll.HasValue) { if (!_overwriteAll.Value) Skipped.Add(path); return _overwriteAll.Value; }
            if (Application.isBatchMode)
            {
                Debug.LogWarning($"[CodeBot] Păstrez {path}: {why}. Rulează cu -codebotForce pentru a-l regenera.");
                Skipped.Add(path);
                return false;
            }
            int choice = EditorUtility.DisplayDialogComplex("CodeBot – modificare manuală detectată",
                $"Fișierul\n{path}\n{why}.\n\nRegenerarea îl va suprascrie.",
                "Suprascrie", "Păstrează", "Suprascrie tot");
            if (choice == 2) { _overwriteAll = true; return true; }
            if (choice == 1) { Skipped.Add(path); return false; }
            return true;
        }

        /// <summary>Înregistrează amprenta unui fișier după ce a fost scris.</summary>
        public static void Record(string assetPath)
        {
            if (_hashes == null) Begin();
            if (File.Exists(assetPath)) _hashes[assetPath] = Hash(assetPath);
        }

        public static void End()
        {
            if (_hashes == null) return;
            var m = new Manifest();
            foreach (var kv in _hashes)
            {
                if (!File.Exists(kv.Key)) continue;
                // reîmprospătăm amprentele: Unity poate reformata fișierele la salvare
                m.paths.Add(kv.Key);
                m.hashes.Add(Skipped.Contains(kv.Key) ? kv.Value : Hash(kv.Key));
            }
            Directory.CreateDirectory(Path.GetDirectoryName(ManifestPath));
            File.WriteAllText(ManifestPath, JsonUtility.ToJson(m, true));
            AssetDatabase.ImportAsset(ManifestPath);
        }

        public static string Hash(string path)
        {
            using (var sha = SHA1.Create())
            {
                var bytes = File.ReadAllBytes(path);
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
            }
        }

        public static void EnsureFolder(string assetFolder)
        {
            if (AssetDatabase.IsValidFolder(assetFolder)) return;
            string parent = Path.GetDirectoryName(assetFolder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(assetFolder));
        }
    }
}
