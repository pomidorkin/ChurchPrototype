using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Запускает анимацию удара Библии на каждый бит. Повесь на объект с Animator.
    /// В Animator Controller должно быть состояние с именем "BibleHit".
    /// Анимацию НЕ запускаем через Trigger: Play(..., 0, 0f) перезапускает клип мгновенно даже при частых битах.
    /// </summary>
    public class BibleAnimator : MonoBehaviour
    {
        [SerializeField] private BiblePump pump;
        [SerializeField] private Animator animator;
        [SerializeField] private string hitStateName = "BibleHit";

        private int hitState;

        private void Awake()
        {
            hitState = Animator.StringToHash(hitStateName);
            if (animator == null) animator = GetComponent<Animator>();
        }

        private void OnEnable() { if (pump != null) pump.onHit.AddListener(PlayHit); }
        private void OnDisable() { if (pump != null) pump.onHit.RemoveListener(PlayHit); }

        private void PlayHit() => animator.Play(hitState, 0, 0f);

        /// <summary>Вызови из Animation Event в момент касания помпы (брызги, звук).</summary>
        public void OnImpact() { /* частицы воды, SFX — позже */ }
    }
}