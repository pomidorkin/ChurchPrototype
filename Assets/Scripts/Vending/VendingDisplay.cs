using UnityEngine;
using UnityEngine.UI;

namespace HolyTD
{
    /// <summary>
    /// Выводит название, описание и цену свечи, стоящей на переднем слоте барабана.
    /// Использует UnityEngine.UI.Text; для TextMeshPro замени тип полей на TMP_Text.
    /// </summary>
    public class VendingDisplay : MonoBehaviour
    {
        [SerializeField] private VendingMachine machine;
        [SerializeField] private Text nameText;
        [SerializeField] private Text descriptionText;
        [SerializeField] private Text costText;
        [Tooltip("Необязательно: объект, который включается, когда свеча на переднем слоте раскуплена (Sold out).")]
        [SerializeField] private GameObject soldOutIndicator;
        [SerializeField] private string costFormat = "{0} воды";
        [Tooltip("Очищать тексты, пока барабан крутится.")]
        [SerializeField] private bool clearWhileSpinning = true;

        private CandleData current;
        private GameRun run;

        private void Start()
        {
            machine.FrontCandleChanged += OnFrontChanged;
            machine.SpinStarted += OnSpinStarted;
            machine.InteractableChanged += RefreshSoldOut;

            run = GameRun.Current;
            if (run != null)
            {
                run.ClassApplied += HookStats;
                if (run.Class != null) HookStats();
            }
            OnFrontChanged(machine.FrontCandle);
        }

        private void OnDestroy()
        {
            if (machine != null) { machine.FrontCandleChanged -= OnFrontChanged; machine.SpinStarted -= OnSpinStarted; machine.InteractableChanged -= RefreshSoldOut; }
            if (run != null)
            {
                run.ClassApplied -= HookStats;
                if (run.Stats != null) run.Stats.Changed -= RefreshCost;
            }
        }

        // Цена зависит от статов (CandleCostMult) — обновляем при их изменении
        private void HookStats()
        {
            run.Stats.Changed -= RefreshCost;
            run.Stats.Changed += RefreshCost;
        }

        private void OnSpinStarted()
        {
            if (clearWhileSpinning) Show(null);
        }

        private void OnFrontChanged(CandleData c)
        {
            current = c;
            Show(c);
        }

        private void RefreshCost()
        {
            if (current != null && !machine.IsSpinning) Show(current);
        }

        private void RefreshSoldOut()
        {
            if (soldOutIndicator != null)
                soldOutIndicator.SetActive(!machine.IsSpinning && machine.IsFrontSoldOut);
        }

        private void Show(CandleData c)
        {
            RefreshSoldOut();
            if (nameText != null) nameText.text = c != null ? c.displayName : "";
            if (descriptionText != null) descriptionText.text = c != null ? c.description : "";
            if (costText != null) costText.text = c != null ? string.Format(costFormat, machine.CostOf(c)) : "";
        }
    }
}