using System;
using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Профиль игрока: мета-валюта (монеты за убийства), купленные классы, выбранный класс. Хранится в SaveSystem.
    /// Статический фасад: звать откуда угодно (меню, GameRun), подписываться на CoinsChanged для UI.
    /// </summary>
    public static class PlayerProfile
    {
        public const int UnitsPerCoin = 100;     // точность: 0.01 монеты
        private const string Key = "profile";

        public static event Action<float> CoinsChanged;
        public static event Action<ClassData> ClassUnlocked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { CoinsChanged = null; ClassUnlocked = null; }

        private static ProfileData Data => SaveSystem.Get<ProfileData>(Key);

        // ── Монеты ───────────────────────────────────────────────────────────────

        public static float Coins => Data.coinUnits / (float)UnitsPerCoin;

        public static void AddCoins(float amount)
        {
            long units = Mathf.RoundToInt(amount * UnitsPerCoin);
            if (units <= 0) return;
            Data.coinUnits += units;
            Touch();
        }

        public static bool CanAfford(float cost) => Data.coinUnits >= Mathf.RoundToInt(cost * UnitsPerCoin);

        public static bool TrySpendCoins(float cost)
        {
            long units = Mathf.RoundToInt(cost * UnitsPerCoin);
            if (units < 0 || Data.coinUnits < units) return false;
            Data.coinUnits -= units;
            Touch();
            return true;
        }

        public static void AddKills(int n) { Data.totalKills += n; SaveSystem.MarkDirty(); }
        public static long TotalKills => Data.totalKills;

        // ── Классы ───────────────────────────────────────────────────────────────

        public static bool IsClassUnlocked(ClassData c) =>
            c != null && (c.startsUnlocked || Data.unlockedClasses.Contains(c.id));

        /// <summary>Купить класс за монеты. true — куплен (или уже был куплен).</summary>
        public static bool TryUnlockClass(ClassData c)
        {
            if (c == null) return false;
            if (IsClassUnlocked(c)) return true;
            if (!TrySpendCoins(c.unlockCost)) return false;

            Data.unlockedClasses.Add(c.id);
            SaveSystem.MarkDirty();
            ClassUnlocked?.Invoke(c);
            return true;
        }

        public static string SelectedClassId
        {
            get => Data.selectedClassId;
            set { Data.selectedClassId = value ?? ""; SaveSystem.MarkDirty(); }
        }

        private static void Touch()
        {
            SaveSystem.MarkDirty();
            CoinsChanged?.Invoke(Coins);
        }
    }
}