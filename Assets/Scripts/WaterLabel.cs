using UnityEngine;
using UnityEngine.UI;

namespace HolyTD
{
    /// <summary>MVP: показывает количество святой воды. Повесь на UI → Legacy → Text.</summary>
    [RequireComponent(typeof(Text))]
    public class WaterLabel : MonoBehaviour
    {
        private Text label;
        private void Awake() => label = GetComponent<Text>();

        private void Update()
        {
            var run = GameRun.Current;
            if (run != null && run.Water != null) label.text = "Святая вода: " + run.Water.Amount;
        }
    }
}