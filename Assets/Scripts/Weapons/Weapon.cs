using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>Оружие на свече. Стреляет на каждый таймстемп своей дорожки (через BeatConductor).</summary>
    public class Weapon : MonoBehaviour
    {
        [SerializeField] private Transform muzzle;

        public WeaponData Data { get; private set; }
        public bool IsPlaying => layer != null && layer.IsPlaying;

        private BeatLayer layer;
        private static readonly List<Enemy> scratch = new List<Enemy>(32);

        public void Begin(WeaponData data)
        {
            Data = data;
            layer = BeatConductor.Instance.RegisterLayer(data.beatMap, OnBeat);
        }

        public void End()
        {
            if (layer != null && BeatConductor.Instance != null)
                BeatConductor.Instance.UnregisterLayer(layer, OnBeat);
            layer = null;
        }

        private void OnDestroy() => End();

        private void OnBeat()
        {
            var run = GameRun.Current;
            if (run == null || Data == null) return;

            CollectTargets(scratch);
            if (scratch.Count == 0) return;

            float dmg = Data.damage * run.Stats.Get(StatType.DamageMult);
            int n = Mathf.Min(Data.targetsPerShot, scratch.Count);
            Vector3 from = muzzle != null ? muzzle.position : transform.position;

            for (int i = 0; i < n; i++)
            {
                var hit = new HitInfo
                {
                    damage = dmg, element = Data.element,
                    statusEffects = Data.statusEffects, source = Data
                };
                if (Data.projectilePrefab != null)
                    Instantiate(Data.projectilePrefab, from, Quaternion.identity)
                        .Launch(scratch[i], hit, Data.projectileSpeed);
                else
                    scratch[i].TakeHit(hit);
            }

            SfxPlayer.Instance?.Play(Data.hitSfx);
            run.RaiseWeaponFired(this);
        }

        private void CollectTargets(List<Enemy> into)
        {
            into.Clear();
            float r2 = Data.range * Data.range;
            Vector3 p = transform.position;
            var all = EnemyRegistry.All;
            for (int i = 0; i < all.Count; i++)
                if ((all[i].transform.position - p).sqrMagnitude <= r2) into.Add(all[i]);

            switch (Data.targeting)
            {
                case TargetingMode.First:     into.Sort((a, b) => b.PathProgress.CompareTo(a.PathProgress)); break;
                case TargetingMode.Nearest:   into.Sort((a, b) => (a.transform.position - p).sqrMagnitude.CompareTo((b.transform.position - p).sqrMagnitude)); break;
                case TargetingMode.Strongest: into.Sort((a, b) => b.Hp.CompareTo(a.Hp)); break;
                case TargetingMode.Random:
                    for (int i = into.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (into[i], into[j]) = (into[j], into[i]); }
                    break;
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (Data == null) return;
            Gizmos.color = new Color(1f, 0.9f, 0.3f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, Data.range);
        }
    }
}
