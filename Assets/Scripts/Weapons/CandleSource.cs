using System;
using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Абстракция "откуда игрок берёт свечи". UI и Table знают только про неё,
    /// поэтому магазин / колоду / что-то третье можно менять без правок остального кода.
    /// </summary>
    public abstract class CandleSource : MonoBehaviour
    {
        public abstract IReadOnlyList<CandleData> Available { get; }
        public event Action Changed;
        public abstract void Init(ClassData cls);
        public virtual void OnPlaced(CandleData placed) { }
        protected void RaiseChanged() => Changed?.Invoke();
    }
}