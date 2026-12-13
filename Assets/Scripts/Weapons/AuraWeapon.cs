using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Импульс на каждый бит по ВСЕМ врагам в радиусе: урон и/или дебафы (замедление, уязвимость, DoT...).
    /// Для чистого дебафа поставь Damage = 0 в WeaponData и добавь Status Effects.
    /// </summary>
    public class AuraWeapon : Weapon
    {
        [SerializeField] private GameObject pulseVfx;
        [SerializeField] private Vector3 pulseVfxOffset = new Vector3(0f, 0.1f, 0f);
        [SerializeField] private float pulseVfxLifetime = 2f;
        [Tooltip("Пульсировать на бит, даже если врагов нет (красиво и под музыку).")]
        [SerializeField] private bool pulseWithoutTargets = true;

        protected override void OnBeat()
        {
            var targets = FindTargets();
            if (targets.Count == 0 && !pulseWithoutTargets) return;

            SetAnimTrigger(fireTrigger);
            Fire(targets);
            NotifyFired(targets);
        }

        protected override void Fire(List<Enemy> targets)
        {
            Vfx.Spawn(pulseVfx, transform.position + pulseVfxOffset, Quaternion.identity, pulseVfxLifetime);
            foreach (var e in targets) ApplyHit(e);
        }
    }
}