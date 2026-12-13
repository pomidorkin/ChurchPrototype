using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Выпускает снаряды в цели. Подходит и для гуманоида-лучника: назначь Animator (триггер Shoot),
    /// включи Face Targets и подбери Release Delay под кадр, на котором стрела отпускается.
    /// </summary>
    public class ProjectileWeapon : Weapon
    {
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private float projectileSpeed = 14f;
        [Tooltip("Задержка между запуском анимации и вылетом снаряда (момент отпускания тетивы), сек.")]
        [SerializeField] private float releaseDelay = 0f;

        protected override void Fire(List<Enemy> targets)
        {
            int n = Mathf.Min(Data.targetsPerShot, targets.Count);
            var picked = targets.GetRange(0, n);          // копия: общий список перезапишется на следующем бите

            if (releaseDelay <= 0f) Launch(picked);
            else StartCoroutine(LaunchAfter(picked, releaseDelay));
        }

        private IEnumerator LaunchAfter(List<Enemy> picked, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (!IsDeactivated) Launch(picked);
        }

        private void Launch(List<Enemy> picked)
        {
            foreach (var e in picked)
            {
                if (e == null || !e.IsAlive) continue;
                var p = Instantiate(projectilePrefab, MuzzlePosition, Quaternion.identity);
                p.Launch(e, MakeHit(), projectileSpeed);
            }
        }
    }
}