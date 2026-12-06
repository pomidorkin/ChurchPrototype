using System;
using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    public enum PurchaseFailReason { NoFreeSlot, NotEnoughWater, SoldOut }

    /// <summary>
    /// Что продаёт один набор слотов автомата и как проходит покупка.
    /// Свечи и бафы — две реализации. Новый вид товара = новый наследник.
    /// </summary>
    public abstract class VendingBackend : MonoBehaviour
    {
        public abstract IReadOnlyList<IVendingItem> Items { get; }
        public abstract int CostOf(IVendingItem item);
        /// <summary>false = раскуплено ("Sold out").</summary>
        public abstract bool IsAvailable(IVendingItem item);
        public abstract bool TryBuy(IVendingItem item, out PurchaseFailReason reason);

        /// <summary>Список товаров пересобран (например, выбран класс).</summary>
        public event Action ItemsChanged;
        /// <summary>Изменилось, что раскуплено, а что нет.</summary>
        public event Action AvailabilityChanged;

        protected void RaiseItemsChanged() => ItemsChanged?.Invoke();
        protected void RaiseAvailabilityChanged() => AvailabilityChanged?.Invoke();
    }
}