using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HolyTD
{
    /// <summary>Стол со слотами под свечи. Единственное место, где свечи покупаются и ставятся.</summary>
    public class Table : MonoBehaviour
    {
        [SerializeField] private List<TableSlot> slots = new List<TableSlot>();
        [SerializeField] private CandleSource candleSource;
        [Tooltip("Не больше одной горящей свечи каждого типа (трек не должен дублироваться).")]
        [SerializeField] private bool uniqueCandles = true;

        public IReadOnlyList<TableSlot> Slots => slots;

        /// <summary>Что-то изменилось: свеча поставлена или догорела.</summary>
        public event Action AvailabilityChanged;

        private void Awake()
        {
            foreach (var s in slots) if (s != null) s.Changed += RaiseAvailabilityChanged;
        }

        private void OnDestroy()
        {
            foreach (var s in slots) if (s != null) s.Changed -= RaiseAvailabilityChanged;
        }

        private void RaiseAvailabilityChanged() => AvailabilityChanged?.Invoke();

        public int CostOf(CandleData c) =>
            Mathf.Max(0, Mathf.RoundToInt(c.cost * GameRun.Current.Stats.Get(StatType.CandleCostMult)));

        public TableSlot FirstFreeSlot()
        {
            foreach (var s in slots) if (s.IsFree) return s;
            return null;
        }

        /// <summary>Эта свеча сейчас горит на столе.</summary>
        public bool IsOnTable(CandleData c)
        {
            foreach (var s in slots)
                if (s != null && s.Current != null && s.Current.Data == c) return true;
            return false;
        }

        /// <summary>Можно ли сейчас купить такую свечу (с учётом правила "одна свеча каждого типа").</summary>
        public bool IsAvailable(CandleData c) => !uniqueCandles || !IsOnTable(c);

        public bool TryPlace(CandleData data, TableSlot slot)
        {
            var run = GameRun.Current;
            if (run == null || data == null || slot == null || !slot.IsFree) return false;
            if (!IsAvailable(data)) return false;
            if (candleSource != null && !candleSource.Available.Contains(data)) return false;
            if (!run.Water.TrySpend(CostOf(data))) return false;

            var candle = Instantiate(data.prefab, slot.transform.position, slot.transform.rotation, slot.transform);
            candle.Init(data, slot, run.Stats.Get(StatType.CandleLifetimeMult));
            slot.Occupy(candle);                    // после Init: у свечи уже есть Data, когда уходит событие
            candleSource?.OnPlaced(data);
            run.RaiseCandlePlaced(candle);
            return true;
        }
    }
}