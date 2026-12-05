using UnityEngine;

namespace HolyTD
{
    /// <summary>ПРИМЕР перка с поведением: +N воды за каждое убийство. Копируй как шаблон.</summary>
    [CreateAssetMenu(menuName = "HolyTD/Perks/Water On Kill")]
    public class WaterOnKillPerk : PerkData
    {
        public int waterPerKill = 1;

        public override PerkRuntime CreateRuntime(GameRun run) => new Runtime(run, waterPerKill);

        private class Runtime : PerkRuntime
        {
            private readonly GameRun run;
            private readonly int amount;

            public Runtime(GameRun run, int amount)
            {
                this.run = run;
                this.amount = amount;
                run.EnemyKilled += OnKilled;
            }

            private void OnKilled(Enemy e) => run.Water.Add(amount);
            public override void Detach() => run.EnemyKilled -= OnKilled;
        }
    }
}
