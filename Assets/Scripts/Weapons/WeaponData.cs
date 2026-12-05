using UnityEngine;

namespace HolyTD
{
    public enum TargetingMode { First, Nearest, Strongest, Random }

    /// <summary>Что делает оружие. Музыкальная часть — beatMap: каждый таймстемп = выстрел.</summary>
    [CreateAssetMenu(menuName = "HolyTD/Weapon")]
    public class WeaponData : ScriptableObject
    {
        public string id;
        public string displayName;

        [Header("Music")]
        [Tooltip("Дорожка + запечённые пики (BeatDetectorWindow). BPM/тональность = как у класса.")]
        public BeatMapData beatMap;

        [Header("Combat")]
        public DamageElement element = DamageElement.Physical;
        public float damage = 10f;
        public float range = 6f;
        public TargetingMode targeting = TargetingMode.First;
        [Min(1)] public int targetsPerShot = 1;
        [Tooltip("Дебафы, накладываемые при попадании (пусто = чистый урон).")]
        public StatusEffectData[] statusEffects;

        [Header("Delivery")]
        [Tooltip("null = мгновенное попадание.")]
        public Projectile projectilePrefab;
        public float projectileSpeed = 14f;

        [Header("Feedback")]
        public AudioClip hitSfx;
    }
}
