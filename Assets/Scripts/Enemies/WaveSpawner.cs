using System.Collections;
using UnityEngine;

namespace HolyTD
{
    public class WaveSpawner : MonoBehaviour
    {
        [SerializeField] private WaveData waves;
        [SerializeField] private EnemyPath path;
        [SerializeField] private Tower tower;

        private Coroutine routine;

        public void StartWaves() { StopWaves(); routine = StartCoroutine(Run()); }
        public void StopWaves()  { if (routine != null) StopCoroutine(routine); routine = null; }

        private IEnumerator Run()
        {
            foreach (var wave in waves.waves)
            {
                foreach (var g in wave.groups)
                {
                    if (g.delayBefore > 0f) yield return new WaitForSeconds(g.delayBefore);
                    for (int i = 0; i < g.count; i++)
                    {
                        var e = Instantiate(g.enemy.prefab);
                        e.Init(g.enemy, path, tower);
                        yield return new WaitForSeconds(g.interval);
                    }
                }
                yield return new WaitForSeconds(wave.pauseAfter);
            }
        }
    }
}
