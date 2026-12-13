using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>Как умер враг. Killed — убит оружием (награда, событие EnemyKilled); Suicide — самоуничтожился.</summary>
    public enum DeathCause { Killed, Suicide }

    /// <summary>Множители характеристик врага для конкретной волны (см. WaveSet).</summary>
    [System.Serializable]
    public struct EnemyScale
    {
        public float hp, speed, reward;
        public static EnemyScale One => new EnemyScale { hp = 1f, speed = 1f, reward = 1f };
    }

    /// <summary>
    /// Универсальный враг: идёт по пути, получает урон с учётом стихий, держит дебафы.
    /// Состояния: Moving → Arrived (дальше рулит EnemyBehaviour) → Dead.
    ///
    /// Иерархия префаба:  Enemy (этот компонент + EnemyBehaviour)  →  Model (Animator, Humanoid)
    /// Animator необязателен. Параметры (любой отсутствующий пропускается):
    ///   IsMoving (bool), MoveSpeed (float, м/с), AnimSpeed (float, множитель для клипа ходьбы),
    ///   Attack (trigger), Die (trigger) + любые свои триггеры через SetTrigger("Имя").
    /// </summary>
    public class Enemy : MonoBehaviour
    {
        private enum State { Moving, Arrived, Dead }
        private class ActiveStatus { public StatusEffectData data; public float remaining; }

        [SerializeField] private Animator animator;

        public EnemyData Data { get; private set; }
        public Tower Tower { get; private set; }
        public Animator Animator => animator;
        public float Hp { get; private set; }
        public float MaxHp { get; private set; }
        /// <summary>Пройденный путь — для таргетинга "первый к башне".</summary>
        public float PathProgress { get; private set; }
        /// <summary>Текущая скорость движения, м/с (с учётом замедлений).</summary>
        public float CurrentSpeed { get; private set; }
        public bool IsAlive => state != State.Dead;

        public static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int DieHash = Animator.StringToHash("Die");
        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
        private static readonly int AnimSpeedHash = Animator.StringToHash("AnimSpeed");

        private readonly HashSet<int> animParams = new HashSet<int>();
        private readonly List<ActiveStatus> statuses = new List<ActiveStatus>();
        private EnemyBehaviour behaviour;
        private EnemyPath path;
        private int waypoint = 1;
        private State state = State.Moving;
        private float baseSpeed, rewardMul = 1f;

        // ── Lifecycle ────────────────────────────────────────────────────────────

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.applyRootMotion = false;          // движением управляет код, иначе будет скольжение
                foreach (var p in animator.parameters) animParams.Add(p.nameHash);
            }
            behaviour = GetComponent<EnemyBehaviour>();
        }

        public void Init(EnemyData data, EnemyPath path, Tower tower) => Init(data, path, tower, EnemyScale.One);

        public void Init(EnemyData data, EnemyPath path, Tower tower, EnemyScale scale)
        {
            Data = data; this.path = path; Tower = tower;
            MaxHp = Hp = data.maxHp * scale.hp;
            rewardMul = scale.reward;
            baseSpeed = data.speed * scale.speed * Random.Range(1f - data.speedVariance, 1f + data.speedVariance);

            transform.position = path.Point(0);
            if (path.Count > 1)
            {
                var dir = path.Point(1) - path.Point(0); dir.y = 0f;
                if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir);
            }

            SetBool(IsMovingHash, true);
            if (behaviour != null) behaviour.Bind(this);
            else Debug.LogWarning($"[Enemy] На префабе '{name}' нет EnemyBehaviour — у башни он просто остановится.", this);
        }

        private void OnEnable() => EnemyRegistry.Add(this);
        private void OnDisable() => EnemyRegistry.Remove(this);

        private void Update()
        {
            if (state == State.Dead) return;

            TickStatuses();
            if (state == State.Dead) return;     // мог умереть от DoT

            if (state == State.Moving) Move();
            else if (behaviour != null) behaviour.Tick(Time.deltaTime);
        }

        // ── Movement ─────────────────────────────────────────────────────────────

        private void Move()
        {
            float speed = baseSpeed * SpeedMultiplier();
            CurrentSpeed = speed;
            float step = speed * Time.deltaTime;
            PathProgress += step;

            Vector3 target = path.Point(waypoint);
            FaceTowards(target);
            transform.position = Vector3.MoveTowards(transform.position, target, step);
            UpdateMoveAnimation(speed);

            if ((transform.position - target).sqrMagnitude > 0.0001f) return;
            waypoint++;
            if (waypoint >= path.Count) Arrive();
        }

        // Анимация ходьбы подгоняется под реальную скорость: нет скольжения ног, замедление замедляет и шаг
        private void UpdateMoveAnimation(float speed)
        {
            SetFloat(MoveSpeedHash, speed);
            float reference = Data.clipReferenceSpeed;
            SetFloat(AnimSpeedHash, reference > 0.01f ? speed / reference : 1f);
        }

        private void Arrive()
        {
            state = State.Arrived;
            CurrentSpeed = 0f;
            SetBool(IsMovingHash, false);
            SetFloat(MoveSpeedHash, 0f);
            SetFloat(AnimSpeedHash, 1f);
            if (behaviour != null) behaviour.OnReachedTower();
        }

        // ── API для поведений ────────────────────────────────────────────────────

        /// <summary>Плавно повернуться к точке (только вокруг вертикали).</summary>
        public void FaceTowards(Vector3 worldPoint)
        {
            Vector3 dir = worldPoint - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, Quaternion.LookRotation(dir), Data.turnSpeed * Time.deltaTime);
        }

        public void SetTrigger(string triggerName) => SetTrigger(Animator.StringToHash(triggerName));

        public void SetTrigger(int hash)
        {
            if (animator != null && animParams.Contains(hash)) animator.SetTrigger(hash);
        }

        private void SetBool(int hash, bool v) { if (animator != null && animParams.Contains(hash)) animator.SetBool(hash, v); }
        private void SetFloat(int hash, float v) { if (animator != null && animParams.Contains(hash)) animator.SetFloat(hash, v); }

        /// <summary>Создать отдельный объект с эффектом (взрыв, партиклы смерти) и удалить его через lifetime.</summary>
        public static void SpawnVfx(GameObject prefab, Vector3 position, float lifetime)
        {
            if (prefab == null) return;
            var vfx = Instantiate(prefab, position, Quaternion.identity);
            if (lifetime > 0f) Destroy(vfx, lifetime);
        }

        // ── Damage / status ──────────────────────────────────────────────────────

        public void TakeHit(in HitInfo hit)
        {
            if (state == State.Dead) return;
            var run = GameRun.Current;
            float mult = run != null && run.Matrix != null ? run.Matrix.Get(hit.element, Data.kind) : 1f;
            ApplyDamage(hit.damage * mult * VulnerabilityMultiplier());

            if (hit.statusEffects != null)
                foreach (var s in hit.statusEffects) if (s != null) AddStatus(s);
        }

        private void ApplyDamage(float amount)
        {
            if (state == State.Dead) return;
            Hp -= amount;
            if (Hp <= 0f) Die(DeathCause.Killed);
        }

        public void Die(DeathCause cause = DeathCause.Killed)
        {
            if (state == State.Dead) return;
            state = State.Dead;
            EnemyRegistry.Remove(this);                   // сразу перестаём быть целью

            var run = GameRun.Current;
            if (cause == DeathCause.Killed && run != null)
            {
                run.Water.Add(Mathf.RoundToInt(Data.waterReward * rewardMul * run.Stats.Get(StatType.WaterFromKillsMult)));
                run.RaiseEnemyKilled(this);
            }

            if (behaviour != null) behaviour.OnDeath(cause);

            // Партиклы — отдельный объект: живут сами, не зависят от того, когда удалится враг
            if (cause == DeathCause.Killed) SpawnVfx(Data.deathVfx, transform.position + Data.deathVfxOffset, Data.deathVfxLifetime);

            bool instant = cause == DeathCause.Suicide || Data.removeInstantlyOnDeath
                           || !animParams.Contains(DieHash) || Data.deathDelay <= 0f;
            if (instant) Destroy(gameObject);
            else { SetTrigger(DieHash); Destroy(gameObject, Data.deathDelay); }
        }

        private void AddStatus(StatusEffectData d)
        {
            foreach (var s in statuses)
                if (s.data == d) { s.remaining = d.duration; return; }
            statuses.Add(new ActiveStatus { data = d, remaining = d.duration });
        }

        private void TickStatuses()
        {
            for (int i = statuses.Count - 1; i >= 0; i--)
            {
                var s = statuses[i];
                if (s.data.type == StatusType.DamageOverTime)
                {
                    var run = GameRun.Current;
                    float m = run != null && run.Matrix != null ? run.Matrix.Get(s.data.element, Data.kind) : 1f;
                    ApplyDamage(s.data.magnitude * m * Time.deltaTime);
                    if (state == State.Dead) return;
                }
                s.remaining -= Time.deltaTime;
                if (s.remaining <= 0f) statuses.RemoveAt(i);
            }
        }

        private float SpeedMultiplier()
        {
            float slow = 0f;
            foreach (var s in statuses) if (s.data.type == StatusType.Slow) slow = Mathf.Max(slow, s.data.magnitude);
            return Mathf.Clamp01(1f - slow);
        }

        private float VulnerabilityMultiplier()
        {
            float v = 0f;
            foreach (var s in statuses) if (s.data.type == StatusType.Vulnerable) v += s.data.magnitude;
            return 1f + v;
        }
    }
}