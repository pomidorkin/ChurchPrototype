using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Что делает враг, дойдя до башни. Повесь наследника на префаб врага (рядом с Enemy).
    /// Новое поведение = новый класс-наследник и пара переопределений.
    /// Из поведения доступны: enemy.Tower, enemy.FaceTowards(...), enemy.SetTrigger(...), enemy.Die(...).
    /// </summary>
    public abstract class EnemyBehaviour : MonoBehaviour
    {
        protected Enemy enemy;

        public void Bind(Enemy e)
        {
            enemy = e;
            OnBound();
        }

        protected virtual void OnBound() { }

        /// <summary>Один раз: враг дошёл до конца пути.</summary>
        public abstract void OnReachedTower();

        /// <summary>Каждый кадр, пока враг стоит у башни и жив.</summary>
        public virtual void Tick(float dt) { }

        /// <summary>Враг умер (убит или самоуничтожился).</summary>
        public virtual void OnDeath(DeathCause cause) { }
    }
}