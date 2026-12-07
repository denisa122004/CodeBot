using System;
using CodeBot.Game;
using UnityEngine;

namespace CodeBot.Audio
{
    public enum Sfx
    {
        Click,
        AddCommand,
        RemoveCommand,
        Error,
        Move,
        Turn,
        Jump,
        Land,
        Collect,
        Interact,
        Mechanism,
        Teleport,
        LaserZap,
        Bump,
        Splash,
        Fail,
        Success,
        Wait,
        Run,
        GameComplete
    }

    /// <summary>
    /// Sunetul jocului: muzică de fundal în buclă + efecte. Un singur obiect persistent între scene
    /// (DontDestroyOnLoad), ca muzica să nu se reia la fiecare nivel.
    /// Volumul final = volum general × volum categorie (din setări).
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [SerializeField] private SoundLibrary library;
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SaveSystem.SettingsChanged += ApplyVolumes;
            ApplyVolumes();
            if (library != null && library.music != null && musicSource != null)
            {
                musicSource.clip = library.music;
                musicSource.loop = true;
                musicSource.Play();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SaveSystem.SettingsChanged -= ApplyVolumes;
                Instance = null;
            }
        }

        public void ApplyVolumes()
        {
            var d = SaveSystem.Data;
            if (musicSource != null) musicSource.volume = d.masterVolume * d.musicVolume;
            if (sfxSource != null) sfxSource.volume = d.masterVolume * d.sfxVolume;
        }

        public void PlaySfx(Sfx id, float pitch = 1f)
        {
            if (library == null || sfxSource == null) return;
            if (!library.TryGet(id, out var e)) return;
            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(e.clip, e.volume <= 0f ? 1f : e.volume);
        }

        /// <summary>Scurtătură statică sigură: nu face nimic dacă nu există AudioManager (ex. în teste).</summary>
        public static void Play(Sfx id, float pitch = 1f)
        {
            if (Instance != null) Instance.PlaySfx(id, pitch);
        }
    }
}
