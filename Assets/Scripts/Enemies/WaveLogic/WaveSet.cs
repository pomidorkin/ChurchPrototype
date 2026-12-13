using System;
using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Описание всех волн уровня. Состав каждой волны собирается из "бюджета угрозы":
    ///   • у каждого врага в EnemyData есть threat (цена);
    ///   • бюджет волны растёт с её номером;
    ///   • враги тянутся случайно по весам из roster, пока бюджет не кончится, затем список перемешивается.
    /// Поэтому в каждой волне идут слабые и сильные вперемешку, а новые враги подключаются по firstWave.
    /// Конкретные волны (босс, туториал) можно задать вручную в overrides.
    /// Номера волн — с нуля (0 = первая).
    /// </summary>
    [CreateAssetMenu(menuName = "HolyTD/Wave Set")]
    public class WaveSet : ScriptableObject
    {
        [Serializable]
        public class RosterEntry
        {
            public EnemyData enemy;
            [Tooltip("С какой волны (с нуля) этот враг начинает появляться.")]
            [Min(0)] public int firstWave = 0;
            [Tooltip("До какой волны включительно. -1 = всегда.")]
            public int lastWave = -1;
            [Tooltip("Вес при случайном выборе. Слабым — больше, сильным — меньше.")]
            [Min(0f)] public float weight = 1f;
        }

        [Serializable]
        public class Spawn { public EnemyData enemy; [Min(1)] public int count = 1; }

        [Serializable]
        public class WaveOverride
        {
            public int waveIndex;
            public List<Spawn> spawns = new List<Spawn>();
            public bool shuffle = true;
        }

        [Header("Roster")]
        public List<RosterEntry> roster = new List<RosterEntry>();

        [Header("Budget (бюджет угрозы волны)")]
        public float baseBudget = 8f;
        public float budgetPerWave = 5f;
        [Tooltip("Множитель роста за каждую волну (1 = только линейный рост).")]
        [Min(1f)] public float budgetGrowth = 1f;
        public int maxEnemiesPerWave = 60;

        [Header("Новый враг")]
        [Tooltip("В волне, где появляется новый тип, гарантированно будет несколько таких врагов (игрок должен их увидеть).")]
        public bool guaranteeIntro = true;
        [Min(1)] public int introCount = 2;

        [Header("Timing")]
        public float firstSpawnDelay = 2f;
        public float intervalStart = 1.4f;
        public float intervalMinimum = 0.45f;
        public float intervalDropPerWave = 0.08f;
        public float pauseBetweenWaves = 6f;
        [Tooltip("Следующая волна не начнётся, пока на поле остаются враги.")]
        public bool waitForClear = false;

        [Header("Усиление старых врагов (по умолчанию выключено)")]
        [Tooltip("0.1 = +10% здоровья за каждую волну.")]
        public float hpGrowthPerWave = 0f;
        public float speedGrowthPerWave = 0f;
        public float rewardGrowthPerWave = 0f;

        [Header("Ручные волны (необязательно)")]
        public List<WaveOverride> overrides = new List<WaveOverride>();

        [Header("Length")]
        [Tooltip("0 = бесконечно.")]
        public int totalWaves = 0;

        // ── API ───────────────────────────────────────────────────────────────────

        public float Budget(int index) => (baseBudget + budgetPerWave * index) * Mathf.Pow(budgetGrowth, index);

        public float IntervalFor(int index) =>
            Mathf.Max(intervalMinimum, intervalStart - intervalDropPerWave * index);

        public EnemyScale ScaleFor(int index) => new EnemyScale
        {
            hp = 1f + hpGrowthPerWave * index,
            speed = 1f + speedGrowthPerWave * index,
            reward = 1f + rewardGrowthPerWave * index
        };

        /// <summary>Перемешанный список врагов волны.</summary>
        public List<EnemyData> BuildWave(int index)
        {
            var list = new List<EnemyData>();

            var ov = overrides.Find(o => o.waveIndex == index);
            if (ov != null)
            {
                foreach (var s in ov.spawns)
                    if (s.enemy != null) for (int i = 0; i < s.count; i++) list.Add(s.enemy);
                if (ov.shuffle) Shuffle(list);
                return list;
            }

            var pool = new List<RosterEntry>();
            foreach (var r in roster)
                if (r.enemy != null && r.weight > 0f && index >= r.firstWave && (r.lastWave < 0 || index <= r.lastWave))
                    pool.Add(r);
            if (pool.Count == 0) return list;

            float budget = Budget(index);

            if (guaranteeIntro && index > 0)
                foreach (var r in pool)
                    if (r.firstWave == index)
                        for (int i = 0; i < introCount; i++) { list.Add(r.enemy); budget -= Cost(r.enemy); }

            while (list.Count < maxEnemiesPerWave)
            {
                float total = 0f;
                foreach (var r in pool) if (Cost(r.enemy) <= budget) total += r.weight;
                if (total <= 0f) break;

                float roll = UnityEngine.Random.value * total;
                RosterEntry pick = null;
                foreach (var r in pool)
                {
                    if (Cost(r.enemy) > budget) continue;
                    pick = r;
                    roll -= r.weight;
                    if (roll <= 0f) break;
                }
                if (pick == null) break;
                list.Add(pick.enemy);
                budget -= Cost(pick.enemy);
            }

            Shuffle(list);
            return list;
        }

        private static float Cost(EnemyData e) => Mathf.Max(0.1f, e.threat);

        private static void Shuffle<T>(List<T> l)
        {
            for (int i = l.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (l[i], l[j]) = (l[j], l[i]);
            }
        }
    }
}