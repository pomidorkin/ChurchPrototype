using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>Рантайм-состояние перка с поведением (подписки на события и т.п.).</summary>
    public abstract class PerkRuntime
    {
        public abstract void Detach();
    }

    /// <summary>
    /// Перк. Два уровня расширяемости:
    ///  1) без кода: список StatModifier (+1 вода за удар, -20% цена свечей...);
    ///  2) с кодом: наследуйся и переопредели CreateRuntime — подписывайся на события GameRun.
    /// ScriptableObject не хранит рантайм-состояние — оно живёт в PerkRuntime.
    /// </summary>
    [CreateAssetMenu(menuName = "HolyTD/Perks/Stat Perk")]
    public class PerkData : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public Sprite icon;
        public List<StatModifier> modifiers = new List<StatModifier>();

        public virtual PerkRuntime CreateRuntime(GameRun run) => null;
    }
}
