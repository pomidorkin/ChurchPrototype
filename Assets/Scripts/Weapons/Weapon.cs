using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace HolyTD
{
    /// <summary>
    /// Основа любого оружия. Стреляет на каждый таймстемп своей дорожки.
    /// Что оружие делает — решает наследник. Три уровня кастомизации:
    ///   1) UnityEvent в инспекторе (onActivated / onFired / onDeactivated) — анимация, партиклы, звук без кода;
    ///   2) переопределить Fire(targets) — как наносится урон / что вылетает (готовые: Hitscan, Projectile, Aura);
    ///   3) переопределить OnBeat() целиком — оружие без целей (бафы, лечение башни и т.п.).
    /// Хуки для своего кода: OnActivated, OnFired, OnDeactivating.
    ///
    /// Жизненный цикл ведёт Table/Candle: Activate при покупке свечи, Deactivate когда свеча прогорела.
    /// </summary>
    public abstract class Weapon : MonoBehaviour
    {
        [Header("Points")]
        [Tooltip("Откуда вылетает снаряд. Пусто = центр объекта.")]
        [SerializeField] protected Transform muzzle;
        [Tooltip("Что поворачивать к цели (например, корпус лучника). Пусто = весь объект.")]
        [SerializeField] protected Transform rotatePart;
        [SerializeField] protected bool faceTargets;

        [Header("Animation (необязательно)")]
        [SerializeField] protected Animator animator;
        [Tooltip("Триггер анимации выстрела в Animator Controller.")]
        [SerializeField] protected string fireTrigger = "Shoot";
        [Tooltip("Триггер анимации исчезновения (если есть).")]
        [SerializeField] protected string despawnTrigger = "Despawn";

        [Header("Spawn / despawn effects")]
        [SerializeField] private GameObject spawnVfx;
        [SerializeField] private GameObject despawnVfx;
        [SerializeField] private Vector3 vfxOffset = new Vector3(0f, 0.5f, 0f);
        [SerializeField] private float vfxLifetime = 3f;
        [Tooltip("Сколько оружие остаётся на сцене после гибели свечи (чтобы доиграла анимация исчезновения), сек.")]
        [SerializeField] private float despawnDelay = 0f;

        [Header("Hooks")]
        public UnityEvent onActivated;
        public UnityEvent onFired;
        public UnityEvent onDeactivated;

        public WeaponData Data { get; private set; }
        public Candle Candle { get; private set; }
        public WeaponSlot Slot { get; private set; }
        /// <summary>Дорожка оружия играет (оно стреляет). Пока false — свеча не горит.</summary>
        public bool IsPlaying => !deactivated && layer != null && layer.IsPlaying;
        public bool IsDeactivated => deactivated;

        protected Vector3 MuzzlePosition => muzzle != null ? muzzle.position : transform.position;

        private BeatLayer layer;
        private bool deactivated;
        private readonly List<Enemy> targetBuffer = new List<Enemy>(32);
        private readonly HashSet<int> animParams = new HashSet<int>();

        // ── Lifecycle ────────────────────────────────────────────────────────────

        protected virtual void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator != null)
                foreach (var p in animator.parameters) animParams.Add(p.nameHash);
        }

        /// <summary>Вызывает Table при покупке свечи.</summary>
        public void Activate(WeaponData data, Candle candle, WeaponSlot slot)
        {
            Data = data;
            Candle = candle;
            Slot = slot;

            Vfx.Spawn(spawnVfx, transform.position + vfxOffset, Quaternion.identity, vfxLifetime);
            layer = BeatConductor.Instance.RegisterLayer(data.beatMap, HandleBeat);

            onActivated?.Invoke();
            OnActivated();
        }

        /// <summary>Вызывает Candle, когда прогорела. Оружие перестаёт стрелять и исчезает.</summary>
        public void Deactivate()
        {
            if (deactivated) return;
            deactivated = true;

            Release();
            Vfx.Spawn(despawnVfx, transform.position + vfxOffset, Quaternion.identity, vfxLifetime);
            SetAnimTrigger(despawnTrigger);
            onDeactivated?.Invoke();
            OnDeactivating();

            Destroy(gameObject, despawnDelay);
        }

        private void Release()
        {
            if (layer != null && BeatConductor.Instance != null)
                BeatConductor.Instance.UnregisterLayer(layer, HandleBeat);
            layer = null;
            if (Slot != null) Slot.Clear();
        }

        private void OnDestroy()
        {
            if (!deactivated) Release();   // удалили не через Deactivate — всё равно освобождаем слот и дорожку
        }

        private void HandleBeat()
        {
            if (deactivated || Data == null) return;
            OnBeat();
        }

        // ── Переопределяй в наследниках ──────────────────────────────────────────

        /// <summary>Каждый бит дорожки. По умолчанию: найти цели → повернуться → анимация → Fire.</summary>
        protected virtual void OnBeat()
        {
            var targets = FindTargets();
            if (targets.Count == 0) return;

            if (faceTargets) FaceTarget(targets[0]);
            SetAnimTrigger(fireTrigger);
            Fire(targets);
            NotifyFired(targets);
        }

        /// <summary>Сам выстрел: нанести урон, создать снаряд, наложить дебаф...</summary>
        protected abstract void Fire(List<Enemy> targets);

        /// <summary>Сразу после выстрела (свой код: доп. анимация, частицы, звук...).</summary>
        protected virtual void OnFired(IReadOnlyList<Enemy> targets) { }
        protected virtual void OnActivated() { }
        protected virtual void OnDeactivating() { }

        // ── Помощники ────────────────────────────────────────────────────────────

        /// <summary>Вызывает хуки выстрела. Зови сам, если переопределяешь OnBeat целиком.</summary>
        protected void NotifyFired(IReadOnlyList<Enemy> targets)
        {
            onFired?.Invoke();
            OnFired(targets);
            if (SfxPlayer.Instance != null) SfxPlayer.Instance.Play(Data.hitSfx);
            var run = GameRun.Current;
            if (run != null) run.RaiseWeaponFired(this);
        }

        protected HitInfo MakeHit()
        {
            var run = GameRun.Current;
            return new HitInfo
            {
                damage = Data.damage * (run != null ? run.Stats.Get(StatType.DamageMult) : 1f),
                element = Data.element,
                statusEffects = Data.statusEffects,
                source = Data
            };
        }

        protected void ApplyHit(Enemy e)
        {
            if (e != null && e.IsAlive) e.TakeHit(MakeHit());
        }

        /// <summary>Все враги в радиусе, отсортированные по Data.targeting. Список общий — копируй, если нужен позже.</summary>
        protected List<Enemy> FindTargets()
        {
            var into = targetBuffer;
            into.Clear();
            float r2 = Data.range * Data.range;
            Vector3 p = transform.position;
            var all = EnemyRegistry.All;
            for (int i = 0; i < all.Count; i++)
                if ((all[i].transform.position - p).sqrMagnitude <= r2) into.Add(all[i]);

            switch (Data.targeting)
            {
                case TargetingMode.First: into.Sort((a, b) => b.PathProgress.CompareTo(a.PathProgress)); break;
                case TargetingMode.Nearest: into.Sort((a, b) => (a.transform.position - p).sqrMagnitude.CompareTo((b.transform.position - p).sqrMagnitude)); break;
                case TargetingMode.Strongest: into.Sort((a, b) => b.Hp.CompareTo(a.Hp)); break;
                case TargetingMode.Random:
                    for (int i = into.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (into[i], into[j]) = (into[j], into[i]); }
                    break;
            }
            return into;
        }

        protected void FaceTarget(Enemy e)
        {
            var part = rotatePart != null ? rotatePart : transform;
            Vector3 dir = e.transform.position - part.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f) part.rotation = Quaternion.LookRotation(dir);
        }

        protected void SetAnimTrigger(string triggerName)
        {
            if (animator == null || string.IsNullOrEmpty(triggerName)) return;
            int hash = Animator.StringToHash(triggerName);
            if (animParams.Contains(hash)) animator.SetTrigger(hash);
        }

        private void OnDrawGizmosSelected()
        {
            if (Data == null) return;
            Gizmos.color = new Color(1f, 0.9f, 0.3f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, Data.range);
        }
    }
}