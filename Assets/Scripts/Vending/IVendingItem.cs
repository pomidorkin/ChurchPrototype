using UnityEngine;

namespace HolyTD
{
    /// <summary>Всё, что можно показать на барабане автомата: свеча, баф и т.д.</summary>
    public interface IVendingItem
    {
        string DisplayName { get; }
        string Description { get; }
        /// <summary>Модель на барабане (без логики). Может быть null.</summary>
        GameObject VendingPreview { get; }
    }
}