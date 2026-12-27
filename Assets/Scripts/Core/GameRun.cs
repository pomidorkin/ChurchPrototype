using System;
using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Центр забега: класс, статы, вода, перки, апгрейды и шина событий для перков/UI.
    /// Собирает всё вместе: BeatConductor → BiblePump → CandleSource → WaveSpawner.
    /// </summary>
    public class GameRun : MonoBehaviour
    {
        public static GameRun Current { get; private set; }

        [SerializeField] private ClassData startClass;      // позже подменяется выбором класса в меню
        [SerializeField] private ElementMatrix matrix;
        [SerializeField] private BiblePump bible;
        [SerializeField] private CandleSource candleSource;
        [SerializeField] private WaveSpawner spawner;
        [SerializeField] private Tower tower;
        [SerializeField] private bool autoStart = true;

        public ClassData Class { get; private set; }
        public StatSheet Stats { get; private set; }
        public HolyWater Water { get; private set; }
        public ElementMatrix Matrix => matrix;
        public Tower Tower => tower;
        /// <summary>Монеты (мета-валюта), заработанные в этом раунде.</summary>
        public float CoinsEarnedThisRun { get; private set; }
        public event Action<float> CoinsEarned;      // сколько монет начислено за одно убийство

        // ── События ──────────────────────────────────────────────────────────────
        public event Action ClassApplied;
        public event Action BibleHit;
        public event Action<Weapon> WeaponFired;
        public event Action<Candle> CandlePlaced;
        public event Action<Enemy> EnemyKilled;
        public event Action<PerkData> PerkAdded;
        public event Action<UpgradeData, int> UpgradeBought;
        public event Action<BuffData> BuffApplied;
        public event Action Lost;

        public void RaiseBibleHit() => BibleHit?.Invoke();
        public void RaiseWeaponFired(Weapon w) => WeaponFired?.Invoke(w);
        public void RaiseCandlePlaced(Candle c) => CandlePlaced?.Invoke(c);
        public void RaiseEnemyKilled(Enemy e) => EnemyKilled?.Invoke(e);

        private readonly List<PerkRuntime> runtimes = new List<PerkRuntime>();
        private readonly Dictionary<UpgradeData, int> upgradeLevels = new Dictionary<UpgradeData, int>();

        private void Awake()
        {
            Current = this;
            EnemyKilled += OnEnemyKilledCoins;
        }
        private void OnDestroy()
        {
            EnemyKilled -= OnEnemyKilledCoins;
            if (Current == this) Current = null;
        }

        private void OnEnemyKilledCoins(Enemy e)
        {
            float coins = e.Data.coinReward * Stats.Get(StatType.CoinsFromKillsMult);
            if (coins <= 0f) return;
            PlayerProfile.AddCoins(coins);
            PlayerProfile.AddKills(1);
            CoinsEarnedThisRun += coins;
            CoinsEarned?.Invoke(coins);
        }
        private void Start() { if (autoStart && startClass != null) Begin(startClass); }

        public void Begin(ClassData cls)
        {
            Class = cls;
            CoinsEarnedThisRun = 0f;
            ClearPerks();
            upgradeLevels.Clear();

            Stats = new StatSheet();
            foreach (var b in cls.baseStats) Stats.SetBase(b.stat, b.value);
            Water = new HolyWater(cls.startWater);

            BeatConductor.Instance.SetClass(cls);
            foreach (var p in cls.startingPerks) AddPerk(p);

            if (candleSource != null) candleSource.Init(cls);
            bible.StartPumping(cls);                  // первый слой запускает часы (epoch)

            if (tower != null)
            {
                tower.Init(Stats.Get(StatType.TowerMaxHp));
                tower.Destroyed += OnTowerDestroyed;
            }

            ClassApplied?.Invoke();                   // тут подписан HaloVisualizer и UI
            if (spawner != null) spawner.StartWaves();
        }

        // ── Perks / upgrades ─────────────────────────────────────────────────────

        public void AddPerk(PerkData perk)
        {
            if (perk == null) return;
            Stats.AddModifiers(perk, perk.modifiers);
            var rt = perk.CreateRuntime(this);
            if (rt != null) runtimes.Add(rt);
            PerkAdded?.Invoke(perk);
        }

        /// <summary>Применить купленный баф: модификаторы статов + опциональный перк. Действует до конца забега.</summary>
        public void ApplyBuff(BuffData buff)
        {
            if (buff == null) return;
            Stats.AddModifiers(buff, buff.modifiers);
            if (buff.perk != null) AddPerk(buff.perk);
            BuffApplied?.Invoke(buff);
        }

        public int LevelOf(UpgradeData u) => upgradeLevels.TryGetValue(u, out int l) ? l : 0;
        public bool IsMaxed(UpgradeData u) => LevelOf(u) >= u.levels.Count;
        public int NextCost(UpgradeData u) => IsMaxed(u) ? -1 : u.levels[LevelOf(u)].cost;

        public bool TryBuyUpgrade(UpgradeData u)
        {
            if (u == null || IsMaxed(u)) return false;
            var lvl = u.levels[LevelOf(u)];
            if (!Water.TrySpend(lvl.cost)) return false;

            Stats.AddModifiers(u, lvl.modifiers);
            if (lvl.grantsPerk != null) AddPerk(lvl.grantsPerk);
            upgradeLevels[u] = LevelOf(u) + 1;
            UpgradeBought?.Invoke(u, upgradeLevels[u]);
            return true;
        }

        private void ClearPerks()
        {
            foreach (var r in runtimes) r.Detach();
            runtimes.Clear();
        }

        private void OnTowerDestroyed()
        {
            if (spawner != null) spawner.StopWaves();
            bible.StopPumping();
            Lost?.Invoke();
        }
    }
}