using System;
using UnityEngine;

namespace CodeBot.Game
{
    /// <summary>Datele salvate local (progres + setări). Serializate ca JSON în PlayerPrefs.</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        /// <summary>Indexul (de la 0) al celui mai avansat nivel deblocat.</summary>
        public int highestUnlocked = 0;
        public bool[] completed = new bool[0];
        /// <summary>Cel mai mic număr de blocuri folosit la câștig (0 = necâștigat).</summary>
        public int[] bestBlocks = new int[0];
        /// <summary>Indexul ultimului nivel jucat (pentru Continuă).</summary>
        public int lastPlayed = 0;
        public bool gameFinished = false;

        public float masterVolume = 0.8f;
        public float musicVolume = 0.5f;
        public float sfxVolume = 0.8f;
        public bool fullscreen = true;

        public void EnsureSize(int levelCount)
        {
            if (completed.Length < levelCount) Array.Resize(ref completed, levelCount);
            if (bestBlocks.Length < levelCount) Array.Resize(ref bestBlocks, levelCount);
        }
    }

    /// <summary>
    /// Salvarea locală (offline) prin PlayerPrefs. Progresul rămâne după închiderea jocului.
    /// Pe macOS PlayerPrefs se scriu în ~/Library/Preferences/&lt;bundle id&gt;.plist.
    /// </summary>
    public static class SaveSystem
    {
        public const int LevelCount = 12;

        /// <summary>Cheia folosită în PlayerPrefs. Testele o schimbă ca să nu atingă salvarea reală.</summary>
        public static string Key = "CodeBot.Save.v1";

        private static SaveData _data;

        public static event Action SettingsChanged;

        public static SaveData Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        public static void Load()
        {
            _data = null;
            string json = PlayerPrefs.GetString(Key, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { _data = JsonUtility.FromJson<SaveData>(json); }
                catch (Exception e) { Debug.LogWarning("Salvare coruptă, se folosesc valorile implicite: " + e.Message); }
            }
            if (_data == null) _data = new SaveData();
            _data.EnsureSize(LevelCount);
            _data.highestUnlocked = Mathf.Clamp(_data.highestUnlocked, 0, LevelCount - 1);
        }

        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }

        public static bool IsUnlocked(int index) => index >= 0 && index < LevelCount && index <= Data.highestUnlocked;
        public static bool IsCompleted(int index) => index >= 0 && index < Data.completed.Length && Data.completed[index];
        public static int BestBlocks(int index) => index >= 0 && index < Data.bestBlocks.Length ? Data.bestBlocks[index] : 0;

        public static bool HasProgress
        {
            get
            {
                if (Data.highestUnlocked > 0) return true;
                foreach (var c in Data.completed) if (c) return true;
                return false;
            }
        }

        /// <summary>Marchează nivelul câștigat și deblochează următorul. Salvează imediat.</summary>
        public static void MarkCompleted(int index, int blocksUsed)
        {
            Data.EnsureSize(LevelCount);
            Data.completed[index] = true;
            if (Data.bestBlocks[index] == 0 || blocksUsed < Data.bestBlocks[index]) Data.bestBlocks[index] = blocksUsed;
            if (index + 1 < LevelCount) Data.highestUnlocked = Mathf.Max(Data.highestUnlocked, index + 1);
            if (index == LevelCount - 1) Data.gameFinished = true;
            Save();
        }

        public static void SetLastPlayed(int index)
        {
            Data.lastPlayed = Mathf.Clamp(index, 0, LevelCount - 1);
            Save();
        }

        /// <summary>
        /// Nivelul deschis de „Continuă”: primul nivel deblocat și necâștigat;
        /// dacă toate sunt câștigate, ultimul nivel jucat.
        /// </summary>
        public static int ContinueLevelIndex()
        {
            for (int i = 0; i <= Data.highestUnlocked && i < LevelCount; i++)
                if (!IsCompleted(i)) return i;
            return Mathf.Clamp(Data.lastPlayed, 0, LevelCount - 1);
        }

        /// <summary>Șterge progresul (dar păstrează setările audio/ecran). Apelat doar după confirmare.</summary>
        public static void ResetProgress()
        {
            var d = Data;
            d.highestUnlocked = 0;
            d.completed = new bool[LevelCount];
            d.bestBlocks = new int[LevelCount];
            d.lastPlayed = 0;
            d.gameFinished = false;
            Save();
        }

        public static void SetVolumes(float master, float music, float sfx)
        {
            Data.masterVolume = Mathf.Clamp01(master);
            Data.musicVolume = Mathf.Clamp01(music);
            Data.sfxVolume = Mathf.Clamp01(sfx);
            Save();
            SettingsChanged?.Invoke();
        }

        public static void SetFullscreen(bool on)
        {
            Data.fullscreen = on;
            Save();
            SettingsChanged?.Invoke();
        }

        /// <summary>Doar pentru teste: uită datele din memorie.</summary>
        public static void ClearCacheForTests() => _data = null;
    }
}
