using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Рамка с картинкой класса в 3D-сцене. Подставляет ClassData.portraitMaterial
    /// в нужный слот материалов рендера "картинки".
    /// </summary>
    public class ClassIconFrame : MonoBehaviour
    {
        [Tooltip("Рендер, на котором лежит материал картинки (объект-картинка внутри рамки).")]
        [SerializeField] private Renderer pictureRenderer;
        [Tooltip("Номер слота материала, если на рендере их несколько (рамка + картинка). 0 = первый.")]
        [SerializeField] private int materialIndex = 0;
        [Tooltip("Только для превью в редакторе: ПКМ по компоненту → Apply Preview Class.")]
        [SerializeField] private ClassData previewClass;

        private void Start()
        {
            if (!Application.isPlaying) return;
            var run = GameRun.Current;
            if (run == null) return;
            run.ClassApplied += OnClassApplied;
            if (run.Class != null) Apply(run.Class);   // класс мог быть применён раньше нашей подписки
        }

        private void OnDestroy()
        {
            if (GameRun.Current != null) GameRun.Current.ClassApplied -= OnClassApplied;
        }

        private void OnClassApplied() => Apply(GameRun.Current.Class);

        [ContextMenu("Apply Preview Class")]
        private void ApplyPreview() => Apply(previewClass);

        public void Apply(ClassData c)
        {
            if (c == null || c.portraitMaterial == null || pictureRenderer == null) return;

            var mats = pictureRenderer.sharedMaterials;      // копия массива
            if (materialIndex < 0 || materialIndex >= mats.Length)
            {
                Debug.LogWarning($"[ClassIconFrame] materialIndex {materialIndex} вне диапазона (слотов: {mats.Length}).", this);
                return;
            }
            mats[materialIndex] = c.portraitMaterial;
            pictureRenderer.sharedMaterials = mats;
        }
    }
}