using UnityEngine;

namespace HolyTD
{
    [CreateAssetMenu(menuName = "HolyTD/Enemy")]
    public class EnemyData : ScriptableObject
    {
        public string id;
        public string displayName;
        public EnemyKind kind = EnemyKind.Neutral;
        public float maxHp = 30f;
        public int waterReward = 3;
        public Enemy prefab;

        [Header("Movement")]
        public float speed = 1.5f;
        [Tooltip("Скорость поворота по вектору движения, градусов в секунду.")]
        public float turnSpeed = 540f;

        [Header("Attack (когда дошёл до башни)")]
        public int damageToTower = 5;
        [Tooltip("Пауза между ударами, сек.")]
        public float attackInterval = 1.5f;
        [Tooltip("Через сколько после начала анимации удара урон реально наносится (подгони под кадр удара).")]
        public float attackHitDelay = 0.4f;

        [Header("Death")]
        [Tooltip("Сколько проиграть анимацию смерти до удаления. 0 = удалить сразу.")]
        public float deathDelay = 1.5f;
    }
}