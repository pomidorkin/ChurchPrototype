using UnityEngine;

namespace HolyTD
{
    public enum TargetingMode { First, Nearest, Strongest, Random }

    /// <summary>
    /// Данные оружия (общие параметры). Как оружие выглядит и что делает при выстреле — на его префабе (наследник Weapon).
    /// </summary>
    [CreateAssetMenu(menuName = "HolyTD/Weapon")]
    public class WeaponData : ScriptableObject
    {
        public string id;
        public string displayName;

        [Tooltip("Префаб оружия: объект с компонентом-наследником Weapon (HitscanWeapon, ProjectileWeapon, AuraWeapon, свой...).")]
        public Weapon prefab;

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

        [Header("Feedback")]
        public AudioClip hitSfx;
    }
}