using UnityEngine;

namespace HolyTD
{
    /// <summary>Пул источников для игровых SFX (попадания, смерть врага, звон воды). Они попадают в визуализатор.</summary>
    public class SfxPlayer : MonoBehaviour
    {
        public static SfxPlayer Instance { get; private set; }

        [SerializeField] private int poolSize = 12;
        private AudioSource[] pool;
        private int next;

        private void Awake()
        {
            Instance = this;
            pool = new AudioSource[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                var go = new GameObject("Sfx_" + i);
                go.transform.SetParent(transform);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                pool[i] = s;
                GameAudio.Register(s);
            }
        }

        private void OnDestroy()
        {
            if (pool != null) foreach (var s in pool) GameAudio.Unregister(s);
            if (Instance == this) Instance = null;
        }

        public void Play(AudioClip clip, float volume = 1f)
        {
            if (clip == null) return;
            var s = pool[next];
            next = (next + 1) % pool.Length;
            s.PlayOneShot(clip, volume * GameAudio.EffectiveSfx);
        }
    }
}