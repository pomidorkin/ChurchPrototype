using UnityEngine;
using UnityEngine.UI;

namespace HolyTD
{
    /// <summary>
    /// Выводит название, описание и цену товара на переднем слоте (свеча или баф) и название режима.
    /// Использует UnityEngine.UI.Text; для TextMeshPro замени тип полей на TMP_Text.
    /// </summary>
    public class VendingDisplay : MonoBehaviour
    {
        [SerializeField] private VendingMachine machine;
        [SerializeField] private Text nameText;
        [SerializeField] private Text descriptionText;
        [SerializeField] private Text costText;
        [Tooltip("Необязательно: подпись текущего режима.")]
        [SerializeField] private Text modeText;
        [SerializeField] private string candlesLabel = "Свечи";
        [SerializeField] private string buffsLabel = "Усиления";
        [SerializeField] private string costFormat = "{0} воды";
        [Tooltip("Необязательно: объект, который включается, когда товар на переднем слоте раскуплен (Sold out).")]
        [SerializeField] private GameObject soldOutIndicator;
        [Tooltip("Очищать тексты, пока барабан крутится или переключается режим.")]
        [SerializeField] private bool clearWhileBusy = true;

        private IVendingItem current;
        private GameRun run;

        private void Start()
        {
            machine.FrontItemChanged += OnFrontChanged;
            machine.SpinStarted += OnSpinStarted;
            machine.ModeSwitchStarted += OnModeSwitchStarted;
            machine.ModeChanged += UpdateModeLabel;
            machine.InteractableChanged += RefreshSoldOut;

            run = GameRun.Current;
            if (run != null)
            {
                run.ClassApplied += HookStats;
                if (run.Class != null) HookStats();
            }
            UpdateModeLabel(machine.Mode);
            OnFrontChanged(machine.FrontItem);
        }

        private void OnDestroy()
        {
            if (machine != null)
            {
                machine.FrontItemChanged -= OnFrontChanged;
                machine.SpinStarted -= OnSpinStarted;
                machine.ModeSwitchStarted -= OnModeSwitchStarted;
                machine.ModeChanged -= UpdateModeLabel;
                machine.InteractableChanged -= RefreshSoldOut;
            }
            if (run != null)
            {
                run.ClassApplied -= HookStats;
                if (run.Stats != null) run.Stats.Changed -= RefreshCost;
            }
        }

        // Цена свечей зависит от статов (CandleCostMult) — обновляем при их изменении
        private void HookStats()
        {
            run.Stats.Changed -= RefreshCost;
            run.Stats.Changed += RefreshCost;
        }

        private void OnSpinStarted(int dir) { if (clearWhileBusy) Show(null); }

        private void OnModeSwitchStarted(VendingMode m)
        {
            UpdateModeLabel(m);
            if (clearWhileBusy) Show(null);
        }

        private void UpdateModeLabel(VendingMode m)
        {
            if (modeText != null) modeText.text = m == VendingMode.Candles ? candlesLabel : buffsLabel;
        }

        private void OnFrontChanged(IVendingItem item)
        {
            current = item;
            Show(item);
        }

        private void RefreshCost()
        {
            if (current != null && !machine.IsBusy) Show(current);
        }

        private void RefreshSoldOut()
        {
            if (soldOutIndicator != null)
                soldOutIndicator.SetActive(!machine.IsBusy && machine.IsFrontSoldOut);
        }

        private void Show(IVendingItem item)
        {
            RefreshSoldOut();
            if (nameText != null) nameText.text = item != null ? item.DisplayName : "";
            if (descriptionText != null) descriptionText.text = item != null ? item.Description : "";
            if (costText != null) costText.text = item != null ? string.Format(costFormat, machine.CostOf(item)) : "";
        }
    }
}