using System;
using System.Collections.Generic;

namespace HolyTD
{
    /// <summary>
    /// Все числа, которые могут менять перки/апгрейды. Новый параметр = новая строка в enum.
    /// </summary>
    public enum StatType
    {
        WaterPerHit,          // сколько воды за удар Библии
        CandleLifetimeMult,   // множитель времени жизни свечи
        CandleCostMult,       // множитель стоимости свечей
        DamageMult,           // множитель урона всего оружия
        WaterFromKillsMult,   // множитель награды за убийства
        TowerMaxHp,
        CoinsFromKillsMult,   // множитель монет за убийства
    }

    public enum ModifierOp
    {
        Add,          // +value
        PercentAdd    // +value*100%  (0.25 = +25%); все проценты суммируются
    }

    [Serializable]
    public struct StatModifier
    {
        public StatType stat;
        public ModifierOp op;
        public float value;
    }

    [Serializable]
    public struct BaseStat
    {
        public StatType stat;
        public float value;
    }

    /// <summary>
    /// Итог = (base + sum(Add)) * (1 + sum(PercentAdd)).
    /// Модификаторы хранятся вместе с источником (перк/апгрейд), поэтому их можно снять.
    /// </summary>
    public class StatSheet
    {
        private readonly Dictionary<StatType, float> baseValues = new Dictionary<StatType, float>();
        private readonly List<(object source, StatModifier mod)> mods = new List<(object, StatModifier)>();

        public event Action Changed;

        public static float DefaultFor(StatType s)
        {
            switch (s)
            {
                case StatType.WaterPerHit: return 1f;
                case StatType.CandleLifetimeMult: return 1f;
                case StatType.CandleCostMult: return 1f;
                case StatType.DamageMult: return 1f;
                case StatType.WaterFromKillsMult: return 1f;
                case StatType.TowerMaxHp: return 100f;
                case StatType.CoinsFromKillsMult: return 1f;
                default: return 0f;
            }
        }

        public void SetBase(StatType s, float v) { baseValues[s] = v; Changed?.Invoke(); }

        public float Get(StatType s)
        {
            float b = baseValues.TryGetValue(s, out float v) ? v : DefaultFor(s);
            float add = 0f, pct = 0f;
            for (int i = 0; i < mods.Count; i++)
            {
                var m = mods[i].mod;
                if (m.stat != s) continue;
                if (m.op == ModifierOp.Add) add += m.value; else pct += m.value;
            }
            return (b + add) * (1f + pct);
        }

        public int GetInt(StatType s) => UnityEngine.Mathf.RoundToInt(Get(s));

        public void AddModifiers(object source, IEnumerable<StatModifier> list)
        {
            if (list == null) return;
            foreach (var m in list) mods.Add((source, m));
            Changed?.Invoke();
        }

        public void RemoveModifiers(object source)
        {
            mods.RemoveAll(x => ReferenceEquals(x.source, source));
            Changed?.Invoke();
        }
    }
}