#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Standalone beat detection window.
    /// Open via: Window → Audio → Beat Detector
    ///
    /// WORKFLOW
    /// ────────
    /// 1. Drag an AudioClip into the "Audio Clip" slot.
    /// 2. Drag a BeatMapData asset into the "Target BeatMapData" slot.
    /// 3. Tweak Sensitivity and Min Interval, then click "Analyse".
    /// 4. Review the waveform: cyan bars = detected beats.
    /// 5. Click on the waveform to ADD a beat manually.
    /// 6. Right-click a beat bar to REMOVE it.
    /// 7. Click "Save to BeatMapData" to write timestamps.
    /// </summary>
    public class BeatDetectorWindow : EditorWindow
    {
        // ── Layout constants ──────────────────────────────────────────────────
        private const float TOOLBAR_HEIGHT    = 22f;
        private const float PANEL_WIDTH       = 280f;
        private const float WAVEFORM_HEIGHT   = 160f;
        private const float ENERGY_HEIGHT     = 80f;
        private const float BEAT_MARKER_WIDTH = 2f;
        private const float SCROLLBAR_HEIGHT  = 16f;
        private const float MIN_ZOOM          = 1f;
        private const float MAX_ZOOM          = 64f;

        // ── State ─────────────────────────────────────────────────────────────
        private AudioClip   clip;
        private BeatMapData target;

        // Analysis parameters
        private float sensitivity    = 1.4f;   // energy / average threshold multiplier
        private float minIntervalSec = 0.1f;   // minimum seconds between two beats
        private int   windowSizeMsec = 50;      // RMS window in milliseconds
        private bool  lowPassOnly    = true;    // analyse only low-frequency band (bass/kick)
        private int   lowPassBand    = 512;     // number of low-freq samples to keep per window

        // Waveform data (computed once per clip)
        private float[] waveformPeaks;          // per-pixel peak for drawing
        private float[] rmsFrames;              // RMS energy per analysis frame
        private float   rmsAverage;
        private int     waveformPixelWidth;     // total scrollable width in pixels

        // Detected beats
        private List<float> beatTimestamps = new List<float>(); // seconds

        // View
        private float scrollX      = 0f;
        private float zoom         = 4f;        // pixels per second
        private bool  isDirty      = false;
        private bool  analyseDone  = false;

        // Playback cursor
        private double playStartDsp;
        private float  playStartSec;
        private bool   isPlaying;
        private AudioSource previewSource;

        // Colours
        private static readonly Color COL_BG          = new Color(0.13f, 0.13f, 0.13f);
        private static readonly Color COL_WAVE        = new Color(0.25f, 0.55f, 0.95f);
        private static readonly Color COL_RMS         = new Color(0.35f, 0.75f, 0.35f);
        private static readonly Color COL_BEAT        = new Color(0.0f,  0.95f, 0.9f, 0.85f);
        private static readonly Color COL_BEAT_HOT    = new Color(1.0f,  0.5f,  0.0f);
        private static readonly Color COL_THRESHOLD   = new Color(1.0f,  0.8f,  0.0f, 0.6f);
        private static readonly Color COL_CURSOR      = new Color(1.0f,  1.0f,  0.0f, 0.9f);
        private static readonly Color COL_GRID        = new Color(0.25f, 0.25f, 0.25f);

        // ── Menu item ─────────────────────────────────────────────────────────
        [MenuItem("Window/Audio/Beat Detector")]
        public static void Open()
        {
            var w = GetWindow<BeatDetectorWindow>("Beat Detector");
            w.minSize = new Vector2(700, 520);
        }

        // ── Unity Editor callbacks ────────────────────────────────────────────
        private void OnEnable()
        {
            EditorApplication.update += OnEditorUpdate;
        }

        private void OnDisable()
        {
            EditorApplication.update -= OnEditorUpdate;
            StopPreview();
        }

        private void OnEditorUpdate()
        {
            if (isPlaying)
                Repaint();
        }

        // ═════════════════════════════════════════════════════════════════════
        //  MAIN GUI
        // ═════════════════════════════════════════════════════════════════════
        private void OnGUI()
        {
            DrawToolbar();

            EditorGUILayout.BeginHorizontal();
            {
                DrawSidePanel();
                DrawMainView();
            }
            EditorGUILayout.EndHorizontal();

            // Keyboard shortcuts
            HandleKeyboard();
        }

        // ── Toolbar ───────────────────────────────────────────────────────────
        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            GUILayout.Label("Beat Detector", EditorStyles.boldLabel, GUILayout.Width(110));
            GUILayout.FlexibleSpace();

            // Zoom
            GUILayout.Label("Zoom:", GUILayout.Width(40));
            float newZoom = GUILayout.HorizontalSlider(zoom, MIN_ZOOM, MAX_ZOOM, GUILayout.Width(100));
            if (!Mathf.Approximately(newZoom, zoom))
            {
                zoom = newZoom;
                RebuildWaveformPeaks();
                Repaint();
            }
            GUILayout.Label($"{zoom:F0}×", GUILayout.Width(30));

            GUILayout.Space(10);

            // Playback
            string playLabel = isPlaying ? "■ Stop" : "▶ Preview";
            if (GUILayout.Button(playLabel, EditorStyles.toolbarButton, GUILayout.Width(80)))
                TogglePreview();

            GUILayout.Space(6);

            // Save
            GUI.enabled = target != null && beatTimestamps.Count > 0;
            if (GUILayout.Button("💾 Save to BeatMapData", EditorStyles.toolbarButton, GUILayout.Width(160)))
                SaveToTarget();
            GUI.enabled = true;

            EditorGUILayout.EndHorizontal();
        }

        // ── Side panel ────────────────────────────────────────────────────────
        private void DrawSidePanel()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(PANEL_WIDTH));
            EditorGUILayout.Space(6);

            GUILayout.Label("Input", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            var newClip = (AudioClip)EditorGUILayout.ObjectField("Audio Clip", clip, typeof(AudioClip), false);
            if (EditorGUI.EndChangeCheck() && newClip != clip)
            {
                clip = newClip;
                ResetAnalysis();
            }

            target = (BeatMapData)EditorGUILayout.ObjectField("Target BeatMapData", target, typeof(BeatMapData), false);

            EditorGUILayout.Space(10);
            GUILayout.Label("Analysis Settings", EditorStyles.boldLabel);

            sensitivity    = EditorGUILayout.Slider("Sensitivity", sensitivity, 0.1f, 4.0f);
            minIntervalSec = EditorGUILayout.Slider("Min Interval (s)", minIntervalSec, 0.05f, 1.0f);
            windowSizeMsec = EditorGUILayout.IntSlider("RMS Window (ms)", windowSizeMsec, 10, 200);
            lowPassOnly    = EditorGUILayout.Toggle("Bass / Kick Only", lowPassOnly);

            if (lowPassOnly)
                lowPassBand = EditorGUILayout.IntSlider("Low-Pass Band", lowPassBand, 64, 4096);

            EditorGUILayout.Space(8);

            GUI.enabled = clip != null;
            if (GUILayout.Button("▶  Analyse", GUILayout.Height(32)))
                RunAnalysis();
            GUI.enabled = true;

            // Stats
            if (analyseDone)
            {
                EditorGUILayout.Space(8);
                GUILayout.Label("Results", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Clip length", $"{clip.length:F3} s");
                EditorGUILayout.LabelField("Sample rate", $"{clip.frequency} Hz");
                EditorGUILayout.LabelField("Channels", $"{clip.channels}");
                EditorGUILayout.LabelField("Beats found", $"{beatTimestamps.Count}");

                if (beatTimestamps.Count > 1)
                {
                    float avgInterval = clip.length / beatTimestamps.Count;
                    float estBpm      = 60f / avgInterval;
                    EditorGUILayout.LabelField("Est. BPM", $"~{estBpm:F1}");
                }

                EditorGUILayout.Space(6);
                GUILayout.Label("Manual Edit", EditorStyles.boldLabel);
                GUILayout.Label("Left-click  = add beat", EditorStyles.miniLabel);
                GUILayout.Label("Right-click = remove nearest", EditorStyles.miniLabel);

                EditorGUILayout.Space(6);
                if (GUILayout.Button("Clear All Beats"))
                {
                    beatTimestamps.Clear();
                    isDirty = true;
                    Repaint();
                }
            }

            // Dirty indicator
            if (isDirty)
            {
                EditorGUILayout.Space(4);
                EditorGUILayout.HelpBox("Unsaved changes.", MessageType.Warning);
            }

            GUILayout.FlexibleSpace();
            EditorGUILayout.EndVertical();
        }

        // ── Main waveform view ────────────────────────────────────────────────
        private void DrawMainView()
        {
            Rect viewRect = EditorGUILayout.BeginVertical();

            if (clip == null || waveformPeaks == null)
            {
                GUILayout.FlexibleSpace();
                GUILayout.Label("Load an AudioClip and press Analyse.", EditorStyles.centeredGreyMiniLabel);
                GUILayout.FlexibleSpace();
                EditorGUILayout.EndVertical();
                return;
            }

            float availW = position.width - PANEL_WIDTH - 8f;
            float availH = position.height - TOOLBAR_HEIGHT - SCROLLBAR_HEIGHT - 8f;

            // ── Waveform rect ────────────────────────────────────────────────
            Rect waveRect = new Rect(0, 0, availW, WAVEFORM_HEIGHT);
            // ── Energy rect ──────────────────────────────────────────────────
            Rect energyRect = new Rect(0, WAVEFORM_HEIGHT + 4, availW, ENERGY_HEIGHT);
            // ── Scrollable content ───────────────────────────────────────────
            float contentW = waveformPixelWidth;

            // Draw backgrounds
            EditorGUI.DrawRect(new Rect(viewRect.x, viewRect.y, availW, WAVEFORM_HEIGHT), COL_BG);
            EditorGUI.DrawRect(new Rect(viewRect.x, viewRect.y + WAVEFORM_HEIGHT + 4, availW, ENERGY_HEIGHT), COL_BG);

            // Scrollbar
            float scrollAreaY = viewRect.y + WAVEFORM_HEIGHT + ENERGY_HEIGHT + 8f;
            float newScrollX = GUI.HorizontalScrollbar(
                new Rect(viewRect.x, scrollAreaY, availW, SCROLLBAR_HEIGHT),
                scrollX, availW, 0, Mathf.Max(contentW, availW));
            if (!Mathf.Approximately(newScrollX, scrollX))
            {
                scrollX = newScrollX;
                Repaint();
            }

            // Clip view to available area
            GUI.BeginClip(new Rect(viewRect.x, viewRect.y, availW, WAVEFORM_HEIGHT + ENERGY_HEIGHT + 4));

            float offsetX = -scrollX;

            // ── Time grid ────────────────────────────────────────────────────
            DrawTimeGrid(offsetX, availW, WAVEFORM_HEIGHT + ENERGY_HEIGHT + 4);

            // ── Waveform peaks ────────────────────────────────────────────────
            DrawWaveform(offsetX, WAVEFORM_HEIGHT);

            // ── RMS energy ────────────────────────────────────────────────────
            DrawEnergy(offsetX, WAVEFORM_HEIGHT + 4, ENERGY_HEIGHT);

            // ── Beat markers ─────────────────────────────────────────────────
            DrawBeatMarkers(offsetX, WAVEFORM_HEIGHT + ENERGY_HEIGHT + 4);

            // ── Playback cursor ───────────────────────────────────────────────
            if (isPlaying)
                DrawCursor(offsetX, WAVEFORM_HEIGHT + ENERGY_HEIGHT + 4);

            GUI.EndClip();

            // ── Mouse interaction (waveform + energy area) ────────────────────
            HandleWaveformMouse(
                new Rect(viewRect.x, viewRect.y, availW, WAVEFORM_HEIGHT + ENERGY_HEIGHT + 4),
                availW);

            EditorGUILayout.EndVertical();
        }

        // ── Drawing helpers ───────────────────────────────────────────────────

        private void DrawTimeGrid(float offsetX, float availW, float height)
        {
            if (clip == null) return;

            float pixelsPerSec = zoom * 100f;
            float step = PickGridStep(pixelsPerSec);

            for (float t = 0; t <= clip.length; t += step)
            {
                float x = offsetX + t * pixelsPerSec;
                if (x < 0 || x > availW) continue;

                EditorGUI.DrawRect(new Rect(x, 0, 1, height), COL_GRID);

                // Label
                string label = t < 60 ? $"{t:F1}s" : $"{Mathf.FloorToInt(t/60)}:{(t%60):F0}";
                GUI.Label(new Rect(x + 2, 2, 50, 14), label,
                    new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = COL_GRID * 1.6f } });
            }
        }

        private float PickGridStep(float pixelsPerSec)
        {
            float[] steps = { 0.1f, 0.25f, 0.5f, 1f, 2f, 5f, 10f, 30f, 60f };
            foreach (float s in steps)
                if (s * pixelsPerSec > 40f) return s;
            return 60f;
        }

        private void DrawWaveform(float offsetX, float height)
        {
            if (waveformPeaks == null) return;

            float midY   = height * 0.5f;
            float scaleY = height * 0.47f;

            for (int x = 0; x < waveformPeaks.Length; x++)
            {
                float px = offsetX + x;
                if (px < 0 || px >= position.width) continue;

                float h = waveformPeaks[x] * scaleY;
                EditorGUI.DrawRect(new Rect(px, midY - h, 1, h * 2f + 1), COL_WAVE);
            }
        }

        private void DrawEnergy(float offsetX, float startY, float height)
        {
            if (rmsFrames == null) return;

            float pixelsPerSec  = zoom * 100f;
            float secPerFrame   = windowSizeMsec / 1000f;
            float threshold     = rmsAverage * sensitivity;
            float maxRms        = 0;
            foreach (float v in rmsFrames) if (v > maxRms) maxRms = v;
            if (maxRms <= 0) return;

            // Threshold line
            float thresholdY = startY + height - (threshold / maxRms) * height;
            EditorGUI.DrawRect(new Rect(0, thresholdY, 9999, 1), COL_THRESHOLD);
            GUI.Label(new Rect(4, thresholdY - 13, 70, 14), "threshold",
                new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = COL_THRESHOLD } });

            // Bars
            for (int i = 0; i < rmsFrames.Length; i++)
            {
                float t  = i * secPerFrame;
                float px = offsetX + t * pixelsPerSec;
                float pw = secPerFrame * pixelsPerSec;

                if (px + pw < 0 || px > position.width) continue;

                float normH = rmsFrames[i] / maxRms;
                float barH  = normH * height;

                Color c = rmsFrames[i] >= threshold ? COL_RMS : COL_RMS * 0.45f;
                EditorGUI.DrawRect(new Rect(px, startY + height - barH, Mathf.Max(pw - 1f, 1f), barH), c);
            }
        }

        private void DrawBeatMarkers(float offsetX, float height)
        {
            float pixelsPerSec = zoom * 100f;

            for (int i = 0; i < beatTimestamps.Count; i++)
            {
                float x = offsetX + beatTimestamps[i] * pixelsPerSec;
                if (x < 0 || x > position.width) continue;

                EditorGUI.DrawRect(new Rect(x - BEAT_MARKER_WIDTH * 0.5f, 0,
                    BEAT_MARKER_WIDTH, height), COL_BEAT);

                // Index label
                GUI.Label(new Rect(x + 2, 4, 30, 14), i.ToString(),
                    new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = COL_BEAT } });
            }
        }

        private void DrawCursor(float offsetX, float height)
        {
            double elapsed  = AudioSettings.dspTime - playStartDsp;
            float cursorSec = playStartSec + (float)elapsed;

            if (cursorSec > clip.length)
            {
                isPlaying = false;
                return;
            }

            float x = offsetX + cursorSec * (zoom * 100f);
            if (x >= 0 && x <= position.width)
                EditorGUI.DrawRect(new Rect(x - 1, 0, 2, height), COL_CURSOR);
        }

        // ── Mouse interaction ─────────────────────────────────────────────────
        private void HandleWaveformMouse(Rect area, float availW)
        {
            Event e = Event.current;
            if (!area.Contains(e.mousePosition)) return;

            float localX       = e.mousePosition.x - area.x + scrollX;
            float pixelsPerSec = zoom * 100f;
            float clickTimeSec = localX / pixelsPerSec;
            clickTimeSec = Mathf.Clamp(clickTimeSec, 0f, clip != null ? clip.length : 0f);

            if (e.type == EventType.MouseDown)
            {
                if (e.button == 0) // Add beat
                {
                    beatTimestamps.Add(clickTimeSec);
                    beatTimestamps.Sort();
                    isDirty = true;
                    e.Use();
                    Repaint();
                }
                else if (e.button == 1) // Remove nearest
                {
                    RemoveNearestBeat(clickTimeSec);
                    e.Use();
                    Repaint();
                }
            }

            // Show time tooltip
            if (e.type == EventType.MouseMove || e.type == EventType.MouseDrag)
            {
                Repaint();
            }
        }

        private void RemoveNearestBeat(float timeSec)
        {
            if (beatTimestamps.Count == 0) return;

            int   nearest = 0;
            float minDist = float.MaxValue;
            float pixelsPerSec = zoom * 100f;

            for (int i = 0; i < beatTimestamps.Count; i++)
            {
                float dist = Mathf.Abs(beatTimestamps[i] - timeSec) * pixelsPerSec;
                if (dist < minDist)
                {
                    minDist = dist;
                    nearest = i;
                }
            }

            if (minDist < 12f) // pixels tolerance
            {
                beatTimestamps.RemoveAt(nearest);
                isDirty = true;
            }
        }

        private void HandleKeyboard()
        {
            Event e = Event.current;
            if (e.type != EventType.KeyDown) return;

            if (e.keyCode == KeyCode.Space)
            {
                TogglePreview();
                e.Use();
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        //  ANALYSIS
        // ═════════════════════════════════════════════════════════════════════
        private void RunAnalysis()
        {
            if (clip == null) return;

            // ── 1. Read all samples ────────────────────────────────────────────
            int   totalSamples = clip.samples * clip.channels;
            float[] allSamples = new float[totalSamples];
            clip.GetData(allSamples, 0);

            // Collapse to mono
            int monoCount = clip.samples;
            float[] mono  = new float[monoCount];
            int ch = clip.channels;

            for (int i = 0; i < monoCount; i++)
            {
                float sum = 0;
                for (int c = 0; c < ch; c++)
                    sum += allSamples[i * ch + c];
                mono[i] = sum / ch;
            }

            // ── 2. Optional low-pass (keep only first N samples per window) ───
            // We approximate this by only using the first `lowPassBand` samples
            // of each analysis window — equivalent to ignoring high frequencies
            // (no FFT needed, works well for kick/bass detection).

            // ── 3. RMS energy per frame ────────────────────────────────────────
            int samplesPerFrame = Mathf.RoundToInt(clip.frequency * windowSizeMsec / 1000f);
            samplesPerFrame = Mathf.Max(samplesPerFrame, 1);

            int frameCount = monoCount / samplesPerFrame;
            rmsFrames = new float[frameCount];

            double totalEnergy = 0;

            for (int f = 0; f < frameCount; f++)
            {
                int start = f * samplesPerFrame;
                int end   = Mathf.Min(start + samplesPerFrame, monoCount);

                int limit = lowPassOnly
                    ? Mathf.Min(start + lowPassBand, end)
                    : end;

                double sum = 0;
                for (int s = start; s < limit; s++)
                    sum += mono[s] * mono[s];

                rmsFrames[f] = Mathf.Sqrt((float)(sum / (limit - start)));
                totalEnergy += rmsFrames[f];
            }

            rmsAverage = (float)(totalEnergy / frameCount);

            // ── 4. Peak picking ───────────────────────────────────────────────
            beatTimestamps.Clear();
            float threshold     = rmsAverage * sensitivity;
            float secPerFrame   = windowSizeMsec / 1000f;
            float lastBeatTime  = -minIntervalSec;

            for (int f = 1; f < frameCount - 1; f++)
            {
                float t = f * secPerFrame;

                // Local maximum above threshold
                bool isLocalMax = rmsFrames[f] > rmsFrames[f - 1] &&
                                  rmsFrames[f] > rmsFrames[f + 1];

                if (isLocalMax && rmsFrames[f] >= threshold && (t - lastBeatTime) >= minIntervalSec)
                {
                    beatTimestamps.Add(t);
                    lastBeatTime = t;
                }
            }

            // ── 5. Build waveform peak data for display ────────────────────────
            RebuildWaveformPeaks();

            analyseDone = true;
            isDirty     = false;
            scrollX     = 0;

            Debug.Log($"[BeatDetector] Analysis complete. " +
                      $"Found {beatTimestamps.Count} beats in '{clip.name}' ({clip.length:F2}s).");

            Repaint();
        }

        private void RebuildWaveformPeaks()
        {
            if (clip == null) return;

            float pixelsPerSec  = zoom * 100f;
            waveformPixelWidth  = Mathf.CeilToInt(clip.length * pixelsPerSec);
            waveformPeaks       = new float[waveformPixelWidth];

            int   totalSamples  = clip.samples * clip.channels;
            float[] allSamples  = new float[totalSamples];
            clip.GetData(allSamples, 0);

            int ch = clip.channels;
            float samplesPerPixel = clip.samples / (float)waveformPixelWidth;

            for (int px = 0; px < waveformPixelWidth; px++)
            {
                int start = Mathf.FloorToInt(px * samplesPerPixel);
                int end   = Mathf.FloorToInt((px + 1) * samplesPerPixel);
                end = Mathf.Min(end, clip.samples);

                float peak = 0;
                for (int s = start; s < end; s++)
                {
                    for (int c = 0; c < ch; c++)
                    {
                        float v = Mathf.Abs(allSamples[s * ch + c]);
                        if (v > peak) peak = v;
                    }
                }
                waveformPeaks[px] = peak;
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        //  PLAYBACK PREVIEW
        // ═════════════════════════════════════════════════════════════════════
        private void TogglePreview()
        {
            if (isPlaying)
            {
                StopPreview();
                return;
            }

            if (clip == null) return;

            // Create temporary hidden AudioSource
            var go = EditorUtility.CreateGameObjectWithHideFlags(
                "[BeatDetector Preview]",
                HideFlags.HideAndDontSave,
                typeof(AudioSource));

            previewSource       = go.GetComponent<AudioSource>();
            previewSource.clip  = clip;
            previewSource.loop  = false;
            previewSource.Play();

            playStartDsp = AudioSettings.dspTime;
            playStartSec = 0f;
            isPlaying    = true;
        }

        private void StopPreview()
        {
            isPlaying = false;

            if (previewSource != null)
            {
                previewSource.Stop();
                DestroyImmediate(previewSource.gameObject);
                previewSource = null;
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        //  SAVE
        // ═════════════════════════════════════════════════════════════════════
        private void SaveToTarget()
        {
            if (target == null || beatTimestamps.Count == 0) return;

            Undo.RecordObject(target, "Save Beat Timestamps");

            target.beatTimestamps = beatTimestamps.ToArray();

            if (clip != null)
            {
                target.clip = clip;
            }

            EditorUtility.SetDirty(target);
            AssetDatabase.SaveAssets();

            isDirty = false;

            Debug.Log($"[BeatDetector] Saved {beatTimestamps.Count} timestamps to '{target.name}'.");
        }

        // ═════════════════════════════════════════════════════════════════════
        //  RESET
        // ═════════════════════════════════════════════════════════════════════
        private void ResetAnalysis()
        {
            waveformPeaks = null;
            rmsFrames     = null;
            beatTimestamps.Clear();
            analyseDone   = false;
            isDirty       = false;
            scrollX       = 0;
            StopPreview();
            Repaint();
        }
    }
}
#endif