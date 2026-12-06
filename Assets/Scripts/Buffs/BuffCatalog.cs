using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>Все бафы игры (одинаковы для всех классов). Новый баф = ассет BuffData + строка в этом списке.</summary>
    [CreateAssetMenu(menuName = "HolyTD/Buff Catalog")]
    public class BuffCatalog : ScriptableObject
    {
        public List<BuffData> buffs = new List<BuffData>();
    }
}