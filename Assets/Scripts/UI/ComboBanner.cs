using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HolyTD
{
    /// <summary>
    /// Визуал плашки комбо.
    ///   • Постоянное покачивание: пока плашка видна, она плавно качается влево → назад → вправо → назад.
    ///   • На каждое обновление (бит Библии, на котором число изменилось) плашка "выпрыгивает" и твином
    ///     возвращается к нормальному размеру; при переходе на новый уровень — сильнее.
    ///   • Цвет текста: на уровне с галочкой Use Color — цвет уровня; иначе цвет, заданный на самом Text.
    ///
    /// Сборка (HUD): Canvas → Banner (этот компонент + CanvasGroup + компонент Canvas) → Text.
    /// Компонент Canvas на самой плашке делает её вложенным холстом: смена текста перестраивает только его.
    /// Для TextMeshPro замени тип поля label на TMP_Text.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ComboBanner : MonoBehaviour
    {
        [SerializeField] private ComboTracker tracker;
        [SerializeField] private Text label;

        [Header("Pop (при обновлении)")]
        [SerializeField] private float popTime = 0.28f;
        [SerializeField] private iTween.EaseType popEase = iTween.EaseType.easeOutBack;
        [Tooltip("Дополнительное увеличение при переходе на новый уровень.")]
        [SerializeField] private float tierUpExtraScale = 1.25f;
        [Tooltip("С какого размера (доля от нормального) вылетает плашка, когда появляется впервые.")]
        [SerializeField] private float appearStartScale = 0.4f;

        [Header("Wobble (постоянное покачивание)")]
        [Tooltip("Максимальный наклон в каждую сторону, градусов.")]
        [SerializeField] private float wobbleAngle = 5f;
        [Tooltip("Время полного цикла (влево → вправо → обратно), сек.")]
        [SerializeField] private float wobblePeriod = 1.2f;

        [Header("Hide")]
        [SerializeField] private float fadeOutTime = 0.25f;

        private CanvasGroup group;
        private Vector3 baseScale;
        private Color baseColor;
        private Coroutine fade;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            baseScale = transform.localScale;
            if (label != null) baseColor = label.color;   // цвет, заданный на Text, — "обычный"
            group.alpha = 0f;                              // объект остаётся активным, просто невидим
            group.blocksRaycasts = false;
            group.interactable = false;
        }

        private void Start()
        {
            if (tracker == null) { Debug.LogError("[ComboBanner] Назначь Tracker.", this); return; }
            tracker.ComboShown += OnShown;
            tracker.ComboHidden += OnHidden;
        }

        private void OnDestroy()
        {
            if (tracker == null) return;
            tracker.ComboShown -= OnShown;
            tracker.ComboHidden -= OnHidden;
        }

        // Покачивание не использует iTween, поэтому его не прерывает Stop() при обновлении плашки
        private void Update()
        {
            if (group.alpha < 0.01f || wobblePeriod <= 0.01f) return;
            float angle = Mathf.Sin(Time.unscaledTime * (Mathf.PI * 2f / wobblePeriod)) * wobbleAngle;
            transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void OnShown(int combo, int tierIndex, bool tierUp)
        {
            var tier = tracker.GetTier(tierIndex);
            label.text = string.Format(tier.format, combo);
            label.color = tier.useColor ? tier.color : baseColor;

            if (fade != null) { StopCoroutine(fade); fade = null; }
            bool wasHidden = group.alpha < 0.01f;
            group.alpha = 1f;

            // Начинаем с чистого состояния: Stop убирает недоигранные твины размера
            iTween.Stop(gameObject);

            float pop = tier.popScale * (tierUp ? tierUpExtraScale : 1f);
            float startScale = wasHidden ? appearStartScale : pop;
            transform.localScale = baseScale * startScale;
            iTween.ScaleTo(gameObject, iTween.Hash(
                "scale", baseScale,
                "time", popTime,
                "easetype", popEase));
        }

        private void OnHidden()
        {
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(FadeOut());
        }

        private IEnumerator FadeOut()
        {
            float start = group.alpha, t = 0f;
            while (t < fadeOutTime)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(start, 0f, t / fadeOutTime);
                yield return null;
            }
            group.alpha = 0f;
            fade = null;
        }
    }
}