using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace HolyTD
{
    public enum PurchaseFailReason { NoFreeSlot, NotEnoughWater, SoldOut }

    /// <summary>
    /// Вендинг-автомат со свечами: барабан с 4 сторонами.
    ///
    /// Физические слоты (якоря) нумеруются от начального положения: 0 = лево, 1 = перед, 2 = право, 3 = зад.
    /// Состояние описывают два числа:
    ///   frontSlot   — какой физический слот сейчас спереди;
    ///   frontCandle — индекс свечи (в кольце свечей класса), лежащей в переднем слоте.
    /// Перед каждым поворотом в ЗАДНИЙ слот (он невидим) кладётся свеча, которая приедет на сторону поворота:
    ///   вправо → frontCandle + 2,  влево → frontCandle - 2  (по модулю числа свечей).
    ///
    /// Если свеча уже горит на столе (Table.uniqueCandles), её слот показывает табличку "Sold out"
    /// вместо модели; описание и название остаются. Когда свеча догорает, модель возвращается.
    /// Работает поверх ShopCandleSource (берёт все свечи класса из source.Available).
    /// </summary>
    public class VendingMachine : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private CandleSource source;     // ShopCandleSource
        [SerializeField] private Table table;             // куда ставится купленная свеча

        [Header("Barrel")]
        [SerializeField] private Transform barrel;
        [Tooltip("Якоря слотов в порядке: 1 = лево, 2 = перед, 3 = право, 4 = зад (в начальном положении). Дети Barrel.")]
        [SerializeField] private Transform[] slotAnchors = new Transform[4];
        [Tooltip("Префаб таблички 'Sold out' — показывается вместо свечи, пока она горит на столе.")]
        [SerializeField] private GameObject soldOutPrefab;
        [Tooltip("Локальная ось вращения барабана: (0,1,0), (1,0,0) или (0,0,1) (допустимы и отрицательные).")]
        [SerializeField] private Vector3 rotationAxis = Vector3.up;
        [Tooltip("Включи, если кнопка 'вправо' крутит барабан не по часовой стрелке (вид сверху).")]
        [SerializeField] private bool invertRotation;
        [SerializeField] private float rotateTime = 0.5f;
        [SerializeField] private iTween.EaseType ease = iTween.EaseType.easeInOutCubic;

        [Header("Buttons (необязательно: можно звать RotateLeft/RotateRight/BuyFront из своих кнопок)")]
        [SerializeField] private Button leftButton;
        [SerializeField] private Button buyButton;
        [SerializeField] private Button rightButton;

        [Header("Hooks (звуки и т.п.)")]
        public UnityEvent onSpinStart;
        public UnityEvent onSpinEnd;

        public event Action<CandleData> FrontCandleChanged;   // после остановки; null если свечей нет
        public event Action SpinStarted;
        public event Action<CandleData> Purchased;
        public event Action<PurchaseFailReason> PurchaseFailed;
        public event Action InteractableChanged;              // перечитай CanRotate / CanBuy / IsFrontSoldOut

        private readonly List<CandleData> candles = new List<CandleData>();
        private readonly CandleData[] slotCandle = new CandleData[4];
        private readonly GameObject[] spawned = new GameObject[4];
        private readonly bool[] shownSoldOut = new bool[4];

        private int frontSlot = 1;
        private int frontCandle;
        private int spinSteps;
        private bool isRotating;
        private Quaternion baseRotation;

        public bool IsSpinning => isRotating;
        public bool CanRotate => !isRotating && candles.Count > 1;
        public CandleData FrontCandle => slotCandle[frontSlot];
        public bool IsFrontSoldOut => FrontCandle != null && IsSoldOut(FrontCandle);
        public bool CanBuy => !isRotating && FrontCandle != null && !IsFrontSoldOut;
        public int CostOf(CandleData c) => table.CostOf(c);

        private bool IsSoldOut(CandleData c) => table != null && !table.IsAvailable(c);

        // ── Lifecycle ────────────────────────────────────────────────────────────

        private void Awake()
        {
            if (barrel == null || slotAnchors == null || slotAnchors.Length != 4)
                Debug.LogError("[VendingMachine] Назначь Barrel и ровно 4 якоря слотов.", this);
            else
                baseRotation = barrel.localRotation;

            if (leftButton != null) leftButton.onClick.AddListener(RotateLeft);
            if (rightButton != null) rightButton.onClick.AddListener(RotateRight);
            if (buyButton != null) buyButton.onClick.AddListener(BuyFront);
        }

        private void Start()
        {
            if (source != null) source.Changed += Rebuild;
            if (table != null) table.AvailabilityChanged += OnAvailabilityChanged;
            var run = GameRun.Current;
            if (run != null && run.Class != null) Rebuild();   // класс мог быть применён раньше нашей подписки
        }

        private void OnDestroy()
        {
            if (source != null) source.Changed -= Rebuild;
            if (table != null) table.AvailabilityChanged -= OnAvailabilityChanged;
            if (leftButton != null) leftButton.onClick.RemoveListener(RotateLeft);
            if (rightButton != null) rightButton.onClick.RemoveListener(RotateRight);
            if (buyButton != null) buyButton.onClick.RemoveListener(BuyFront);
        }

        // ── Setup ────────────────────────────────────────────────────────────────

        private void Rebuild()
        {
            if (barrel == null) return;
            iTween.Stop(barrel.gameObject);
            isRotating = false;
            spinSteps = 0;
            barrel.localRotation = baseRotation;

            candles.Clear();
            if (source != null) candles.AddRange(source.Available);
            for (int s = 0; s < 4; s++) SetSlot(s, null);

            frontSlot = 1;
            int n = candles.Count;
            if (n > 0)
            {
                frontCandle = n > 1 ? 1 : 0;                 // спереди — вторая свеча (слот 2)
                SetSlot(0, candles[Mod(frontCandle - 1, n)]); // слот 1 = первая
                SetSlot(1, candles[frontCandle]);             // слот 2 = вторая
                SetSlot(2, candles[Mod(frontCandle + 1, n)]); // слот 3 = третья
                // слот 4 (задний) пустой
            }

            RefreshButtons();
            FrontCandleChanged?.Invoke(FrontCandle);
        }

        // Свеча появилась на столе или догорела: обновляем таблички и кнопку
        private void OnAvailabilityChanged()
        {
            for (int s = 0; s < 4; s++) UpdateSlotVisual(s, false);
            RefreshButtons();
        }

        // ── Public API (для кнопок) ──────────────────────────────────────────────

        public void RotateLeft() => Spin(-1);   // против часовой стрелки
        public void RotateRight() => Spin(+1);   // по часовой стрелке

        public void BuyFront()
        {
            if (isRotating) return;
            var candle = FrontCandle;
            var run = GameRun.Current;
            if (candle == null || run == null) return;

            if (IsSoldOut(candle)) { PurchaseFailed?.Invoke(PurchaseFailReason.SoldOut); return; }
            var slot = table.FirstFreeSlot();
            if (slot == null) { PurchaseFailed?.Invoke(PurchaseFailReason.NoFreeSlot); return; }
            if (!run.Water.CanAfford(table.CostOf(candle))) { PurchaseFailed?.Invoke(PurchaseFailReason.NotEnoughWater); return; }

            if (table.TryPlace(candle, slot)) Purchased?.Invoke(candle);
        }

        // ── Spin ─────────────────────────────────────────────────────────────────

        private void Spin(int dir)
        {
            if (!CanRotate) return;
            int n = candles.Count;

            // 1. Невидимый задний слот получает свечу, которая сейчас приедет на сторону поворота
            int backSlot = Mod(frontSlot + 2, 4);
            SetSlot(backSlot, candles[Mod(frontCandle + 2 * dir, n)]);

            // 2. Новое состояние: передним станет соседний слот
            frontSlot = Mod(frontSlot + dir, 4);
            frontCandle = Mod(frontCandle + dir, n);
            spinSteps = Mod(spinSteps + dir, 4);

            // 3. Крутим
            isRotating = true;
            RefreshButtons();
            SpinStarted?.Invoke();
            onSpinStart?.Invoke();

            float sign = invertRotation ? -1f : 1f;
            Vector3 amount = rotationAxis.normalized * (90f * dir * sign);
            iTween.RotateAdd(barrel.gameObject, iTween.Hash(
                "amount", amount,
                "space", Space.Self,
                "time", rotateTime,
                "easetype", ease,
                "oncomplete", nameof(OnSpinComplete),
                "oncompletetarget", gameObject));
        }

        // Вызывается iTween через SendMessage по окончании поворота
        private void OnSpinComplete()
        {
            // Снап в точный угол — убирает накопление погрешности твина
            float sign = invertRotation ? -1f : 1f;
            barrel.localRotation = baseRotation * Quaternion.AngleAxis(spinSteps * 90f * sign, rotationAxis.normalized);

            isRotating = false;
            RefreshButtons();
            onSpinEnd?.Invoke();
            FrontCandleChanged?.Invoke(FrontCandle);
        }

        // ── Helpers ──────────────────────────────────────────────────────────────

        private void RefreshButtons()
        {
            if (leftButton != null) leftButton.interactable = CanRotate;
            if (rightButton != null) rightButton.interactable = CanRotate;
            if (buyButton != null) buyButton.interactable = CanBuy;
            InteractableChanged?.Invoke();
        }

        private void SetSlot(int s, CandleData c)
        {
            slotCandle[s] = c;
            UpdateSlotVisual(s, true);
        }

        /// <summary>Модель свечи или табличка "Sold out". Пересоздаёт объект, только если что-то поменялось.</summary>
        private void UpdateSlotVisual(int s, bool force)
        {
            var c = slotCandle[s];
            bool soldOut = c != null && IsSoldOut(c);

            if (!force && spawned[s] != null && shownSoldOut[s] == soldOut) return;
            if (!force && spawned[s] == null && c == null) return;

            if (spawned[s] != null) { Destroy(spawned[s]); spawned[s] = null; }
            shownSoldOut[s] = soldOut;

            GameObject prefab = c == null ? null : (soldOut ? soldOutPrefab : c.vendingPreview);
            if (prefab == null || slotAnchors[s] == null) return;

            var go = Instantiate(prefab, slotAnchors[s]);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            spawned[s] = go;
        }

        private static int Mod(int a, int n) => ((a % n) + n) % n;
    }
}