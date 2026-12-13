using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Несёт бомбу: дошёл до башни → короткий запал → один взрыв с большим уроном, враг погибает.
    /// Убит во время запала — не взрывается. За самоубийство награды нет.
    /// Анимация: необязательный триггер "Explode" (поджёг фитиль).
    /// </summary>
    public class SuicideBombBehaviour : EnemyBehaviour
    {
        [SerializeField] private float damage = 30f;
        [SerializeField] private float fuseTime = 0.6f;
        [SerializeField] private GameObject explosionVfx;
        [SerializeField] private Vector3 vfxOffset = new Vector3(0f, 1f, 0f);
        [SerializeField] private float vfxLifetime = 3f;
        [SerializeField] private AudioClip explosionSfx;

        private bool armed, exploded;
        private float timer;

        public override void OnReachedTower()
        {
            armed = true;
            timer = fuseTime;
            enemy.SetTrigger("Explode");
        }

        public override void Tick(float dt)
        {
            if (!armed || exploded) return;
            if (enemy.Tower != null) enemy.FaceTowards(enemy.Tower.transform.position);

            timer -= dt;
            if (timer <= 0f) Explode();
        }

        private void Explode()
        {
            exploded = true;   // взрыв строго один раз
            if (enemy.Tower != null) enemy.Tower.Damage(damage);
            Enemy.SpawnVfx(explosionVfx, enemy.transform.position + vfxOffset, vfxLifetime);
            if (SfxPlayer.Instance != null) SfxPlayer.Instance.Play(explosionSfx);
            enemy.Die(DeathCause.Suicide);
        }
    }
}