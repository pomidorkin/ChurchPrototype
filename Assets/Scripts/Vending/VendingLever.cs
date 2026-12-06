using UnityEngine;
using UnityEngine.Events;

namespace HolyTD
{
    /// <summary>
    /// Ручка "однорукого бандита":
    ///   барабан вправо  → наклон по оси Z на +spinAngle (по умолчанию +30);
    ///   барабан влево   → наклон по оси Z на -spinAngle;
    ///   смена режима    → наклон по оси X на +modeAngle (всегда в одну сторону).
    /// После каждого наклона ручка возвращается на место.
    /// Pull(euler) можно вызвать и вручную.
    /// </summary>
    public class VendingLever : MonoBehaviour
    {
        [SerializeField] private VendingMachine machine;
        [SerializeField] private Transform lever;

        [Header("Barrel spin (Z, знак зависит от направления)")]
        [SerializeField] private bool pullOnSpin = true;
        [SerializeField] private Vector3 spinAxis = Vector3.forward;
        [SerializeField] private float spinAngle = 30f;
        [Tooltip("Включи, если при повороте вправо ручка идёт в минус.")]
        [SerializeField] private bool invertSpin;

        [Header("Mode switch (X, всегда в одну сторону)")]
        [SerializeField] private bool pullOnModeSwitch = true;
        [SerializeField] private Vector3 modeAxis = Vector3.right;
        [SerializeField] private float modeAngle = 30f;
        [SerializeField] private bool invertMode;

        [Header("Timing")]
        [SerializeField] private float pullTime = 0.25f;
        [SerializeField] private float holdTime = 0.05f;      // пауза внизу
        [SerializeField] private float returnTime = 0.35f;
        [SerializeField] private iTween.EaseType pullEase = iTween.EaseType.easeOutQuad;
        [SerializeField] private iTween.EaseType returnEase = iTween.EaseType.easeOutBack;

        [Header("Hooks (звуки)")]
        public UnityEvent onPulled;      // в нижней точке (щелчок)
        public UnityEvent onReturned;    // вернулась на место

        private Quaternion baseRotation;
        private Vector3 currentAmount;
        private bool busy;

        private void Awake()
        {
            if (lever == null) { Debug.LogError("[VendingLever] Назначь Lever.", this); return; }
            baseRotation = lever.localRotation;
        }

        private void OnEnable()
        {
            if (machine == null) return;
            machine.SpinStarted += OnSpin;
            machine.ModeSwitchStarted += OnModeSwitch;
        }

        private void OnDisable()
        {
            if (machine == null) return;
            machine.SpinStarted -= OnSpin;
            machine.ModeSwitchStarted -= OnModeSwitch;
        }

        private void OnSpin(int dir)
        {
            if (!pullOnSpin) return;
            float sign = dir * (invertSpin ? -1f : 1f);          // вправо +, влево -
            Pull(spinAxis.normalized * (spinAngle * sign));
        }

        private void OnModeSwitch(VendingMode _)
        {
            if (!pullOnModeSwitch) return;
            Pull(modeAxis.normalized * (modeAngle * (invertMode ? -1f : 1f)));
        }

        /// <summary>Наклонить ручку на заданные эйлеровы углы (локально) и вернуть обратно.</summary>
        public void Pull(Vector3 euler)
        {
            if (lever == null) return;

            // Если ручка ещё в движении — сбрасываем и начинаем заново
            if (busy) { iTween.Stop(lever.gameObject); lever.localRotation = baseRotation; }
            busy = true;
            currentAmount = euler;

            iTween.RotateAdd(lever.gameObject, iTween.Hash(
                "amount", euler,
                "space", Space.Self,
                "time", pullTime,
                "easetype", pullEase,
                "oncomplete", nameof(OnPullDone),
                "oncompletetarget", gameObject));
        }

        private void OnPullDone()
        {
            onPulled?.Invoke();
            iTween.RotateAdd(lever.gameObject, iTween.Hash(
                "amount", -currentAmount,
                "space", Space.Self,
                "delay", holdTime,
                "time", returnTime,
                "easetype", returnEase,
                "oncomplete", nameof(OnReturnDone),
                "oncompletetarget", gameObject));
        }

        private void OnReturnDone()
        {
            lever.localRotation = baseRotation;    // убираем накопленную погрешность
            busy = false;
            onReturned?.Invoke();
        }
    }
}