using System;
using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>Настройки нимба-визуализатора. Своё у каждого класса (под конкретную икону).</summary>
    [Serializable]
    public class HaloSettings
    {
        [Range(10f, 360f)] public float arcDegrees = 270f;
        [Tooltip("Направление середины дуги: 90 = вверх, 0 = вправо, -90 = вниз. Разрыв кольца окажется напротив.")]
        [Range(-180f, 180f)] public float centerAngle = 90f;
        [Tooltip("Центр нимба относительно центра иконы (px). Подвинь на голову.")]
        public Vector2 centerOffset = new Vector2(0f, 120f);
        [Tooltip("Наклон нимба вокруг его центра (градусы). Z — поворот в плоскости картинки (голова наклонена); " +
                 "X/Y — наклон от зрителя (для 3D-рамки). В UI-версии работает только Z.")]
        public Vector3 rotationEuler = Vector3.zero;
        public float radius = 110f;
        [Range(8, 128)] public int barCount = 48;
        public float barWidth = 6f;
        public float minLength = 4f;
        public float maxLength = 55f;
        [Tooltip("Басы по центру дуги, высокие к краям (симметрично).")]
        public bool mirror = true;
        public Color colorLow = new Color(1f, 0.85f, 0.4f, 0.6f);
        public Color colorHigh = new Color(1f, 1f, 0.9f, 1f);
    }

    /// <summary>
    /// Игровой класс (Св. Николай, Дева Мария, Св. Христофор...).
    /// Всё, что отличает класс — данные здесь. Новый класс = новый ассет, без кода.
    /// </summary>
    [CreateAssetMenu(menuName = "HolyTD/Class")]
    public class ClassData : ScriptableObject
    {
        [Header("Identity")]
        public string id = "nicholas";
        public string displayName = "Святой Николай";
        [TextArea] public string description;
        public Sprite icon;
        [Tooltip("Материал с картинкой класса для рамки в 3D-сцене (см. ClassIconFrame).")]
        public Material portraitMaterial;

        [Header("Unlock (покупка за монеты в меню)")]
        [Tooltip("true = доступен сразу. Сними галочку у классов, которые надо купить.")]
        public bool startsUnlocked = true;
        public float unlockCost = 5f;

        [Header("Music (общие часы класса)")]
        public float bpm = 100f;
        public int beatsPerBar = 4;
        [Tooltip("Длина мастер-петли в тактах. Join policy считается от неё.")]
        public int barsPerLoop = 4;
        [Tooltip("Информационно: тональность, например 'C minor'.")]
        public string musicKey = "C minor";
        [Tooltip("Дорожка и таймстемпы биения Библии по помпе.")]
        public BeatMapData bibleBeat;
        public AudioClip ambientClip;
        [Range(0f, 1f)] public float ambientVolume = 0.4f;

        [Header("Economy / Stats")]
        public int startWater = 50;
        [Tooltip("Переопределения базовых значений. Не указанные берутся из StatSheet.DefaultFor.")]
        public List<BaseStat> baseStats = new List<BaseStat>();

        [Header("Candles (весь набор оружия класса известен заранее)")]
        public List<CandleData> candles = new List<CandleData>();

        [Header("Perks / Upgrades")]
        public List<PerkData> startingPerks = new List<PerkData>();
        public List<UpgradeData> upgrades = new List<UpgradeData>();

        [Header("Halo Visualizer")]
        public HaloSettings halo = new HaloSettings();

#if UNITY_EDITOR
        private void OnValidate()
        {
            HaloVisualizer.NotifyClassChanged(this);

            // Предупреждаем, если BPM у BeatMapData не совпадает с классом (поле bpm у BeatMapData — editor-only)
            if (bibleBeat != null && Mathf.Abs(bibleBeat.bpm - bpm) > 0.01f)
                Debug.LogWarning($"[ClassData:{name}] bibleBeat.bpm ({bibleBeat.bpm}) != class bpm ({bpm})", this);
            foreach (var c in candles)
            {
                if (c == null || c.weapon == null || c.weapon.beatMap == null) continue;
                if (Mathf.Abs(c.weapon.beatMap.bpm - bpm) > 0.01f)
                    Debug.LogWarning($"[ClassData:{name}] '{c.name}' beatMap.bpm = {c.weapon.beatMap.bpm}, а у класса {bpm}", this);
            }
        }
#endif
    }
}