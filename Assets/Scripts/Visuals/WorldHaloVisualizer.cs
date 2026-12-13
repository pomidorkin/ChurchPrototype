using System;
using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Нимб-аудиовизуализатор в мировых координатах (на GameObject, не на Canvas):
    /// неполное кольцо из 3D-полосок в плоскости локальных X/Y этого объекта.
    /// Настройки берутся из ClassData.halo (те же, что у UI-версии), единицы пересчитываются через unitsPerPixel.
    ///
    /// Иерархия:  Рамка → Halo (этот компонент, масштаб 1,1,1, +Z смотрит на зрителя) → Bars (пустой объект)
    /// Bar Prefab — префаб-ассет с одним мешем единичного размера (Cube) и материалом Unlit/Emissive.
    /// Он НЕ должен лежать внутри Halo/Bars и НЕ должен содержать WorldHaloVisualizer.
    /// </summary>
    [ExecuteAlways]
    public class WorldHaloVisualizer : MonoBehaviour
    {
        [SerializeField] private Transform barsRoot;
        [SerializeField] private GameObject barPrefab;
        [SerializeField] private ClassData previewClass;

        [Header("World scale")]
        [Tooltip("Сколько мировых единиц в одном 'пикселе' настроек ClassData.halo. Подбери под размер рамки.")]
        [SerializeField] private float unitsPerPixel = 0.005f;
        [Tooltip("Смещение нимба вперёд (локальная +Z), чтобы он не сливался с картинкой. Если нимб уходит внутрь — поставь отрицательное.")]
        [SerializeField] private float forwardOffset = 0.02f;
        [SerializeField] private float barDepth = 0.02f;
        [SerializeField, Range(1f, 100f)] private float smoothing = 40f;

        private HaloSettings s;
        private Transform[] bars;
        private Renderer[] renderers;
        private float[] angles;
        private float[] shown;
        private MaterialPropertyBlock mpb;
        private bool started, rebuilding;

#if UNITY_EDITOR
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
                HaloVisualizer.ClassChangedInEditor += OnEditorClassChanged;   // шлёт ClassData.OnValidate
                QueueEditorRebuild();
                return;
            }
#endif
            if (started) Subscribe();
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            HaloVisualizer.ClassChangedInEditor -= OnEditorClassChanged;
#endif
            if (GameRun.Current != null) GameRun.Current.ClassApplied -= OnClassApplied;
        }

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

        private bool IsSetupSafe()
        {
            if (barPrefab == null || barsRoot == null) return false;

            bool bad = barsRoot == transform                                   // Rebuild очищает детей barsRoot
                    || barPrefab.GetComponentInChildren<WorldHaloVisualizer>(true) != null
                    || barPrefab.transform.IsChildOf(transform)
                    || transform.IsChildOf(barPrefab.transform);
            if (bad)
                Debug.LogError("[WorldHaloVisualizer] Bars Root должен быть отдельным пустым дочерним объектом, а Bar Prefab — " +
                               "префабом-ассетом вне Halo, без WorldHaloVisualizer внутри.", this);
            return !bad;
        }

        private void Rebuild()
        {
            if (rebuilding || s == null || !IsSetupSafe()) return;
            rebuilding = true;
            try
            {
                for (int i = barsRoot.childCount - 1; i >= 0; i--)
                {
                    var c = barsRoot.GetChild(i).gameObject;
                    if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
                }

                barsRoot.localPosition = new Vector3(s.centerOffset.x * unitsPerPixel, s.centerOffset.y * unitsPerPixel, forwardOffset);
                barsRoot.localRotation = Quaternion.Euler(s.rotationEuler);

                int n = Mathf.Clamp(s.barCount, 1, 128);
                bars = new Transform[n];
                renderers = new Renderer[n];
                angles = new float[n];
                shown = new float[n];
                if (mpb == null) mpb = new MaterialPropertyBlock();

                for (int i = 0; i < n; i++)
                {
                    var go = Instantiate(barPrefab, barsRoot);
                    go.SetActive(true);
                    if (!Application.isPlaying)
                        go.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;   // превью не попадает в сцену

                    float t = n == 1 ? 0.5f : (float)i / (n - 1);
                    angles[i] = s.centerAngle - s.arcDegrees * 0.5f + s.arcDegrees * t;
                    bars[i] = go.transform;
                    renderers[i] = go.GetComponentInChildren<Renderer>();

                    float v = Application.isPlaying ? 0f : 0.5f + 0.5f * Mathf.Sin(i * 0.45f);   // статичное превью в редакторе
                    shown[i] = v;
                    ApplyBar(i, v);
                }
            }
            finally { rebuilding = false; }
        }

        private void ApplyBar(int i, float v)
        {
            float length = Mathf.Lerp(s.minLength, s.maxLength, v) * unitsPerPixel;
            float width = s.barWidth * unitsPerPixel;
            float rad = angles[i] * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f);

            // Центр полоски лежит дальше от центра нимба на половину её длины: растёт наружу от окружности
            var tr = bars[i];
            tr.localPosition = dir * (s.radius * unitsPerPixel + length * 0.5f);
            tr.localRotation = Quaternion.Euler(0f, 0f, angles[i] - 90f);
            tr.localScale = new Vector3(width, length, barDepth);

            if (renderers[i] != null)
            {
                Color col = Color.Lerp(s.colorLow, s.colorHigh, v);
                mpb.SetColor("_BaseColor", col);   // URP
                mpb.SetColor("_Color", col);       // Built-in
                renderers[i].SetPropertyBlock(mpb);
            }
        }

        private void Update()
        {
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
                ApplyBar(i, shown[i]);
            }
        }
    }
}