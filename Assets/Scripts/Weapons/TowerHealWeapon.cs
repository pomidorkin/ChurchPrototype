using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// ПРИМЕР оружия без целей (бафф): на каждый бит лечит башню. Копируй как шаблон для своих
    /// бафов — свой OnBeat, а в конце NotifyFired(...), чтобы сработали хуки и звук.
    /// </summary>
    public class TowerHealWeapon : Weapon
    {
        [SerializeField] private float healPerBeat = 2f;

        protected override void OnBeat()
        {
            var run = GameRun.Current;
            if (run == null || run.Tower == null) return;

            SetAnimTrigger(fireTrigger);
            run.Tower.Heal(healPerBeat);
            NotifyFired(null);
        }

        protected override void Fire(List<Enemy> targets) { }   // не используется: OnBeat переопределён
    }
}