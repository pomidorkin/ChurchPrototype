using UnityEngine;

namespace HolyTD
{
    public enum StatusType
    {
        Slow,          // magnitude = доля замедления (0.4 = -40% скорости)
        DamageOverTime,// magnitude = урон в секунду, стихия = element
        Vulnerable     // magnitude = +доля получаемого урона (0.25 = +25%)
    }

    /// <summary>Дебаф. Новые типы: добавь в enum и обработай в Enemy.</summary>
    [CreateAssetMenu(menuName = "HolyTD/Status Effect")]
    public class StatusEffectData : ScriptableObject
    {
        public StatusType type;
        public float duration = 3f;
        public float magnitude = 0.3f;
        public DamageElement element = DamageElement.HolyFire;   // для DoT
    }
}
