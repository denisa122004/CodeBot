using System;
using UnityEngine;

namespace CodeBot.Audio
{
    /// <summary>Asocierea dintre efecte și fișierele audio (asset ScriptableObject).</summary>
    [CreateAssetMenu(menuName = "CodeBot/Sound Library", fileName = "SoundLibrary")]
    public class SoundLibrary : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public Sfx id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume;
        }

        public AudioClip music;
        public Entry[] effects = new Entry[0];

        public bool TryGet(Sfx id, out Entry entry)
        {
            foreach (var e in effects)
                if (e.id == id && e.clip != null) { entry = e; return true; }
            entry = default;
            return false;
        }
    }
}
