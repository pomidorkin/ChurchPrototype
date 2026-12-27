using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Общие характеристики врага. Поведение у башни (удары, взрыв...) задаётся компонентом-наследником
    /// EnemyBehaviour на префабе, а не здесь.
    /// </summary>
    [CreateAssetMenu(menuName = "HolyTD/Enemy")]
    public class EnemyData : ScriptableObject
    {
        public string id;
        public string displayName;
        public EnemyKind kind = EnemyKind.Neutral;
        public Enemy prefab;

        [Header("Stats")]
        public float maxHp = 30f;
        public int waterReward = 3;
        [Tooltip("Монеты (мета-валюта) за убийство этого врага.")]
        public float coinReward = 0.1f;
        [Tooltip("Стоимость врага в 'бюджете угрозы' волны (см. WaveSet). Слабые = 1, сильные = 4-8.")]
        public float threat = 1f;

        [Header("Movement")]
        public float speed = 1.5f;
        [Tooltip("Разброс скорости между экземплярами: 0.1 = ±10%. Толпа выглядит живее.")]
        [Range(0f, 0.5f)] public float speedVariance = 0.1f;
        [Tooltip("Скорость поворота по вектору движения, градусов в секунду.")]
        public float turnSpeed = 540f;

        [Header("Animation (против скольжения ног)")]
        [Tooltip("Скорость движения (м/с), при которой клип ходьбы играется с множителем 1 и ноги не скользят. Подбирается на глаз.")]
        public float clipReferenceSpeed = 1.4f;

        [Header("Death")]
        [Tooltip("Префаб партиклов смерти. Создаётся отдельным объектом в точке врага.")]
        public GameObject deathVfx;
        public Vector3 deathVfxOffset = new Vector3(0f, 1f, 0f);
        [Tooltip("Через сколько удалить партиклы (на случай, если у ParticleSystem не стоит Stop Action = Destroy).")]
        public float deathVfxLifetime = 3f;
        [Tooltip("true: враг исчезает сразу, играют только партиклы. false: играет анимация смерти (триггер Die), потом удаление.")]
        public bool removeInstantlyOnDeath = false;
        [Tooltip("Сколько играть анимацию смерти до удаления.")]
        public float deathDelay = 1.5f;
    }
}