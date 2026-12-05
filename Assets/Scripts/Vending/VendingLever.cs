using UnityEngine;
using UnityEngine.Events;

namespace HolyTD
{
    /// <summary>
    /// Ручка "однорукого бандита": отклоняется на заданный угол по локальной оси и возвращается.
    /// По умолчанию дёргается при каждом повороте барабана (VendingMachine.SpinStarted);
    /// при желании — ещё и при покупке (Pull On Purchase).
    /// Можно вызвать Pull() из чего угодно (кнопка, UnityEvent, Animation Event).
    /// </summary>
    public class VendingLever : MonoBehaviour
    {
        [SerializeField] private VendingMachine machine;
        [SerializeField] private bool pullOnSpin = true;
        [SerializeField] private bool pullOnPurchase = false;

        [Header("Lever")]
        [SerializeField] private Transform lever;
        [Tooltip("Локальная ось качания. Для X: (1,0,0).")]
        [SerializeField] private Vector3 axis = Vector3.right;
        [SerializeField] private float angle = 30f;
        [Tooltip("Включи, если ручка отклоняется не в ту сторону.")]
        [SerializeField] private bool invert;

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
        private bool busy;

        private void Awake()
        {
            if (lever == null) { Debug.LogError("[VendingLever] Назначь Lever.", this); return; }
            baseRotation = lever.localRotation;
        }

        private void OnEnable()
        {
            if (machine == null) return;
            machine.SpinStarted += OnSpinStarted;
            machine.Purchased += OnPurchased;
        }

        private void OnDisable()
        {
            if (machine == null) return;
            machine.SpinStarted -= OnSpinStarted;
            machine.Purchased -= OnPurchased;
        }

        private void OnSpinStarted() { if (pullOnSpin) Pull(); }
        private void OnPurchased(CandleData _) { if (pullOnPurchase) Pull(); }

        public void Pull()
        {
            if (lever == null) return;

            // Если ручка ещё в движении — сбрасываем и начинаем заново
            if (busy) { iTween.Stop(lever.gameObject); lever.localRotation = baseRotation; }
            busy = true;

            iTween.RotateAdd(lever.gameObject, iTween.Hash(
                "amount", axis.normalized * (angle * Sign),
                "space", Space.Self,
                "time", pullTime,
                "easetype", pullEase,
                "oncomplete", nameof(OnPullDone),
                "oncompletetarget", gameObject));
        }

        private float Sign => invert ? -1f : 1f;

        private void OnPullDone()
        {
            onPulled?.Invoke();
            iTween.RotateAdd(lever.gameObject, iTween.Hash(
                "amount", axis.normalized * (-angle * Sign),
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