using System;
using System.Collections;
using UnityEngine;

namespace HolyTD
{
    public class WaveSpawner : MonoBehaviour
    {
        [SerializeField] private WaveSet waves;
        [SerializeField] private EnemyPath path;
        [SerializeField] private Tower tower;

        /// <summary>Номер текущей волны с нуля (-1 до старта). Для UI показывай CurrentWave + 1.</summary>
        public int CurrentWave { get; private set; } = -1;

        public event Action<int> WaveStarted;        // номер волны (с нуля)
        public event Action AllWavesCompleted;       // только если у WaveSet totalWaves > 0

        private Coroutine routine;

        public void StartWaves() { StopWaves(); routine = StartCoroutine(Run()); }
        public void StopWaves() { if (routine != null) StopCoroutine(routine); routine = null; }

        private IEnumerator Run()
        {
            CurrentWave = -1;
            if (waves.firstSpawnDelay > 0f) yield return new WaitForSeconds(waves.firstSpawnDelay);

            for (int i = 0; waves.totalWaves <= 0 || i < waves.totalWaves; i++)
            {
                CurrentWave = i;
                WaveStarted?.Invoke(i);

                var list = waves.BuildWave(i);
                var scale = waves.ScaleFor(i);
                float interval = waves.IntervalFor(i);

                foreach (var data in list)
                {
                    SpawnOne(data, scale);
                    yield return new WaitForSeconds(interval);
                }

                bool last = waves.totalWaves > 0 && i == waves.totalWaves - 1;
                if (waves.waitForClear || last)
                    while (EnemyRegistry.All.Count > 0) yield return null;
                if (last) break;

                yield return new WaitForSeconds(waves.pauseBetweenWaves);
            }

            AllWavesCompleted?.Invoke();
        }

        private void SpawnOne(EnemyData data, EnemyScale scale)
        {
            if (data.prefab == null) { Debug.LogWarning($"[WaveSpawner] У '{data.name}' не назначен prefab.", data); return; }
            var e = Instantiate(data.prefab);
            e.Init(data, path, tower, scale);
        }
    }
}