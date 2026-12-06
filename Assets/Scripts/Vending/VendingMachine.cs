using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace HolyTD
{
    public enum VendingMode { Candles = 0, Buffs = 1 }

    /// <summary>
    /// Один набор слотов автомата (свечи или бафы): родитель, 4 якоря, бэкенд-товары и состояние кольца.
    /// </summary>
    [Serializable]
    public class VendingShelf
    {
        [Tooltip("Пустой родитель 4 якорей этого набора. Он уезжает вверх / спускается вниз при смене режима.")]
        public Transform root;
        [Tooltip("Якоря слотов: 1 = лево, 2 = перед, 3 = право, 4 = зад (в начальном положении барабана).")]
        public Transform[] anchors = new Transform[4];
        [Tooltip("Что продаёт этот набор и как проходит покупка.")]
        public VendingBackend backend;

        // runtime
        [NonSerialized] public List<IVendingItem> entries;
        [NonSerialized] public int frontIndex;                 // индекс товара в кольце, стоящего на переднем слоте
        [NonSerialized] public IVendingItem[] slotItem;
        [NonSerialized] public GameObject[] spawned;
        [NonSerialized] public bool[] shownSoldOut;
        [NonSerialized] public Vector3 shownPos, hiddenPos;
        [NonSerialized] public Action onItems, onAvailability;

        public void InitRuntime()
        {
            entries = new List<IVendingItem>();
            slotItem = new IVendingItem[4];
            spawned = new GameObject[4];
            shownSoldOut = new bool[4];
        }

        public IVendingItem FrontItem => entries != null && entries.Count > 0 ? entries[frontIndex] : null;
    }

    /// <summary>
    /// Вендинг-автомат: барабан с 4 сторонами и два набора слотов (свечи / бафы), между которыми переключает кнопка режима.
    ///
    /// Барабан один и крутится целиком, поэтому физический передний слот (frontSlot) общий для обоих наборов.
    /// У каждого набора своё кольцо товаров (frontIndex). При смене режима входящий набор пересобирается
    /// относительно текущего положения барабана, пока он спрятан сверху.
    ///
    /// Перед каждым поворотом в ЗАДНИЙ слот активного набора кладётся товар, который приедет на сторону поворота:
    ///   вправо → frontIndex + 2,  влево → frontIndex - 2  (по модулю числа товаров).
    /// </summary>
    public class VendingMachine : MonoBehaviour
    {
        [Header("Barrel")]
        [SerializeField] private Transform barrel;
        [Tooltip("Локальная ось вращения барабана: (0,1,0), (1,0,0) или (0,0,1) (допустимы и отрицательные).")]
        [SerializeField] private Vector3 rotationAxis = Vector3.up;
        [Tooltip("Включи, если кнопка 'вправо' крутит барабан не по часовой стрелке (вид сверху).")]
        [SerializeField] private bool invertRotation;
        [SerializeField] private float rotateTime = 0.5f;
        [SerializeField] private iTween.EaseType ease = iTween.EaseType.easeInOutCubic;
        [Tooltip("Префаб таблички 'Sold out' — вместо товара, который уже куплен.")]
        [SerializeField] private GameObject soldOutPrefab;

        [Header("Shelves (наборы слотов)")]
        [SerializeField] private VendingShelf candleShelf = new VendingShelf();
        [SerializeField] private VendingShelf buffShelf = new VendingShelf();
        [Tooltip("Локальное смещение родителя набора, когда он спрятан (по умолчанию вверх).")]
        [SerializeField] private Vector3 hideOffset = new Vector3(0f, 1f, 0f);
        [SerializeField] private float switchTime = 0.6f;
        [SerializeField] private iTween.EaseType switchEase = iTween.EaseType.easeInOutCubic;
        [Tooltip("Выключать объект спрятанного набора (экономит отрисовку). Если выключить галочку, он просто стоит наверху за крышкой.")]
        [SerializeField] private bool deactivateHiddenShelf = true;

        [Header("Buttons (необязательно: можно звать методы из своих кнопок)")]
        [SerializeField] private Button leftButton;
        [SerializeField] private Button buyButton;
        [SerializeField] private Button rightButton;
        [SerializeField] private Button modeButton;

        [Header("Hooks (звуки и т.п.)")]
        public UnityEvent onSpinStart;
        public UnityEvent onSpinEnd;
        public UnityEvent onModeSwitchStart;
        public UnityEvent onModeSwitchEnd;

        public event Action<IVendingItem> FrontItemChanged;   // после остановки; null если товаров нет
        public event Action<int> SpinStarted;                 // +1 = вправо, -1 = влево
        public event Action<VendingMode> ModeSwitchStarted;   // новый режим
        public event Action<VendingMode> ModeChanged;         // режим сменился (после анимации)
        public event Action<IVendingItem> Purchased;
        public event Action<PurchaseFailReason> PurchaseFailed;
        public event Action InteractableChanged;              // перечитай CanRotate / CanBuy / CanSwitchMode / IsFrontSoldOut

        private bool lastCanBuy;
        private VendingMode mode = VendingMode.Candles;
        private int frontSlot = 1;      // общий для обоих наборов
        private int spinSteps;
        private bool busy;
        private Quaternion baseRotation;

        public VendingMode Mode => mode;
        public bool IsBusy => busy;
        private VendingShelf ActiveShelf => mode == VendingMode.Candles ? candleShelf : buffShelf;
        private VendingShelf OtherShelf => mode == VendingMode.Candles ? buffShelf : candleShelf;

        public IVendingItem FrontItem => ActiveShelf.FrontItem;
        public bool IsFrontSoldOut => FrontItem != null && !ActiveShelf.backend.IsAvailable(FrontItem);
        public bool CanRotate => !busy && ActiveShelf.entries != null && ActiveShelf.entries.Count > 1;
        public bool CanAffordFront
        {
            get
            {
                var item = FrontItem;
                var run = GameRun.Current;
                return item != null && run != null && run.Water != null && run.Water.CanAfford(CostOf(item));
            }
        }
        public bool CanBuy => !busy && FrontItem != null && !IsFrontSoldOut && CanAffordFront;
        public bool CanSwitchMode => !busy;
        public int CostOf(IVendingItem item) => ActiveShelf.backend.CostOf(item);

        // ── Lifecycle ────────────────────────────────────────────────────────────

        private void Awake()
        {
            bool ok = barrel != null && Valid(candleShelf) && Valid(buffShelf);
            if (!ok) { Debug.LogError("[VendingMachine] Назначь Barrel, а у обоих наборов — Root, 4 якоря и Backend.", this); enabled = false; return; }

            baseRotation = barrel.localRotation;
            foreach (var sh in new[] { candleShelf, buffShelf })
            {
                sh.InitRuntime();
                sh.shownPos = sh.root.localPosition;
                sh.hiddenPos = sh.shownPos + hideOffset;
            }
            ParkShelves();   // сразу: свечи на месте, бафы уже "уехали" наверх

            if (leftButton != null) leftButton.onClick.AddListener(RotateLeft);
            if (rightButton != null) rightButton.onClick.AddListener(RotateRight);
            if (buyButton != null) buyButton.onClick.AddListener(BuyFront);
            if (modeButton != null) modeButton.onClick.AddListener(SwitchMode);
        }

        // Начальное состояние: активный набор на месте, остальные спрятаны наверху
        private void ParkShelves()
        {
            candleShelf.root.localPosition = candleShelf.shownPos;
            candleShelf.root.gameObject.SetActive(true);
            buffShelf.root.localPosition = buffShelf.hiddenPos;
            buffShelf.root.gameObject.SetActive(!deactivateHiddenShelf);
        }

        private static bool Valid(VendingShelf sh) =>
            sh != null && sh.root != null && sh.backend != null && sh.anchors != null && sh.anchors.Length == 4;

        private void Start()
        {
            Hook(candleShelf);
            Hook(buffShelf);

            iTween.Stop(barrel.gameObject);
            barrel.localRotation = baseRotation;
            frontSlot = 1;
            spinSteps = 0;
            mode = VendingMode.Candles;

            ResetShelf(candleShelf);
            ResetShelf(buffShelf);

            RefreshButtons();
            FrontItemChanged?.Invoke(FrontItem);
            ModeChanged?.Invoke(mode);
        }

        private void OnDestroy()
        {
            Unhook(candleShelf);
            Unhook(buffShelf);
            if (leftButton != null) leftButton.onClick.RemoveListener(RotateLeft);
            if (rightButton != null) rightButton.onClick.RemoveListener(RotateRight);
            if (buyButton != null) buyButton.onClick.RemoveListener(BuyFront);
            if (modeButton != null) modeButton.onClick.RemoveListener(SwitchMode);
        }

        private void Hook(VendingShelf sh)
        {
            sh.onItems = () => OnItemsChanged(sh);
            sh.onAvailability = () => OnAvailabilityChanged(sh);
            sh.backend.ItemsChanged += sh.onItems;
            sh.backend.AvailabilityChanged += sh.onAvailability;
        }

        private void Unhook(VendingShelf sh)
        {
            if (sh == null || sh.backend == null) return;
            sh.backend.ItemsChanged -= sh.onItems;
            sh.backend.AvailabilityChanged -= sh.onAvailability;
        }

        // Воды становится больше (удар Библии) или меньше (покупка) — кнопка "купить" должна следить за этим
        private void Update()
        {
            if (CanBuy != lastCanBuy) RefreshButtons();
        }

        // ── Shelf state ──────────────────────────────────────────────────────────

        /// <summary>Перечитать товары набора; передним становится второй (как в начале игры).</summary>
        private void ResetShelf(VendingShelf sh)
        {
            sh.entries.Clear();
            sh.entries.AddRange(sh.backend.Items);
            sh.frontIndex = sh.entries.Count > 1 ? 1 : 0;

            if (sh == ActiveShelf) SyncShelf(sh);
            else for (int s = 0; s < 4; s++) SetSlot(sh, s, null);
        }

        /// <summary>Расставить товары по слотам относительно текущего положения барабана. Задний слот пустой.</summary>
        private void SyncShelf(VendingShelf sh)
        {
            var desired = new IVendingItem[4];
            int n = sh.entries.Count;
            if (n > 0)
            {
                desired[frontSlot] = sh.entries[sh.frontIndex];
                desired[Mod(frontSlot - 1, 4)] = sh.entries[Mod(sh.frontIndex - 1, n)];
                desired[Mod(frontSlot + 1, 4)] = sh.entries[Mod(sh.frontIndex + 1, n)];
            }
            for (int s = 0; s < 4; s++) SetSlot(sh, s, desired[s]);
        }

        private void OnItemsChanged(VendingShelf sh)
        {
            ResetShelf(sh);
            if (sh == ActiveShelf && !busy)
            {
                RefreshButtons();
                FrontItemChanged?.Invoke(FrontItem);
            }
        }

        // Что-то куплено или освободилось: обновляем таблички и кнопку
        private void OnAvailabilityChanged(VendingShelf sh)
        {
            for (int s = 0; s < 4; s++) UpdateSlotVisual(sh, s, false);
            if (sh == ActiveShelf) RefreshButtons();
        }

        // ── Public API (для кнопок) ──────────────────────────────────────────────

        public void RotateLeft() => Spin(-1);   // против часовой стрелки
        public void RotateRight() => Spin(+1);   // по часовой стрелке

        public void BuyFront()
        {
            if (busy) return;
            var item = FrontItem;
            if (item == null) return;

            var backend = ActiveShelf.backend;
            if (!backend.IsAvailable(item)) { PurchaseFailed?.Invoke(PurchaseFailReason.SoldOut); return; }

            if (backend.TryBuy(item, out var reason)) Purchased?.Invoke(item);
            else PurchaseFailed?.Invoke(reason);
        }

        public void SwitchMode()
        {
            if (!CanSwitchMode) return;

            var outgoing = ActiveShelf;
            mode = mode == VendingMode.Candles ? VendingMode.Buffs : VendingMode.Candles;
            var incoming = ActiveShelf;
            busy = true;

            // Пока набор спрятан сверху, расставляем его товары под текущее положение барабана
            SyncShelf(incoming);
            incoming.root.gameObject.SetActive(true);
            incoming.root.localPosition = incoming.hiddenPos;

            RefreshButtons();
            ModeSwitchStarted?.Invoke(mode);
            onModeSwitchStart?.Invoke();

            MoveShelf(outgoing, outgoing.hiddenPos, false);
            MoveShelf(incoming, incoming.shownPos, true);
        }

        private void MoveShelf(VendingShelf sh, Vector3 target, bool notifyWhenDone)
        {
            iTween.Stop(sh.root.gameObject);
            var args = iTween.Hash(
                "position", target,
                "islocal", true,
                "time", switchTime,
                "easetype", switchEase);
            if (notifyWhenDone)
            {
                args["oncomplete"] = nameof(OnSwitchComplete);
                args["oncompletetarget"] = gameObject;
            }
            iTween.MoveTo(sh.root.gameObject, args);
        }

        // Вызывается iTween через SendMessage, когда входящий набор доехал
        private void OnSwitchComplete()
        {
            var incoming = ActiveShelf;
            var outgoing = OtherShelf;
            incoming.root.localPosition = incoming.shownPos;
            outgoing.root.localPosition = outgoing.hiddenPos;
            if (deactivateHiddenShelf) outgoing.root.gameObject.SetActive(false);

            busy = false;
            RefreshButtons();
            onModeSwitchEnd?.Invoke();
            ModeChanged?.Invoke(mode);
            FrontItemChanged?.Invoke(FrontItem);
        }

        // ── Spin ─────────────────────────────────────────────────────────────────

        private void Spin(int dir)
        {
            if (!CanRotate) return;
            var sh = ActiveShelf;
            int n = sh.entries.Count;

            // 1. Невидимый задний слот получает товар, который сейчас приедет на сторону поворота
            int backSlot = Mod(frontSlot + 2, 4);
            SetSlot(sh, backSlot, sh.entries[Mod(sh.frontIndex + 2 * dir, n)]);

            // 2. Новое состояние: передним станет соседний слот
            frontSlot = Mod(frontSlot + dir, 4);
            sh.frontIndex = Mod(sh.frontIndex + dir, n);
            spinSteps = Mod(spinSteps + dir, 4);

            // 3. Крутим
            busy = true;
            RefreshButtons();
            SpinStarted?.Invoke(dir);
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
            float sign = invertRotation ? -1f : 1f;
            barrel.localRotation = baseRotation * Quaternion.AngleAxis(spinSteps * 90f * sign, rotationAxis.normalized);

            busy = false;
            RefreshButtons();
            onSpinEnd?.Invoke();
            FrontItemChanged?.Invoke(FrontItem);
        }

        // ── Helpers ──────────────────────────────────────────────────────────────

        private void RefreshButtons()
        {
            if (leftButton != null) leftButton.interactable = CanRotate;
            if (rightButton != null) rightButton.interactable = CanRotate;
            lastCanBuy = CanBuy;
            if (buyButton != null) buyButton.interactable = lastCanBuy;
            if (modeButton != null) modeButton.interactable = CanSwitchMode;
            InteractableChanged?.Invoke();
        }

        private void SetSlot(VendingShelf sh, int s, IVendingItem item)
        {
            sh.slotItem[s] = item;
            UpdateSlotVisual(sh, s, true);
        }

        /// <summary>Модель товара или табличка "Sold out". Пересоздаёт объект, только если что-то поменялось.</summary>
        private void UpdateSlotVisual(VendingShelf sh, int s, bool force)
        {
            var item = sh.slotItem[s];
            bool soldOut = item != null && !sh.backend.IsAvailable(item);

            if (!force)
            {
                if (sh.spawned[s] != null && sh.shownSoldOut[s] == soldOut) return;
                if (sh.spawned[s] == null && item == null) return;
            }

            if (sh.spawned[s] != null) { Destroy(sh.spawned[s]); sh.spawned[s] = null; }
            sh.shownSoldOut[s] = soldOut;

            GameObject prefab = item == null ? null : (soldOut ? soldOutPrefab : item.VendingPreview);
            var anchor = sh.anchors[s];
            if (prefab == null || anchor == null) return;

            var go = Instantiate(prefab, anchor);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            sh.spawned[s] = go;
        }

        private void OnDrawGizmosSelected()
        {
            DrawHideGizmo(candleShelf);
            DrawHideGizmo(buffShelf);
        }

        // Жёлтая линия: куда уедет набор при скрытии (Hide Offset в локальных осях родителя)
        private void DrawHideGizmo(VendingShelf sh)
        {
            if (sh == null || sh.root == null) return;
            var parent = sh.root.parent;
            Vector3 shown = Application.isPlaying ? sh.shownPos : sh.root.localPosition;
            Vector3 a = parent != null ? parent.TransformPoint(shown) : shown;
            Vector3 b = parent != null ? parent.TransformPoint(shown + hideOffset) : shown + hideOffset;
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(a, b);
            Gizmos.DrawWireSphere(b, 0.05f);
        }

        private static int Mod(int a, int n) => ((a % n) + n) % n;
    }
}