using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Стол: слоты свечей и слоты оружия. Покупка свечи занимает слот свечи И слот оружия
    /// (в нём спавнится оружие этой свечи). Единственное место, где свечи покупаются и ставятся.
    /// </summary>
    public class Table : MonoBehaviour
    {
        [SerializeField] private List<TableSlot> slots = new List<TableSlot>();
        [SerializeField] private List<WeaponSlot> weaponSlots = new List<WeaponSlot>();
        [SerializeField] private CandleSource candleSource;
        [Tooltip("Не больше одной горящей свечи каждого типа (трек не должен дублироваться).")]
        [SerializeField] private bool uniqueCandles = true;

        public IReadOnlyList<TableSlot> Slots => slots;
        public IReadOnlyList<WeaponSlot> WeaponSlots => weaponSlots;

        /// <summary>Свеча поставлена или догорела.</summary>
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
            foreach (var s in slots) if (s != null && s.IsFree) return s;
            return null;
        }

        public WeaponSlot FirstFreeWeaponSlot()
        {
            foreach (var s in weaponSlots) if (s != null && s.IsFree) return s;
            return null;
        }

        /// <summary>Есть и слот свечи, и слот оружия.</summary>
        public bool HasRoomForCandle => FirstFreeSlot() != null && FirstFreeWeaponSlot() != null;

        public bool IsOnTable(CandleData c)
        {
            foreach (var s in slots)
                if (s != null && s.Current != null && s.Current.Data == c) return true;
            return false;
        }

        public bool IsAvailable(CandleData c) => !uniqueCandles || !IsOnTable(c);

        public bool TryPlace(CandleData data, TableSlot slot)
        {
            var run = GameRun.Current;
            if (run == null || data == null || slot == null || !slot.IsFree) return false;
            if (!IsAvailable(data)) return false;
            if (candleSource != null && !candleSource.Available.Contains(data)) return false;

            var weaponSlot = FirstFreeWeaponSlot();
            if (weaponSlot == null) return false;
            if (data.prefab == null || data.weapon == null || data.weapon.prefab == null)
            {
                Debug.LogError($"[Table] У свечи '{data.name}' не назначены prefab свечи или weapon.prefab.", data);
                return false;
            }
            if (!run.Water.TrySpend(CostOf(data))) return false;

            var candle = Instantiate(data.prefab, slot.transform.position, slot.transform.rotation, slot.transform);
            var weapon = Instantiate(data.weapon.prefab, weaponSlot.transform.position, weaponSlot.transform.rotation, weaponSlot.transform);

            candle.Init(data, slot, run.Stats.Get(StatType.CandleLifetimeMult), weapon);
            weapon.Activate(data.weapon, candle, weaponSlot);   // эффект появления + регистрация дорожки
            weaponSlot.Occupy(weapon);
            slot.Occupy(candle);                                // после Init: событие уходит, когда у свечи уже есть Data

            candleSource?.OnPlaced(data);
            run.RaiseCandlePlaced(candle);
            return true;
        }
    }
}