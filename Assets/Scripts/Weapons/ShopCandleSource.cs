using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>Вариант A: "магазин" — все свечи класса всегда доступны.</summary>
    public class ShopCandleSource : CandleSource
    {
        private List<CandleData> list = new List<CandleData>();
        public override IReadOnlyList<CandleData> Available => list;

        public override void Init(ClassData cls)
        {
            list = new List<CandleData>(cls.candles);
            RaiseChanged();
        }
    }
}
