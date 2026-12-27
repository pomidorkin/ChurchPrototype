using System;
using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    public enum AudioChannel
    {
        Master,    // общая громкость
        Music,     // главная музыка раунда (бит класса и дорожки оружия)
        Sfx,       // эффекты (попадания, взрывы...)
        Ambient    // фоновая музыка (пад)
    }

    /// <summary>Громкости, которые лежат в сохранении под ключом "audio".</summary>
    [Serializable]
    public class AudioSettingsData
    {
        public float master = 1f, music = 1f, sfx = 1f, ambient = 1f;
    }

    /// <summary>
    /// Аудио-менеджер: реестр игровых AudioSource + громкости каналов (сохраняются автоматически).
    ///
    /// Звуки меню в реестр НЕ регистрируются — визуализатор на них не реагирует; при желании
    /// учитывай в них громкость сам: GameAudio.EffectiveSfx.
    /// Значения слайдера 0..1 переводятся в громкость квадратично — так ползунок ощущается линейным на слух.
    /// Использование:  GameAudio.SetVolume(AudioChannel.Music, 0.5f);  /  GameAudio.GetVolume(...)
    /// </summary>
    public static class GameAudio
    {
        private const string SaveKey = "audio";

        private static readonly List<AudioSource> sources = new List<AudioSource>();
        public static IReadOnlyList<AudioSource> Sources => sources;

        private static AudioSettingsData data;
        private static AudioSettingsData Data
        {
            get
            {
                if (data == null) data = SaveSystem.Get<AudioSettingsData>(SaveKey);
                return data;
            }
        }

        /// <summary>Любая громкость изменилась — пересчитай громкости своих источников.</summary>
        public static event Action VolumesChanged;

        public static void Register(AudioSource s) { if (s != null && !sources.Contains(s)) sources.Add(s); }
        public static void Unregister(AudioSource s) { sources.Remove(s); }

        // ── Настройки (значения 0..1 как на слайдере) ────────────────────────────

        public static float GetVolume(AudioChannel ch)
        {
            switch (ch)
            {
                case AudioChannel.Master: return Data.master;
                case AudioChannel.Music: return Data.music;
                case AudioChannel.Sfx: return Data.sfx;
                default: return Data.ambient;
            }
        }

        public static void SetVolume(AudioChannel ch, float value)
        {
            value = Mathf.Clamp01(value);
            switch (ch)
            {
                case AudioChannel.Master: Data.master = value; break;
                case AudioChannel.Music: Data.music = value; break;
                case AudioChannel.Sfx: Data.sfx = value; break;
                default: Data.ambient = value; break;
            }
            SaveSystem.MarkDirty();
            VolumesChanged?.Invoke();
        }

        // ── Итоговые громкости для источников (master × канал, с кривой) ─────────

        public static float EffectiveMusic => Curve(Data.master) * Curve(Data.music);
        public static float EffectiveSfx => Curve(Data.master) * Curve(Data.sfx);
        public static float EffectiveAmbient => Curve(Data.master) * Curve(Data.ambient);

        private static float Curve(float x) => x * x;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { sources.Clear(); data = null; VolumesChanged = null; }
    }
}