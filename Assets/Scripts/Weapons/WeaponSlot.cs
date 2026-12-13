using UnityEngine;

namespace HolyTD
{
    /// <summary>Место для оружия. Свеча при покупке занимает слот свечи, а её оружие — свободный слот оружия.</summary>
    public class WeaponSlot : MonoBehaviour
    {
        public Weapon Current { get; private set; }
        public bool IsFree => Current == null;

        public void Occupy(Weapon w) => Current = w;
        public void Clear() => Current = null;

        private void OnDrawGizmos()
        {
            Gizmos.color = IsFree ? new Color(0.3f, 0.6f, 1f) : new Color(1f, 0.5f, 0.1f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.2f, new Vector3(0.4f, 0.4f, 0.4f));
        }
    }
}