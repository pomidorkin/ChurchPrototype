using System;
using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Суммирует спектр всех зарегистрированных в GameAudio источников и отдаёт Bands[] — полосы 0..1.
    ///
    /// Конвейер на каждый кадр:
    ///  1. FFT каждого играющего источника (GetSpectrumData) → сумма амплитуд, только до maxHz;
    ///  2. логарифмические полосы: узкие низкие полосы интерполируются между бинами, широкие высокие усредняются;
    ///  3. наклон спектра (tilt, дБ/октаву): высокие частоты усиливаются, басы ослабляются — выравнивает амплитуду;
    ///  4. перевод в дБ и нормировка по динамическому диапазону (потолок следует за громкостью, rangeDb ниже него);
    ///  5. сглаживание: быстрый взлёт (attack) и линейное плавное падение (fallPerSecond).
    /// Нагрузка: основной расход — FFT источников; остальное — несколько сотен операций на кадр.
    /// Положи на любой объект сцены (один на сцену).
    /// </summary>
    public class AudioSpectrumAnalyzer : MonoBehaviour
    {
        public static AudioSpectrumAnalyzer Instance { get; private set; }

        [Header("Spectrum")]
        [SerializeField] private int bandCount = 64;
        [Tooltip("Степень двойки 64..8192. Больше = точнее низы, но дороже. 1024 — для слабых устройств.")]
        [SerializeField] private int fftSize = 2048;
        [SerializeField] private FFTWindow window = FFTWindow.BlackmanHarris;
        [SerializeField] private float minHz = 40f;
        [SerializeField] private float maxHz = 14000f;

        [Header("Equalization (выравнивание низов и верхов)")]
        [Tooltip("Наклон в дБ на октаву выше опорной частоты. 3 = розовый шум, 4.5 = типичный анализатор. Выше — сильнее подъём верхов.")]
        [SerializeField] private float tiltDbPerOctave = 4.5f;
        [SerializeField] private float tiltReferenceHz = 1000f;

        [Header("Dynamic range")]
        [Tooltip("Сколько дБ ниже самого громкого уровня ещё рисуется. Меньше = контрастнее и 'резче', больше = ровнее.")]
        [SerializeField] private float rangeDb = 50f;
        [Tooltip("Нижний предел потолка: в тишине шум не раздувается до полной высоты.")]
        [SerializeField] private float minCeilingDb = -50f;
        [Tooltip("Как быстро потолок опускается после громкого момента, дБ в секунду.")]
        [SerializeField] private float ceilingFallDbPerSecond = 6f;
        [Tooltip("Показатель степени итоговой высоты: >1 — тише и контрастнее, <1 — ярче.")]
        [SerializeField] private float contrast = 1f;

        [Header("Smoothing")]
        [Tooltip("Скорость взлёта. Чем больше, тем резче реакция на пики.")]
        [SerializeField] private float attack = 40f;
        [Tooltip("Скорость падения (доля высоты в секунду). 2 = за полсекунды с максимума до нуля.")]
        [SerializeField] private float fallPerSecond = 2.2f;

        public float[] Bands { get; private set; }
        public int BandCount => bandCount;
        /// <summary>Средняя высота всех полос 0..1 (для пульсации всего нимба).</summary>
        public float Level { get; private set; }

        private float[] total, tmp, tiltGain, frac, dbs;
        private int[] binA, binB;
        private bool[] interpolated;
        private int usedBins;
        private float ceilingDb = -50f;

        private void Awake()
        {
            Instance = this;
            Rebuild();
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (Application.isPlaying && Bands != null) Rebuild();   // крути параметры прямо в Play Mode
        }
#endif

        private void Rebuild()
        {
            fftSize = Mathf.ClosestPowerOfTwo(Mathf.Clamp(fftSize, 64, 8192));
            bandCount = Mathf.Clamp(bandCount, 4, 256);

            float sampleRate = AudioSettings.outputSampleRate;
            float nyquist = sampleRate * 0.5f;
            maxHz = Mathf.Min(maxHz, nyquist * 0.98f);
            minHz = Mathf.Clamp(minHz, 10f, maxHz * 0.5f);

            float binHz = nyquist / fftSize;
            usedBins = Mathf.Clamp(Mathf.CeilToInt(maxHz / binHz) + 2, 4, fftSize);

            Bands = new float[bandCount];
            dbs = new float[bandCount];
            tiltGain = new float[bandCount];
            frac = new float[bandCount];
            binA = new int[bandCount];
            binB = new int[bandCount];
            interpolated = new bool[bandCount];
            total = new float[fftSize];
            tmp = new float[fftSize];

            float ratio = maxHz / minHz;
            for (int i = 0; i < bandCount; i++)
            {
                float f0 = minHz * Mathf.Pow(ratio, (float)i / bandCount);
                float f1 = minHz * Mathf.Pow(ratio, (float)(i + 1) / bandCount);
                float fc = Mathf.Sqrt(f0 * f1);                      // геометрический центр полосы
                float widthBins = (f1 - f0) / binHz;

                if (widthBins < 1.5f)
                {
                    // Узкая низкая полоса: берём значение в её центре, интерполируя между двумя бинами (без "ступенек")
                    float centerBin = fc / binHz;
                    int a = Mathf.Clamp((int)centerBin, 0, usedBins - 2);
                    interpolated[i] = true;
                    binA[i] = a;
                    frac[i] = Mathf.Clamp01(centerBin - a);
                }
                else
                {
                    // Широкая высокая полоса: среднее по всем её бинам
                    int s = Mathf.Clamp(Mathf.RoundToInt(f0 / binHz), 0, usedBins - 1);
                    int e = Mathf.Clamp(Mathf.RoundToInt(f1 / binHz), s + 1, usedBins);
                    binA[i] = s;
                    binB[i] = e;
                }

                // Наклон: +tilt дБ на каждую октаву выше опорной частоты (ниже — минус). Считается один раз.
                float octaves = Mathf.Log(fc / tiltReferenceHz, 2f);
                tiltGain[i] = Mathf.Pow(10f, tiltDbPerOctave * octaves / 20f);
            }

            ceilingDb = minCeilingDb;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Array.Clear(total, 0, usedBins);

            // 1. Спектр всех играющих источников. Источник с клипом, который ещё не начал играть
            //    (запланированный в BeatConductor), пропускаем: у него timeSamples == 0 и в спектре тишина.
            //    SFX (PlayOneShot, clip == null) этому правилу не подчиняются и учитываются всегда.
            var list = GameAudio.Sources;
            for (int i = 0; i < list.Count; i++)
            {
                var src = list[i];
                if (src == null || !src.isPlaying) continue;
                if (src.clip != null && src.timeSamples == 0) continue;

                src.GetSpectrumData(tmp, 0, window);
                for (int k = 0; k < usedBins; k++) total[k] += tmp[k];
            }

            // 2-3. Полосы → наклон → дБ
            float frameMaxDb = -200f;
            for (int b = 0; b < bandCount; b++)
            {
                float v;
                if (interpolated[b])
                {
                    v = Mathf.Lerp(total[binA[b]], total[binA[b] + 1], frac[b]);
                }
                else
                {
                    float sum = 0f;
                    int e = binB[b];
                    for (int k = binA[b]; k < e; k++) sum += total[k];
                    v = sum / (e - binA[b]);
                }

                float db = 20f * Mathf.Log10(Mathf.Max(v * tiltGain[b], 1e-9f));
                dbs[b] = db;
                if (db > frameMaxDb) frameMaxDb = db;
            }

            // 4. Потолок мгновенно поднимается за громкими моментами и медленно опускается
            ceilingDb = Mathf.Max(frameMaxDb, ceilingDb - ceilingFallDbPerSecond * dt, minCeilingDb);
            float floorDb = ceilingDb - rangeDb;
            float invRange = 1f / rangeDb;

            // 5. Нормировка и сглаживание: быстрый взлёт, линейное падение
            float attackK = 1f - Mathf.Exp(-attack * dt);
            float fall = fallPerSecond * dt;
            float levelSum = 0f;

            for (int b = 0; b < bandCount; b++)
            {
                float t = Mathf.Clamp01((dbs[b] - floorDb) * invRange);
                if (contrast != 1f) t = Mathf.Pow(t, contrast);

                float cur = Bands[b];
                cur = t > cur ? Mathf.Lerp(cur, t, attackK) : Mathf.Max(t, cur - fall);
                Bands[b] = cur;
                levelSum += cur;
            }
            Level = levelSum / bandCount;
        }
    }
}