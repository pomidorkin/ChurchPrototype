using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>Список живых врагов — оружие ищет цели здесь, без Physics-запросов.</summary>
    public static class EnemyRegistry
    {
        private static readonly List<Enemy> list = new List<Enemy>();
        public static IReadOnlyList<Enemy> All => list;
        public static void Add(Enemy e) => list.Add(e);
        public static void Remove(Enemy e) => list.Remove(e);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => list.Clear();
    }
}
