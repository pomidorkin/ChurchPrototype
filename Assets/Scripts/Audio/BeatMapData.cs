using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Хранит аудиоклип и запечённые таймстемпы битов для одного слоя-оружия.
    ///
    /// ВАЖНО: loopBars определяет длину петли ЭТОГО конкретного трека.
    /// Трек лупится каждые loopBars тактов независимо от других треков,
    /// но все треки синхронизированы с глобальным счётчиком тактов BeatManager.
    ///
    /// Пример: masterBarsPerLoop = 8 (общая длина песни)
    ///   Барабаны: loopBars = 8 → лупятся каждые 8 тактов
    ///   Синт:     loopBars = 4 → лупятся каждые 4 такта (2 раза за 8 тактов)
    ///   Бас:      loopBars = 2 → лупятся каждые 2 такта (4 раза за 8 тактов)
    /// </summary>
    [CreateAssetMenu(fileName = "BeatMap_New", menuName = "Audio/Beat Map")]
    public class BeatMapData : ScriptableObject
    {
        [Header("Audio")]
        [Tooltip("Аудиоклип этого слоя (барабаны, синт и т.д.)")]
        public AudioClip clip;

        [Header("Loop Length")]
        [Tooltip(
            "Количество тактов в петле ЭТОГО трека.\n" +
            "0 = использовать masterBarsPerLoop из BeatManager.\n\n" +
            "Примеры при masterBarsPerLoop = 8:\n" +
            "  loopBars = 8 → лупится каждые 8 тактов\n" +
            "  loopBars = 4 → лупится каждые 4 такта\n" +
            "  loopBars = 2 → лупится каждые 2 такта"
        )]
        [Min(0)]
        public int loopBars = 0;

        [Header("Beat Timestamps")]
        [Tooltip(
            "Временные метки (в секундах от начала клипа) когда оружие должно выстрелить.\n" +
            "Таймстемпы должны укладываться в длину петли (loopBars × barDuration).\n" +
            "Генерируются через Window → Audio → Beat Map Baker."
        )]
        public float[] beatTimestamps = new float[0];

        [Header("Join Policy")]
        [Tooltip(
            "На каких тактах (глобальный счётчик % masterBarsPerLoop) " +
            "новый персонаж может подключиться к этому слою.\n" +
            "0 = первый такт, 1 = второй и т.д.\n\n" +
            "Примеры (masterBarsPerLoop = 8):\n" +
            "  []        → любой следующий такт\n" +
            "  [0]       → только начало мастер-петли\n" +
            "  [0, 4]    → начало или середина мастер-петли\n" +
            "  [0, 2, 4, 6] → каждые 2 такта"
        )]
        public int[] allowedJoinBars = new int[0];

#if UNITY_EDITOR
        [Header("Baker Helper (только для редактора)")]
        [Tooltip("BPM. Должен совпадать с BPM в BeatManager / MusicPreset.")]
        public float bpm = 126f;

        [Tooltip("Beats per bar (обычно 4).")]
        public int beatsPerBar = 4;

        [Tooltip(
            "Тактов для запекания. Обычно совпадает с loopBars.\n" +
            "Таймстемп генерируется для каждого бита в этом диапазоне."
        )]
        public int barsInLoop = 4;

        public void BakeEveryBeat()
        {
            if (bpm <= 0f) return;
            double beatInterval = 60.0 / bpm;
            int    total        = barsInLoop * beatsPerBar;
            beatTimestamps      = new float[total];
            for (int i = 0; i < total; i++)
                beatTimestamps[i] = (float)(i * beatInterval);
            UnityEditor.EditorUtility.SetDirty(this);
        }

        public void BakeEveryNBeats(int n)
        {
            if (bpm <= 0f || n <= 0) return;
            double beatInterval = 60.0 / bpm;
            int    total        = barsInLoop * beatsPerBar / n;
            beatTimestamps      = new float[total];
            for (int i = 0; i < total; i++)
                beatTimestamps[i] = (float)(i * n * beatInterval);
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}