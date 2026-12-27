using UnityEngine;
using UnityEngine.UI;

namespace HolyTD
{
    /// <summary>Показывает баланс мета-валюты (монеты). Работает и в раунде, и в меню.</summary>
    [RequireComponent(typeof(Text))]
    public class CoinsLabel : MonoBehaviour
    {
        [SerializeField] private string format = "Монеты: {0:0.0}";
        private Text label;

        private void Awake() => label = GetComponent<Text>();

        private void OnEnable()
        {
            PlayerProfile.CoinsChanged += OnChanged;
            OnChanged(PlayerProfile.Coins);
        }

        private void OnDisable() => PlayerProfile.CoinsChanged -= OnChanged;

        private void OnChanged(float coins) => label.text = string.Format(format, coins);
    }
}