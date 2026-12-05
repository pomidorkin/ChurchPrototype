using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace HolyTD
{
    /// <summary>
    /// Библия бьёт по помпе на каждый бит дорожки класса (ClassData.bibleBeat) и качает воду.
    /// Анимацию/частицы/звук подвешивай на UnityEvent onHit.
    /// </summary>
    public class BiblePump : MonoBehaviour
    {
        [SerializeField] private Transform bibleVisual;
        [SerializeField] private float punchScale = 1.15f;
        [SerializeField] private float punchTime = 0.12f;
        public UnityEvent onHit;

        private BeatLayer layer;
        private Coroutine punch;

        public void StartPumping(ClassData cls)
        {
            StopPumping();
            layer = BeatConductor.Instance.RegisterLayer(cls.bibleBeat, OnBeat);
        }

        public void StopPumping()
        {
            if (layer != null && BeatConductor.Instance != null)
                BeatConductor.Instance.UnregisterLayer(layer, OnBeat);
            layer = null;
        }

        private void OnDestroy() => StopPumping();

        private void OnBeat()
        {
            var run = GameRun.Current;
            if (run == null) return;
            run.Water.Add(run.Stats.GetInt(StatType.WaterPerHit));
            run.RaiseBibleHit();
            onHit?.Invoke();

            if (bibleVisual != null)
            {
                if (punch != null) StopCoroutine(punch);
                punch = StartCoroutine(Punch());
            }
        }

        private IEnumerator Punch()
        {
            float t = 0f;
            while (t < punchTime)
            {
                t += Time.deltaTime;
                float k = 1f - t / punchTime;
                bibleVisual.localScale = Vector3.one * Mathf.Lerp(1f, punchScale, k);
                yield return null;
            }
            bibleVisual.localScale = Vector3.one;
        }
    }
}
