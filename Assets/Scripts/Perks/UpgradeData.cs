using System;
using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>Апгрейд за святую воду. Каждый уровень = цена + набор модификаторов (+ опционально перк).</summary>
    [CreateAssetMenu(menuName = "HolyTD/Upgrade")]
    public class UpgradeData : ScriptableObject
    {
        [Serializable]
        public class Level
        {
            public int cost = 50;
            public List<StatModifier> modifiers = new List<StatModifier>();
            [Tooltip("Опционально: перк, выдаваемый на этом уровне.")]
            public PerkData grantsPerk;
        }

        public string id;
        public string displayName;
        [TextArea] public string description;
        public Sprite icon;
        public List<Level> levels = new List<Level>();
    }
}
