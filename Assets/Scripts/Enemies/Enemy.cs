using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Универсальный враг. Состояния: Moving → Attacking → Dead.
    /// Animator необязателен. Если он есть, ожидаются параметры (любые отсутствующие просто пропускаются):
    ///   IsMoving (bool), Speed (float, множитель скорости с учётом замедления),
    ///   Attack (trigger), Die (trigger).
    /// </summary>
    public class Enemy : MonoBehaviour
    {
        private enum State { Moving, Attacking, Dead }
        private class ActiveStatus { public StatusEffectData data; public float remaining; }

        [SerializeField] private Animator animator;

        public EnemyData Data { get; private set; }
        public float Hp { get; private set; }
        /// <summary>Пройденный путь — для таргетинга "первый к башне".</summary>
        public float PathProgress { get; private set; }
        public bool IsAlive => state != State.Dead;

        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int DieHash = Animator.StringToHash("Die");
        private bool hasIsMoving, hasSpeed, hasAttack, hasDie;

        private EnemyPath path;
        private Tower tower;
        private int waypoint = 1;
        private State state = State.Moving;
        private readonly List<ActiveStatus> statuses = new List<ActiveStatus>();

        private float attackTimer, hitTimer;
        private bool hitPending;

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator == null) return;
            hasIsMoving = HasParam("IsMoving");
            hasSpeed = HasParam("Speed");
            hasAttack = HasParam("Attack");
            hasDie = HasParam("Die");
        }

        private bool HasParam(string paramName)
        {
            foreach (var p in animator.parameters) if (p.name == paramName) return true;
            return false;
        }

        public void Init(EnemyData data, EnemyPath path, Tower tower)
        {
            Data = data; this.path = path; this.tower = tower;
            Hp = data.maxHp;
            transform.position = path.Point(0);
            if (path.Count > 1) FaceDirectionInstant(path.Point(1) - path.Point(0));
            if (animator != null && hasIsMoving) animator.SetBool(IsMovingHash, true);
        }

        private void OnEnable() => EnemyRegistry.Add(this);
        private void OnDisable() => EnemyRegistry.Remove(this);

        private void Update()
        {
            if (state == State.Dead) return;

            TickStatuses();
            if (state == State.Dead) return;     // мог умереть от DoT

            if (state == State.Moving) Move();
            else Attack();
        }

        // ── Movement ─────────────────────────────────────────────────────────────

        private void Move()
        {
            float speedMul = SpeedMultiplier();
            float step = Data.speed * speedMul * Time.deltaTime;
            PathProgress += step;

            Vector3 target = path.Point(waypoint);
            FaceDirection(target - transform.position);
            transform.position = Vector3.MoveTowards(transform.position, target, step);

            if (animator != null && hasSpeed) animator.SetFloat(SpeedHash, speedMul);

            if ((transform.position - target).sqrMagnitude > 0.0001f) return;
            waypoint++;
            if (waypoint >= path.Count) StartAttacking();
        }

        private void FaceDirection(Vector3 dir)
        {
            dir.y = 0f;                                   // поворот только вокруг вертикали
            if (dir.sqrMagnitude < 0.0001f) return;
            var want = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, Data.turnSpeed * Time.deltaTime);
        }

        private void FaceDirectionInstant(Vector3 dir)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir);
        }

        // ── Attack ───────────────────────────────────────────────────────────────

        private void StartAttacking()
        {
            state = State.Attacking;
            attackTimer = 0f;                              // первый удар сразу
            if (animator != null && hasIsMoving) animator.SetBool(IsMovingHash, false);
            if (animator != null && hasSpeed) animator.SetFloat(SpeedHash, 1f);
        }

        private void Attack()
        {
            if (tower == null) return;
            FaceDirection(tower.transform.position - transform.position);

            if (hitPending)
            {
                hitTimer -= Time.deltaTime;
                if (hitTimer <= 0f)
                {
                    hitPending = false;
                    tower.Damage(Data.damageToTower);
                }
            }

            attackTimer -= Time.deltaTime;
            if (attackTimer <= 0f)
            {
                attackTimer = Data.attackInterval;
                if (animator != null && hasAttack) animator.SetTrigger(AttackHash);
                hitPending = true;
                hitTimer = Data.attackHitDelay;
            }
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
            if (Hp <= 0f) Die();
        }

        private void Die()
        {
            state = State.Dead;
            EnemyRegistry.Remove(this);                   // сразу перестаём быть целью

            var run = GameRun.Current;
            if (run != null)
            {
                run.Water.Add(Mathf.RoundToInt(Data.waterReward * run.Stats.Get(StatType.WaterFromKillsMult)));
                run.RaiseEnemyKilled(this);
            }

            if (animator != null && hasDie && Data.deathDelay > 0f)
            {
                animator.SetTrigger(DieHash);
                Destroy(gameObject, Data.deathDelay);
            }
            else Destroy(gameObject);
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