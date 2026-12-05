using System;
using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    [CreateAssetMenu(menuName = "HolyTD/Wave Set")]
    public class WaveData : ScriptableObject
    {
        [Serializable]
        public class Group
        {
            public EnemyData enemy;
            public int count = 5;
            public float interval = 1.2f;
            public float delayBefore = 0f;
        }

        [Serializable]
        public class Wave
        {
            public List<Group> groups = new List<Group>();
            public float pauseAfter = 6f;
        }

        public List<Wave> waves = new List<Wave>();
    }
}
