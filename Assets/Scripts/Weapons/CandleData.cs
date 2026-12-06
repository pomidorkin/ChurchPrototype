using UnityEngine;

namespace HolyTD
{
    /// <summary>Свеча = товар: цена, срок горения и оружие, которое она призывает.</summary>
    [CreateAssetMenu(menuName = "HolyTD/Candle")]
    public class CandleData : ScriptableObject, IVendingItem
    {
        public string id;
        public string displayName;
        [TextArea(2, 5)] public string description;
        public Sprite icon;
        public int cost = 25;
        public float lifetime = 20f;
        public WeaponData weapon;
        [Tooltip("Префаб с компонентами Candle и Weapon.")]
        public Candle prefab;
        [Tooltip("Визуал свечи на барабане вендинг-автомата (только модель, без логики). Можно оставить пустым.")]
        public GameObject vendingPreview;

        public string DisplayName => displayName;
        public string Description => description;
        public GameObject VendingPreview => vendingPreview;
    }
}