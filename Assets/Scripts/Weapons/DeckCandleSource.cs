using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>Вариант B: "колода" как в ККИ — рука из N свечей, после установки добирается новая.</summary>
    public class DeckCandleSource : CandleSource
    {
        [SerializeField] private int handSize = 3;

        private readonly List<CandleData> hand = new List<CandleData>();
        private readonly List<CandleData> pile = new List<CandleData>();
        private List<CandleData> all;

        public override IReadOnlyList<CandleData> Available => hand;

        public override void Init(ClassData cls)
        {
            all = new List<CandleData>(cls.candles);
            hand.Clear(); pile.Clear();
            while (hand.Count < handSize && DrawOne()) { }
            RaiseChanged();
        }

        public override void OnPlaced(CandleData placed)
        {
            hand.Remove(placed);
            DrawOne();
            RaiseChanged();
        }

        private bool DrawOne()
        {
            if (all == null || all.Count == 0) return false;
            if (pile.Count == 0)
            {
                pile.AddRange(all);
                for (int i = pile.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    (pile[i], pile[j]) = (pile[j], pile[i]);
                }
            }
            hand.Add(pile[pile.Count - 1]);
            pile.RemoveAt(pile.Count - 1);
            return true;
        }
    }
}
