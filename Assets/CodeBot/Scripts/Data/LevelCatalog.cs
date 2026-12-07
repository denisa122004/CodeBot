using System.Collections.Generic;
using UnityEngine;

namespace CodeBot.Data
{
    /// <summary>Lista ordonată a nivelurilor jocului. Un singur asset, referit din scene.</summary>
    [CreateAssetMenu(menuName = "CodeBot/Level Catalog", fileName = "LevelCatalog")]
    public class LevelCatalog : ScriptableObject
    {
        public List<LevelData> levels = new List<LevelData>();

        public int Count => levels.Count;

        public LevelData Get(int index) => index >= 0 && index < levels.Count ? levels[index] : null;
    }
}
