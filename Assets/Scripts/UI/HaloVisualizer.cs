using System;
using UnityEngine;
using UnityEngine.UI;

namespace HolyTD
{
    /// <summary>
    /// Нимб-аудиовизуализатор: неполное кольцо из полосок вокруг головы на иконе.
    /// Настройки берутся из ClassData.halo.
    ///
    /// Иерархия: Canvas → Icon (Image) → Halo (этот компонент) → Bars (пустой RectTransform, якоря по центру).
    /// Bar Prefab — ПРЕФАБ-АССЕТ с одним Image (pivot 0.5, 0). Он НЕ должен лежать внутри Halo/Bars
    /// и НЕ должен содержать HaloVisualizer.
    /// Превью в редакторе: назначь Preview Class — нимб перерисуется при изменении ClassData.halo.
    /// </summary>
    [ExecuteAlways]
    public class HaloVisualizer : MonoBehaviour
    {
        [SerializeField] private RectTransform barsRoot;
        [SerializeField] private Image barPrefab;
        [SerializeField] private ClassData previewClass;
        [SerializeField, Range(1f, 100f)] private float smoothing = 40f;

        private HaloSettings s;
        private RectTransform[] bars;
        private Image[] images;
        private float[] shown;
        private bool started, rebuilding;

#if UNITY_EDITOR
        public static event Action<ClassData> ClassChangedInEditor;
        public static void NotifyClassChanged(ClassData c) => ClassChangedInEditor?.Invoke(c);

        private bool pending;

        private void QueueEditorRebuild()
        {
            if (Application.isPlaying || pending) return;
            pending = true;
            UnityEditor.EditorApplication.delayCall += () =>
            {
                pending = false;
                if (this == null || Application.isPlaying || previewClass == null) return;
                s = previewClass.halo;
                Rebuild();
            };
        }

        private void OnEditorClassChanged(ClassData c) { if (c == previewClass) QueueEditorRebuild(); }
        private void OnValidate() => QueueEditorRebuild();
#endif

        private void OnEnable()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                ClassChangedInEditor += OnEditorClassChanged;
                QueueEditorRebuild();
                return;
            }
#endif
            if (started) Subscribe();
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            ClassChangedInEditor -= OnEditorClassChanged;
#endif
            if (GameRun.Current != null) GameRun.Current.ClassApplied -= OnClassApplied;
        }

        // Start, а не OnEnable: к этому моменту GameRun.Awake точно отработал
        private void Start()
        {
            if (!Application.isPlaying) return;
            started = true;
            Subscribe();
        }

        private void Subscribe()
        {
            var run = GameRun.Current;
            if (run == null) return;
            run.ClassApplied -= OnClassApplied;
            run.ClassApplied += OnClassApplied;
            if (run.Class != null) Apply(run.Class.halo);
        }

        private void OnClassApplied() => Apply(GameRun.Current.Class.halo);

        public void Apply(HaloSettings settings)
        {
            s = settings;
            Rebuild();
        }

        private bool PrefabIsSafe()
        {
            if (barPrefab == null || barsRoot == null) return false;

            // Защита от рекурсии: клонирование префаба, внутри которого сам HaloVisualizer, плодит клоны бесконечно
            bool bad = barPrefab.GetComponentInChildren<HaloVisualizer>(true) != null
                    || barPrefab.transform.IsChildOf(transform)
                    || transform.IsChildOf(barPrefab.transform);
            if (bad)
                Debug.LogError("[HaloVisualizer] Bar Prefab не должен лежать внутри Halo/Bars, быть иконой или содержать HaloVisualizer. " +
                               "Сделай отдельный префаб-ассет с одним Image.", this);
            return !bad;
        }

        private void Rebuild()
        {
            if (rebuilding || s == null || !PrefabIsSafe()) return;
            rebuilding = true;
            try
            {
                for (int i = barsRoot.childCount - 1; i >= 0; i--)
                {
                    var c = barsRoot.GetChild(i).gameObject;
                    if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
                }

                barsRoot.anchoredPosition = s.centerOffset;
                barsRoot.localRotation = Quaternion.Euler(0f, 0f, s.rotationEuler.z);
                int n = Mathf.Clamp(s.barCount, 1, 128);
                bars = new RectTransform[n];
                images = new Image[n];
                shown = new float[n];

                for (int i = 0; i < n; i++)
                {
                    var img = Instantiate(barPrefab, barsRoot);
                    img.gameObject.SetActive(true);
                    if (!Application.isPlaying) img.gameObject.hideFlags = HideFlags.DontSave;   // превью не попадает в сцену

                    var rt = img.rectTransform;
                    rt.pivot = new Vector2(0.5f, 0f);
                    float t = n == 1 ? 0.5f : (float)i / (n - 1);
                    float angle = s.centerAngle - s.arcDegrees * 0.5f + s.arcDegrees * t;
                    float rad = angle * Mathf.Deg2Rad;
                    rt.anchoredPosition = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * s.radius;
                    rt.localRotation = Quaternion.Euler(0f, 0f, angle - 90f);
                    rt.sizeDelta = new Vector2(s.barWidth, s.minLength);
                    bars[i] = rt;
                    images[i] = img;

                    if (!Application.isPlaying)   // статичное превью: высота зависит от номера полоски
                    {
                        float v = 0.5f + 0.5f * Mathf.Sin(i * 0.45f);
                        rt.sizeDelta = new Vector2(s.barWidth, Mathf.Lerp(s.minLength, s.maxLength, v));
                        img.color = Color.Lerp(s.colorLow, s.colorHigh, v);
                    }
                }
            }
            finally { rebuilding = false; }
        }

        private void Update()
        {
            // В редакторе ничего не анимируем — иначе каждый кадр помечает сцену изменённой
            if (!Application.isPlaying || s == null || bars == null) return;

            var analyzer = AudioSpectrumAnalyzer.Instance;
            if (analyzer == null) return;

            int n = bars.Length;
            float k = 1f - Mathf.Exp(-smoothing * Time.deltaTime);

            for (int i = 0; i < n; i++)
            {
                float pos = n == 1 ? 0f : Mathf.Abs((float)i / (n - 1) * 2f - 1f);
                float u = s.mirror ? pos : (float)i / Mathf.Max(1, n - 1);
                int band = Mathf.Clamp(Mathf.RoundToInt(u * (analyzer.BandCount - 1)), 0, analyzer.BandCount - 1);

                shown[i] = Mathf.Lerp(shown[i], analyzer.Bands[band], k);
                bars[i].sizeDelta = new Vector2(s.barWidth, Mathf.Lerp(s.minLength, s.maxLength, shown[i]));
                images[i].color = Color.Lerp(s.colorLow, s.colorHigh, shown[i]);
            }
        }
    }
}