using System;
using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Суммирует спектр всех зарегистрированных в GameAudio источников и отдаёт
    /// Bands[] — логарифмические полосы 0..1 с авто-усилением и сглаживанием.
    /// Положи на любой объект сцены (один на сцену).
    /// </summary>
    public class AudioSpectrumAnalyzer : MonoBehaviour
    {
        public static AudioSpectrumAnalyzer Instance { get; private set; }

        [SerializeField] private int bandCount = 64;
        [SerializeField] private int fftSize = 1024;               // степень двойки 64..8192
        [SerializeField] private FFTWindow window = FFTWindow.BlackmanHarris;
        [SerializeField] private float minHz = 40f;
        [SerializeField] private float maxHz = 12000f;
        [SerializeField] private float attack = 30f;               // чем больше, тем быстрее рост
        [SerializeField] private float release = 7f;               // чем больше, тем быстрее спад
        [Tooltip("Как быстро падает авто-усиление (пик громкости).")]
        [SerializeField] private float agcDecay = 0.4f;

        public float[] Bands { get; private set; }
        public int BandCount => bandCount;
        /// <summary>Общая громкость 0..1 (для пульсации всего нимба).</summary>
        public float Level { get; private set; }

        private float[] total, tmp, raw;
        private int[] binStart, binEnd;
        private float agcPeak = 0.02f;

        private void Awake()
        {
            Instance = this;
            Bands = new float[bandCount];
            raw = new float[bandCount];
            total = new float[fftSize];
            tmp = new float[fftSize];
            BuildBands();
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void BuildBands()
        {
            float binHz = (AudioSettings.outputSampleRate * 0.5f) / fftSize;
            binStart = new int[bandCount];
            binEnd = new int[bandCount];
            for (int i = 0; i < bandCount; i++)
            {
                float f0 = minHz * Mathf.Pow(maxHz / minHz, (float)i / bandCount);
                float f1 = minHz * Mathf.Pow(maxHz / minHz, (float)(i + 1) / bandCount);
                int b0 = Mathf.Clamp(Mathf.FloorToInt(f0 / binHz), 0, fftSize - 1);
                int b1 = Mathf.Clamp(Mathf.CeilToInt(f1 / binHz), b0 + 1, fftSize);
                binStart[i] = b0;
                binEnd[i] = b1;
            }
        }

        private void Update()
        {
            Array.Clear(total, 0, total.Length);

            var list = GameAudio.Sources;
            for (int i = 0; i < list.Count; i++)
            {
                var src = list[i];
                if (src == null || !src.isPlaying) continue;
                src.GetSpectrumData(tmp, 0, window);
                for (int k = 0; k < total.Length; k++) total[k] += tmp[k];
            }

            float frameMax = 0f;
            for (int b = 0; b < bandCount; b++)
            {
                float sum = 0f;
                for (int k = binStart[b]; k < binEnd[b]; k++) sum += total[k];
                float v = sum / (binEnd[b] - binStart[b]);
                // Компенсация: на высоких частотах энергия меньше
                v *= 1f + (float)b / bandCount * 3f;
                raw[b] = v;
                if (v > frameMax) frameMax = v;
            }

            agcPeak = Mathf.Max(agcPeak * Mathf.Exp(-agcDecay * Time.deltaTime), frameMax, 0.005f);

            float levelSum = 0f;
            for (int b = 0; b < bandCount; b++)
            {
                float target = Mathf.Pow(Mathf.Clamp01(raw[b] / agcPeak), 0.8f);
                float speed = target > Bands[b] ? attack : release;
                Bands[b] = Mathf.Lerp(Bands[b], target, 1f - Mathf.Exp(-speed * Time.deltaTime));
                levelSum += Bands[b];
            }
            Level = levelSum / bandCount;
        }
    }
}
