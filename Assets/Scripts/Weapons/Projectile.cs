using UnityEngine;

namespace HolyTD
{
    /// <summary>Простой самонаводящийся снаряд. Для тысяч снарядов позже добавь пул.</summary>
    public class Projectile : MonoBehaviour
    {
        private Enemy target;
        private HitInfo hit;
        private float speed;
        private Vector3 lastPos;

        public void Launch(Enemy target, HitInfo hit, float speed)
        {
            this.target = target; this.hit = hit; this.speed = speed;
            lastPos = target.transform.position;
        }

        private void Update()
        {
            if (target != null) lastPos = target.transform.position;

            transform.position = Vector3.MoveTowards(transform.position, lastPos, speed * Time.deltaTime);
            if ((transform.position - lastPos).sqrMagnitude > 0.01f) return;

            if (target != null) target.TakeHit(hit);   // цель могла умереть по пути — тогда просто исчезаем
            Destroy(gameObject);
        }
    }
}
