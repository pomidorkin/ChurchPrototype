using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HolyTD
{
    /// <summary>
    /// MVP-панель свечей: по кнопке на каждую доступную свечу (CandleSource.Available).
    /// Клик = купить и поставить в первый свободный слот стола.
    /// </summary>
    public class CandleBar : MonoBehaviour
    {
        [SerializeField] private Table table;
        [SerializeField] private CandleSource source;
        [SerializeField] private Button buttonPrefab;   // кнопка с дочерним Legacy Text
        [SerializeField] private Transform container;

        private readonly List<(Button btn, CandleData data)> items = new List<(Button, CandleData)>();

        private void Start()
        {
            source.Changed += Rebuild;
            var run = GameRun.Current;
            if (run == null) return;
            run.ClassApplied += Rebuild;
            if (run.Class != null) Rebuild();   // класс мог быть применён раньше нашей подписки
        }

        private void OnDestroy()
        {
            if (source != null) source.Changed -= Rebuild;
            if (GameRun.Current != null) GameRun.Current.ClassApplied -= Rebuild;
        }

        private void Rebuild()
        {
            foreach (var it in items) if (it.btn != null) Destroy(it.btn.gameObject);
            items.Clear();

            foreach (var data in source.Available)
            {
                var d = data;
                var btn = Instantiate(buttonPrefab, container);
                btn.gameObject.SetActive(true);
                var txt = btn.GetComponentInChildren<Text>();
                if (txt != null) txt.text = $"{d.displayName}\n{table.CostOf(d)} воды";
                btn.onClick.AddListener(() => table.TryPlace(d, table.FirstFreeSlot()));
                items.Add((btn, d));
            }
        }

        private void Update()
        {
            var run = GameRun.Current;
            if (run == null || run.Water == null) return;
            bool hasSlot = table.FirstFreeSlot() != null;
            foreach (var it in items)
                if (it.btn != null) it.btn.interactable = hasSlot && run.Water.CanAfford(table.CostOf(it.data));
        }
    }
}