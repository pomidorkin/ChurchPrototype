using UnityEngine;
using UnityEngine.Events;

namespace HolyTD
{
    /// <summary>
    /// Свеча на столе. Горит CandleData.lifetime * CandleLifetimeMult секунд, считая с момента,
    /// когда её дорожка реально заиграла. Визуально "прогорает": тело опускается сквозь стол.
    ///
    /// Префаб: корень (Candle + Weapon) → Body (меш свечи + дочерний огонёк).
    /// Пивот Body — у основания свечи. Столешница должна быть толще sinkDepth, иначе свеча вылезет снизу.
    /// </summary>
    [RequireComponent(typeof(Weapon))]
    public class Candle : MonoBehaviour
    {
        [Header("Burn visual")]
        [SerializeField] private Transform body;
        [Tooltip("На сколько (в локальных единицах) тело опускается к концу горения. Обычно = высота свечи.")]
        [SerializeField] private float sinkDepth = 0.3f;
        [Tooltip("X: прогресс горения 0..1, Y: доля погружения 0..1. Линейная по умолчанию.")]
        [SerializeField] private AnimationCurve sinkCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        [Header("Optional")]
        [SerializeField] private Transform flame;
        [SerializeField] private float minFlameScale = 0.3f;
        public UnityEvent onBurnedOut;

        public CandleData Data { get; private set; }
        public TableSlot Slot { get; private set; }
        public float Remaining01 => total > 0f ? Mathf.Clamp01(remaining / total) : 0f;

        private Weapon weapon;
        private float remaining, total;
        private Vector3 bodyStartPos;

        public void Init(CandleData data, TableSlot slot, float lifetimeMult)
        {
            Data = data;
            Slot = slot;
            weapon = GetComponent<Weapon>();
            total = remaining = data.lifetime * lifetimeMult;
            if (body != null) bodyStartPos = body.localPosition;
            weapon.Begin(data.weapon);
        }

        private void Update()
        {
            if (weapon == null || !weapon.IsPlaying) return;   // ждём своего такта

            remaining -= Time.deltaTime;
            float burned = 1f - Remaining01;

            if (body != null)
                body.localPosition = bodyStartPos + Vector3.down * (sinkDepth * sinkCurve.Evaluate(burned));
            if (flame != null)
                flame.localScale = Vector3.one * Mathf.Lerp(minFlameScale, 1f, Remaining01);

            if (remaining <= 0f) BurnOut();
        }

        private void BurnOut()
        {
            onBurnedOut?.Invoke();
            weapon.End();
            Slot?.Clear();
            Destroy(gameObject);
        }
    }
}