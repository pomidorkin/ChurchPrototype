using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>Слой = один трек (бит Библии или оружие), играющий петлями и стреляющий по таймстемпам.</summary>
    public sealed class BeatLayer
    {
        public BeatMapData Data { get; internal set; }
        /// <summary>false пока слой ждёт своего такта (join policy) — оружие ещё "молчит".</summary>
        public bool IsPlaying => !pending && !removed;

        internal AudioSource srcA, srcB;
        internal bool useA = true;
        internal long joinBar, nextBar;
        internal int loopBars, nextBeat, refCount;
        internal double loopStartDsp;
        internal bool pending, removed;
        internal Action onBeat;

        internal AudioSource Active => useA ? srcA : srcB;
        internal AudioSource Standby => useA ? srcB : srcA;
    }

    /// <summary>
    /// Адаптация BeatManager. Отличия от старой версии:
    ///  • нет Watermelon/AudioController/GunBeatRegistry/MusicPresetDatabase;
    ///  • темп берётся из ClassData (SetClass), а не из пресета уровня;
    ///  • слой ищется по BeatMapData, а не по gunId; несколько свечей одного оружия делят слой (refCount);
    ///  • у слоя есть IsPlaying — свеча начинает гореть, когда её дорожка реально заиграла;
    ///  • удаляемый слой плавно затухает; все источники регистрируются в GameAudio (визуализатор);
    ///  • события BarStarted / BeatPhase для визуала.
    /// Логика эпохи (epochDspTime) и ping-pong буферов сохранена.
    /// </summary>
    public class BeatConductor : MonoBehaviour
    {
        public static BeatConductor Instance { get; private set; }

        [SerializeField] private float lookAheadSeconds = 0.05f;
        [SerializeField] private float fadeOutSeconds = 0.25f;
        [SerializeField] private AudioSource ambientSource;

        private float ambientBase = 0.4f;
        private float bpm = 100f;
        private int beatsPerBar = 4;
        private int masterBars = 4;

        private double epoch = -1;
        private long lastBar = -1;

        private readonly List<BeatLayer> layers = new List<BeatLayer>();
        private readonly Dictionary<BeatMapData, BeatLayer> byMap = new Dictionary<BeatMapData, BeatLayer>();

        public bool IsRunning => epoch >= 0;
        public double BeatDuration => 60.0 / bpm;
        public double BarDuration => BeatDuration * beatsPerBar;
        public int MasterBars => masterBars;
        public long CurrentBar => IsRunning ? AbsoluteBar(AudioSettings.dspTime) : 0;
        /// <summary>Фаза внутри текущей доли 0..1 (для пульсаций UI).</summary>
        public float BeatPhase => IsRunning
            ? (float)(((AudioSettings.dspTime - epoch) % BeatDuration) / BeatDuration) : 0f;

        public event Action<long> BarStarted;

        private long AbsoluteBar(double dsp) => IsRunning ? (long)Math.Floor((dsp - epoch) / BarDuration) : 0;
        private double DspOfBar(long bar) => epoch + bar * BarDuration;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            GameAudio.VolumesChanged += ApplyVolumes;
            if (ambientSource != null) GameAudio.Register(ambientSource);
        }

        private void OnDestroy()
        {
            GameAudio.VolumesChanged -= ApplyVolumes;
            if (ambientSource != null) GameAudio.Unregister(ambientSource);
            if (Instance == this) Instance = null;
        }

        // ── Public API ───────────────────────────────────────────────────────────

        /// <summary>Настроить часы под класс. Вызывать до регистрации слоёв.</summary>
        public void SetClass(ClassData c)
        {
            StopAll();
            bpm = Mathf.Max(c.bpm, 1f);
            beatsPerBar = Mathf.Max(c.beatsPerBar, 1);
            masterBars = Mathf.Max(c.barsPerLoop, 1);

            if (ambientSource != null)
            {
                ambientSource.clip = c.ambientClip;
                ambientSource.loop = true;
                ambientBase = c.ambientVolume;
                ambientSource.volume = ambientBase * GameAudio.EffectiveAmbient;
            }
        }

        public BeatLayer RegisterLayer(BeatMapData map, Action onBeat)
        {
            if (map == null || map.clip == null)
            {
                Debug.LogWarning("[BeatConductor] BeatMapData или clip не назначен.");
                return null;
            }
            if (map.beatTimestamps == null || map.beatTimestamps.Length == 0)
                Debug.LogWarning($"[BeatConductor] '{map.name}': beatTimestamps пустой — оружие не будет стрелять.");

            if (byMap.TryGetValue(map, out var existing))
            {
                existing.refCount++;
                existing.onBeat += onBeat;
                return existing;
            }

            int ownLoopBars = map.loopBars > 0 ? map.loopBars : masterBars;
            var layer = new BeatLayer
            {
                Data = map,
                loopBars = ownLoopBars,
                refCount = 1,
                onBeat = onBeat,
                srcA = CreateSource(map.clip),
                srcB = CreateSource(map.clip)
            };

            double dsp = AudioSettings.dspTime;
            if (!IsRunning)
            {
                epoch = dsp + 0.1;
                lastBar = -1;
                layer.joinBar = 0;
                layer.loopStartDsp = epoch;
                layer.nextBar = ownLoopBars;
                Schedule(layer.srcA, map.clip, epoch);
                Schedule(layer.srcB, map.clip, DspOfBar(ownLoopBars));
                if (ambientSource != null && ambientSource.clip != null && !ambientSource.isPlaying)
                    ambientSource.PlayScheduled(epoch);
            }
            else
            {
                long joinBar = NextJoinBar(map.allowedJoinBars);
                layer.joinBar = joinBar;
                layer.nextBar = joinBar + ownLoopBars;
                layer.pending = true;
                Schedule(layer.srcA, map.clip, DspOfBar(joinBar));
            }

            layers.Add(layer);
            byMap[map] = layer;
            return layer;
        }

        public void UnregisterLayer(BeatLayer layer, Action onBeat)
        {
            if (layer == null || layer.removed) return;
            layer.onBeat -= onBeat;
            layer.refCount--;
            if (layer.refCount <= 0) RemoveLayer(layer);
        }

        public void StopAll()
        {
            for (int i = layers.Count - 1; i >= 0; i--) RemoveLayer(layers[i], instant: true);
            epoch = -1;
            lastBar = -1;
            if (ambientSource != null) ambientSource.Stop();
        }

        // ── Update ───────────────────────────────────────────────────────────────

        private void Update()
        {
            if (!IsRunning) return;

            double dsp = AudioSettings.dspTime;
            long absBar = AbsoluteBar(dsp);

            if (absBar > lastBar)
            {
                lastBar = absBar;
                BarStarted?.Invoke(absBar);
            }

            for (int i = 0; i < layers.Count; i++)
            {
                var l = layers[i];

                if (l.pending)
                {
                    if (absBar >= l.joinBar)
                    {
                        l.pending = false;
                        l.loopStartDsp = DspOfBar(l.joinBar);
                        l.nextBeat = 0;
                        l.nextBar = l.joinBar + l.loopBars;
                        Schedule(l.Standby, l.Data.clip, DspOfBar(l.nextBar));
                    }
                    continue;
                }

                if (absBar >= l.nextBar)
                {
                    l.useA = !l.useA;
                    l.loopStartDsp = DspOfBar(l.nextBar);
                    l.nextBeat = 0;
                    l.nextBar += l.loopBars;
                    Schedule(l.Standby, l.Data.clip, DspOfBar(l.nextBar));
                }

                var ts = l.Data.beatTimestamps;
                if (ts == null || ts.Length == 0) continue;

                double window = (dsp - l.loopStartDsp) + lookAheadSeconds;
                while (l.nextBeat < ts.Length && ts[l.nextBeat] <= window)
                {
                    l.onBeat?.Invoke();
                    l.nextBeat++;
                }
            }
        }

        // ── Internals ────────────────────────────────────────────────────────────

        private long NextJoinBar(int[] allowed)
        {
            long absBar = AbsoluteBar(AudioSettings.dspTime);
            bool any = allowed == null || allowed.Length == 0;
            for (long off = 1; off <= masterBars * 2; off++)
            {
                long c = absBar + off;
                if (any || Array.IndexOf(allowed, (int)(c % masterBars)) >= 0) return c;
            }
            return absBar + 1;
        }

        private void RemoveLayer(BeatLayer l, bool instant = false)
        {
            l.removed = true;
            layers.Remove(l);
            if (l.Data != null && byMap.TryGetValue(l.Data, out var cur) && cur == l) byMap.Remove(l.Data);

            if (instant || l.pending || fadeOutSeconds <= 0f)
            {
                DestroySource(l.srcA);
                DestroySource(l.srcB);
                return;
            }
            DestroySource(l.Standby);              // запланированную следующую петлю отменяем
            StartCoroutine(FadeAndDestroy(l.Active));
        }

        private IEnumerator FadeAndDestroy(AudioSource s)
        {
            if (s == null) yield break;
            float start = s.volume, t = 0f;
            while (t < fadeOutSeconds && s != null)
            {
                t += Time.unscaledDeltaTime;
                s.volume = Mathf.Lerp(start, 0f, t / fadeOutSeconds);
                yield return null;
            }
            DestroySource(s);
        }

        private void DestroySource(AudioSource s)
        {
            if (s == null) return;
            s.Stop();
            GameAudio.Unregister(s);
            Destroy(s.gameObject);
        }

        private AudioSource CreateSource(AudioClip clip)
        {
            var go = new GameObject("[BeatLayer]");
            go.transform.SetParent(transform);
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.loop = false; s.playOnAwake = false; s.spatialBlend = 0f;
            s.volume = GameAudio.EffectiveMusic;
            GameAudio.Register(s);
            return s;
        }

        private void Schedule(AudioSource s, AudioClip clip, double dsp)
        {
            s.clip = clip;
            s.PlayScheduled(dsp);
        }

        private void ApplyVolumes()
        {
            float music = GameAudio.EffectiveMusic;
            foreach (var l in layers)
            {
                if (l.srcA != null) l.srcA.volume = music;
                if (l.srcB != null) l.srcB.volume = music;
            }
            if (ambientSource != null) ambientSource.volume = ambientBase * GameAudio.EffectiveAmbient;
        }
    }
}