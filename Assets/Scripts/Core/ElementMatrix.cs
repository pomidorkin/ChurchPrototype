using System;
using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Таблица множителей урона: (стихия оружия) x (тип врага).
    /// Всё, чего нет в таблице = 1.0. Создать: Create → HolyTD → Element Matrix
    /// </summary>
    [CreateAssetMenu(menuName = "HolyTD/Element Matrix")]
    public class ElementMatrix : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public DamageElement damage;
            public EnemyKind enemy;
            public float multiplier;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>
        {
            new Entry { damage = DamageElement.HolyWater, enemy = EnemyKind.Burning, multiplier = 2f   },
            new Entry { damage = DamageElement.HolyFire,  enemy = EnemyKind.Atheist, multiplier = 2f   },
            new Entry { damage = DamageElement.HolyFire,  enemy = EnemyKind.Burning, multiplier = 0.5f },
        };

        private Dictionary<(DamageElement, EnemyKind), float> cache;

        public float Get(DamageElement damage, EnemyKind enemy)
        {
            if (cache == null)
            {
                cache = new Dictionary<(DamageElement, EnemyKind), float>();
                foreach (var e in entries) cache[(e.damage, e.enemy)] = e.multiplier;
            }
            return cache.TryGetValue((damage, enemy), out float m) ? m : 1f;
        }

        private void OnValidate() => cache = null;
    }
}
