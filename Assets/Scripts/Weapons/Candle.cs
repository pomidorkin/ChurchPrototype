using UnityEngine;
using UnityEngine.Events;

namespace HolyTD
{
    /// <summary>
    /// Свеча = счётчик жизни своего оружия. Горит CandleData.lifetime * CandleLifetimeMult секунд, считая с момента,
    /// когда дорожка оружия реально заиграла. Прогорела → оружие деактивируется и исчезает, слот освобождается.
    /// Визуально "прогорает": тело опускается сквозь стол.
    ///
    /// Префаб: корень (Candle) → Body (меш свечи) → огонёк. Пивот Body — у основания.
    /// Столешница должна быть толще sinkDepth, иначе свеча вылезет снизу.
    /// </summary>
    public class Candle : MonoBehaviour
    {
        [Header("Burn visual")]
        [SerializeField] private Transform body;
        [Tooltip("На сколько (в локальных единицах) тело опускается к концу горения. Обычно = высота свечи.")]
        [SerializeField] private float sinkDepth = 0.3f;
        [Tooltip("X: прогресс горения 0..1, Y: доля погружения 0..1.")]
        [SerializeField] private AnimationCurve sinkCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        [Header("Optional")]
        [SerializeField] private Transform flame;
        [SerializeField] private float minFlameScale = 0.3f;
        public UnityEvent onBurnedOut;

        public CandleData Data { get; private set; }
        public TableSlot Slot { get; private set; }
        public Weapon Weapon { get; private set; }
        public float Remaining01 => total > 0f ? Mathf.Clamp01(remaining / total) : 0f;

        private float remaining, total;
        private Vector3 bodyStartPos;

        public void Init(CandleData data, TableSlot slot, float lifetimeMult, Weapon weapon)
        {
            Data = data;
            Slot = slot;
            Weapon = weapon;
            total = remaining = data.lifetime * lifetimeMult;
            if (body != null) bodyStartPos = body.localPosition;
        }

        private void Update()
        {
            if (Data == null) return;
            if (Weapon == null) { BurnOut(); return; }        // оружие пропало — свеча тоже не нужна
            if (!Weapon.IsPlaying) return;                    // ждём, пока заиграет дорожка оружия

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
            if (Weapon != null) Weapon.Deactivate();
            if (Slot != null) Slot.Clear();
            Destroy(gameObject);
        }
    }
}