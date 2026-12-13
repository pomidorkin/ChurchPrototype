using System;
using UnityEngine;

namespace HolyTD
{
    /// <summary>Защищаемый объект.</summary>
    public class Tower : MonoBehaviour
    {
        public float Hp { get; private set; }
        public float MaxHp { get; private set; }
        public event Action<float, float> HpChanged;   // hp, max
        public event Action Destroyed;

        public void Init(float maxHp)
        {
            MaxHp = Hp = maxHp;
            HpChanged?.Invoke(Hp, MaxHp);
        }

        public void Heal(float amount)
        {
            if (Hp <= 0f || amount <= 0f) return;
            Hp = Mathf.Min(MaxHp, Hp + amount);
            HpChanged?.Invoke(Hp, MaxHp);
        }

        public void Damage(float amount)
        {
            if (Hp <= 0f) return;
            Hp = Mathf.Max(0f, Hp - amount);
            HpChanged?.Invoke(Hp, MaxHp);
            if (Hp <= 0f) Destroyed?.Invoke();
        }
    }
}