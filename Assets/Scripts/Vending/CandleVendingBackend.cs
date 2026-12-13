using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>Свечи класса: покупка = поставить свечу в свободный слот стола.</summary>
    public class CandleVendingBackend : VendingBackend
    {
        [SerializeField] private CandleSource source;   // ShopCandleSource
        [SerializeField] private Table table;

        public override IReadOnlyList<IVendingItem> Items => source.Available;

        private void OnEnable()
        {
            if (source != null) source.Changed += RaiseItemsChanged;
            if (table != null) table.AvailabilityChanged += RaiseAvailabilityChanged;
        }

        private void OnDisable()
        {
            if (source != null) source.Changed -= RaiseItemsChanged;
            if (table != null) table.AvailabilityChanged -= RaiseAvailabilityChanged;
        }

        public override int CostOf(IVendingItem item) => table.CostOf((CandleData)item);
        public override bool IsAvailable(IVendingItem item) => table.IsAvailable((CandleData)item);

        public override bool TryBuy(IVendingItem item, out PurchaseFailReason reason)
        {
            reason = PurchaseFailReason.SoldOut;
            var candle = item as CandleData;
            var run = GameRun.Current;
            if (candle == null || run == null) return false;

            if (!table.IsAvailable(candle)) return false;
            var slot = table.FirstFreeSlot();
            if (slot == null || table.FirstFreeWeaponSlot() == null) { reason = PurchaseFailReason.NoFreeSlot; return false; }
            if (!run.Water.CanAfford(table.CostOf(candle))) { reason = PurchaseFailReason.NotEnoughWater; return false; }
            if (!table.TryPlace(candle, slot)) { reason = PurchaseFailReason.NoFreeSlot; return false; }
            return true;
        }
    }
}