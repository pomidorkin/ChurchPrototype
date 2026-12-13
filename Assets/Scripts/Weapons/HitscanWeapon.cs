using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>Мгновенное попадание по ближайшим Data.targetsPerShot целям. Опционально — эффект на цели.</summary>
    public class HitscanWeapon : Weapon
    {
        [SerializeField] private GameObject hitVfx;
        [SerializeField] private Vector3 hitVfxOffset = new Vector3(0f, 1f, 0f);
        [SerializeField] private float hitVfxLifetime = 2f;

        protected override void Fire(List<Enemy> targets)
        {
            int n = Mathf.Min(Data.targetsPerShot, targets.Count);
            for (int i = 0; i < n; i++)
            {
                var e = targets[i];
                Vfx.Spawn(hitVfx, e.transform.position + hitVfxOffset, Quaternion.identity, hitVfxLifetime);
                ApplyHit(e);
            }
        }
    }
}