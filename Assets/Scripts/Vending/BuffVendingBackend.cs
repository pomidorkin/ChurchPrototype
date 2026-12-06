using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>Бафы из общего каталога: покупка = иконка на алтаре + постоянный эффект до конца забега.</summary>
    public class BuffVendingBackend : VendingBackend
    {
        [SerializeField] private BuffCatalog catalog;
        [SerializeField] private Altar altar;

        public override IReadOnlyList<IVendingItem> Items => catalog.buffs;

        private void OnEnable() { if (altar != null) altar.Changed += RaiseAvailabilityChanged; }
        private void OnDisable() { if (altar != null) altar.Changed -= RaiseAvailabilityChanged; }

        public override int CostOf(IVendingItem item) => ((BuffData)item).cost;
        public override bool IsAvailable(IVendingItem item) => !altar.IsOwned((BuffData)item);

        public override bool TryBuy(IVendingItem item, out PurchaseFailReason reason)
        {
            var buff = item as BuffData;
            if (buff == null) { reason = PurchaseFailReason.SoldOut; return false; }
            return altar.TryBuy(buff, out reason);
        }
    }
}