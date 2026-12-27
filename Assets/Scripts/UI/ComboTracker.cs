using System;
using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>Уровень комбо: с какого числа убийств действует, как подписан, каким цветом и насколько "выпрыгивает".</summary>
    [Serializable]
    public class ComboTier
    {
        public int minCombo = 2;
        [Tooltip("Формат подписи. {0} — число убийств. Например: ЭПИК x{0}")]
        public string format = "КОМБО x{0}";
        [Tooltip("Включи, чтобы этот уровень красил текст цветом ниже. Выключено — цвет остаётся таким, как задан на компоненте Text.")]
        public bool useColor = false;
        public Color color = Color.white;
        [Min(1f)] public float popScale = 1.25f;
        [Tooltip("Звук при переходе на этот уровень (необязательно).")]
        public AudioClip sfx;
    }

    /// <summary>
    /// Логика комбо без визуала. Серия убийств продолжается, пока между убийствами проходит не больше comboWindow секунд.
    /// Число на плашке обновляется ТОЛЬКО на бит Библии (GameRun.BibleHit): если между битами убито трое,
    /// на следующем бите счётчик сразу прыгает на +3.
    /// Визуал подписывается на ComboShown / ComboHidden (см. ComboBanner).
    /// </summary>
    public class ComboTracker : MonoBehaviour
    {
        [Header("Rules")]
        [Tooltip("Максимальная пауза между убийствами, чтобы серия продолжалась, сек.")]
        [SerializeField] private float comboWindow = 0.5f;
        [Tooltip("С какого числа убийств показывать плашку.")]
        [SerializeField] private int minComboToShow = 2;
        [Tooltip("Сколько плашка висит после конца серии, сек.")]
        [SerializeField] private float lingerAfterEnd = 0.8f;

        [Header("Tiers (чем больше комбо, тем 'круче' подпись)")]
        [SerializeField]
        private List<ComboTier> tiers = new List<ComboTier>
        {
            new ComboTier { minCombo = 2,   format = "КОМБО x{0}", popScale = 1.2f  },
            new ComboTier { minCombo = 10,  format = "ОТЛИЧНО x{0}", popScale = 1.3f  },
            new ComboTier { minCombo = 25,  format = "СУПЕР x{0}", popScale = 1.4f  },
            new ComboTier { minCombo = 50,  format = "ЭПИК x{0}", popScale = 1.5f  },
            new ComboTier { minCombo = 100, format = "ЛЕГЕНДА x{0}", popScale = 1.6f  },
        };

        /// <summary>combo, индекс уровня, перешли ли на новый уровень.</summary>
        public event Action<int, int, bool> ComboShown;
        public event Action ComboHidden;
        /// <summary>Серия закончилась (итоговое число убийств в ней).</summary>
        public event Action<int> StreakEnded;

        /// <summary>Текущая живая серия (0 — сейчас серии нет).</summary>
        public int CurrentCombo { get; private set; }
        public int BestComboThisRun { get; private set; }

        private GameRun run;
        private int candidate, candidateStreak, streakId;
        private int displayed, displayedStreak, lastTier = -1;
        private float lastKillTime, streakEndedAt;
        private bool visible, hidePending;

        public ComboTier GetTier(int index) => tiers[Mathf.Clamp(index, 0, tiers.Count - 1)];

        private void Awake()
        {
            if (tiers == null || tiers.Count == 0) tiers = new List<ComboTier> { new ComboTier() };
        }

        private void Start()
        {
            run = GameRun.Current;
            if (run == null) return;
            run.EnemyKilled += OnKilled;
            run.BibleHit += OnBeat;
            run.ClassApplied += ResetState;
        }

        private void OnDestroy()
        {
            if (run == null) return;
            run.EnemyKilled -= OnKilled;
            run.BibleHit -= OnBeat;
            run.ClassApplied -= ResetState;
        }

        private void ResetState()
        {
            CurrentCombo = candidate = displayed = 0;
            BestComboThisRun = 0;
            lastTier = -1;
            hidePending = false;
            if (visible) { visible = false; ComboHidden?.Invoke(); }
        }

        // ── Kills ────────────────────────────────────────────────────────────────

        private void OnKilled(Enemy e)
        {
            float now = Time.time;
            if (CurrentCombo > 0 && now - lastKillTime <= comboWindow) CurrentCombo++;
            else { CurrentCombo = 1; streakId++; }

            lastKillTime = now;
            candidate = CurrentCombo;
            candidateStreak = streakId;
            if (CurrentCombo > BestComboThisRun) BestComboThisRun = CurrentCombo;
        }

        private void Update()
        {
            float now = Time.time;

            // Пауза между убийствами больше окна — серия закончилась
            if (CurrentCombo > 0 && now - lastKillTime > comboWindow)
            {
                int final = CurrentCombo;
                CurrentCombo = 0;
                if (!hidePending) { hidePending = true; streakEndedAt = now; }   // отсчёт от первого конца серии
                StreakEnded?.Invoke(final);
            }

            if (visible && hidePending && CurrentCombo == 0 && now - streakEndedAt >= lingerAfterEnd) Hide();
        }

        // ── Beat ─────────────────────────────────────────────────────────────────

        private void OnBeat()
        {
            if (candidate < minComboToShow) return;
            if (candidate == displayed && candidateStreak == displayedStreak) return;   // ничего нового

            int tier = TierIndexFor(candidate);
            bool tierUp = tier > lastTier;

            displayed = candidate;
            displayedStreak = candidateStreak;
            lastTier = tier;
            visible = true;

            hidePending = CurrentCombo == 0;               // серия уже кончилась — плашка скоро уйдёт
            if (hidePending) streakEndedAt = Time.time;

            var t = GetTier(tier);
            if (tierUp && t.sfx != null && SfxPlayer.Instance != null) SfxPlayer.Instance.Play(t.sfx);
            ComboShown?.Invoke(displayed, tier, tierUp);
        }

        private void Hide()
        {
            visible = false;
            hidePending = false;
            displayed = 0;
            lastTier = -1;
            candidate = CurrentCombo;                      // не показывать старое число заново
            candidateStreak = streakId;
            ComboHidden?.Invoke();
        }

        private int TierIndexFor(int combo)
        {
            int best = 0, bestMin = int.MinValue;
            for (int i = 0; i < tiers.Count; i++)
                if (tiers[i].minCombo <= combo && tiers[i].minCombo >= bestMin) { best = i; bestMin = tiers[i].minCombo; }
            return best;
        }
    }
}