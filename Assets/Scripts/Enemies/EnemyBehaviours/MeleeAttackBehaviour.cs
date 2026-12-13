using UnityEngine;

namespace HolyTD
{
    /// <summary>Дошёл до башни → стоит и бьёт её каждые Interval секунд (анимация: триггер Attack).</summary>
    public class MeleeAttackBehaviour : EnemyBehaviour
    {
        [SerializeField] private float damage = 5f;
        [SerializeField] private float interval = 1.5f;
        [Tooltip("Через сколько после запуска анимации урон реально наносится (подгони под кадр удара).")]
        [SerializeField] private float hitDelay = 0.4f;

        private bool active, hitPending;
        private float attackTimer, hitTimer;

        public override void OnReachedTower()
        {
            active = true;
            attackTimer = 0f;   // первый удар сразу
        }

        public override void Tick(float dt)
        {
            if (!active || enemy.Tower == null) return;
            enemy.FaceTowards(enemy.Tower.transform.position);

            if (hitPending)
            {
                hitTimer -= dt;
                if (hitTimer <= 0f)
                {
                    hitPending = false;
                    enemy.Tower.Damage(damage);
                }
            }

            attackTimer -= dt;
            if (attackTimer <= 0f)
            {
                attackTimer = interval;
                enemy.SetTrigger(Enemy.AttackHash);
                hitPending = true;
                hitTimer = hitDelay;
            }
        }
    }
}