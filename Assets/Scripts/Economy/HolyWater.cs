using System;

namespace HolyTD
{
    public class HolyWater
    {
        public int Amount { get; private set; }
        public event Action<int> Changed;      // новое значение
        public event Action<int> Added;        // сколько добавили (для всплывающих "+2")

        public HolyWater(int start) { Amount = start; }

        public void Add(int n)
        {
            if (n <= 0) return;
            Amount += n;
            Added?.Invoke(n);
            Changed?.Invoke(Amount);
        }

        public bool CanAfford(int cost) => Amount >= cost;

        public bool TrySpend(int cost)
        {
            if (Amount < cost) return false;
            Amount -= cost;
            Changed?.Invoke(Amount);
            return true;
        }
    }
}
