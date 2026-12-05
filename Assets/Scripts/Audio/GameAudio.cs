using System;
using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Реестр игровых AudioSource. Визуализатор анализирует ТОЛЬКО зарегистрированные источники,
    /// поэтому звуки меню (не регистрируются) на нимб не влияют.
    /// </summary>
    public static class GameAudio
    {
        private static readonly List<AudioSource> sources = new List<AudioSource>();
        public static IReadOnlyList<AudioSource> Sources => sources;

        private static float musicVolume = 1f;
        public static float MusicVolume
        {
            get => musicVolume;
            set { musicVolume = Mathf.Clamp01(value); MusicVolumeChanged?.Invoke(musicVolume); }
        }
        public static float SfxVolume { get; set; } = 1f;
        public static event Action<float> MusicVolumeChanged;

        public static void Register(AudioSource s)   { if (s != null && !sources.Contains(s)) sources.Add(s); }
        public static void Unregister(AudioSource s) { sources.Remove(s); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { sources.Clear(); MusicVolumeChanged = null; }
    }
}
