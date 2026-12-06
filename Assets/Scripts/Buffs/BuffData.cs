using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Баф (общий для всех классов): куплен один раз, действует до конца забега.
    /// Эффект = модификаторы статов (без кода) + опциональный перк с поведением.
    /// Примеры:
    ///   Урон x1.25      → DamageMult,   PercentAdd, 0.25
    ///   Вода за удар x2 → WaterPerHit,  PercentAdd, 1.0
    /// </summary>
    [CreateAssetMenu(menuName = "HolyTD/Buff")]
    public class BuffData : ScriptableObject, IVendingItem
    {
        public string id;
        public string displayName;
        [TextArea(2, 5)] public string description;
        public Sprite icon;
        public int cost = 100;

        [Header("Effect")]
        public List<StatModifier> modifiers = new List<StatModifier>();
        [Tooltip("Опционально: перк с поведением (наследник PerkData), для эффектов, которые не сводятся к статам.")]
        public PerkData perk;

        [Header("Visuals")]
        [Tooltip("Иконка на алтаре рядом с иконой класса.")]
        public GameObject altarPrefab;
        [Tooltip("Модель на барабане автомата.")]
        public GameObject vendingPreview;

        public string DisplayName => displayName;
        public string Description => description;
        public GameObject VendingPreview => vendingPreview;
    }
}