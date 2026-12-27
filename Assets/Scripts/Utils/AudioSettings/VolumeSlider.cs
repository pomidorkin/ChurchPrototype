using UnityEngine;
using UnityEngine.UI;

namespace HolyTD
{
    /// <summary>
    /// Повесь на Slider в настройках и выбери канал: Master / Music / Sfx / Ambient.
    /// Значение подтягивается из сохранения и записывается обратно при перетаскивании.
    /// </summary>
    [RequireComponent(typeof(Slider))]
    public class VolumeSlider : MonoBehaviour
    {
        [SerializeField] private AudioChannel channel = AudioChannel.Music;
        private Slider slider;

        private void Awake()
        {
            slider = GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
        }

        private void OnEnable()
        {
            slider.SetValueWithoutNotify(GameAudio.GetVolume(channel));
            slider.onValueChanged.AddListener(OnChanged);
        }

        private void OnDisable() => slider.onValueChanged.RemoveListener(OnChanged);

        private void OnChanged(float v) => GameAudio.SetVolume(channel, v);
    }
}