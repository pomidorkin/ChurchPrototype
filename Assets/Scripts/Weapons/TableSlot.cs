using System;
using UnityEngine;

namespace HolyTD
{
    public class TableSlot : MonoBehaviour
    {
        public Candle Current { get; private set; }
        public bool IsFree => Current == null;

        /// <summary>Слот занят или освободился (для обновления доступности свечей в автомате).</summary>
        public event Action Changed;

        public void Occupy(Candle c) { Current = c; Changed?.Invoke(); }
        public void Clear() { Current = null; Changed?.Invoke(); }

        private void OnDrawGizmos()
        {
            Gizmos.color = IsFree ? Color.green : Color.red;
            Gizmos.DrawWireSphere(transform.position, 0.25f);
        }
    }
}