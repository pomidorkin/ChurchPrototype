using System;
using System.Collections.Generic;
using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Алтарь: слоты рядом с иконой класса, куда встают иконки купленных бафов. Срока жизни нет — до конца забега.
    /// </summary>
    public class Altar : MonoBehaviour
    {
        [Tooltip("Пустые объекты-позиции для иконок бафов.")]
        [SerializeField] private Transform[] slots;

        private readonly HashSet<BuffData> owned = new HashSet<BuffData>();
        private GameObject[] placed;

        public event Action Changed;
        public bool IsOwned(BuffData b) => owned.Contains(b);

        private void Awake() => placed = new GameObject[slots != null ? slots.Length : 0];

        private void Start()
        {
            var run = GameRun.Current;
            if (run != null) run.ClassApplied += ClearAll;   // новый забег — алтарь пустой
        }

        private void OnDestroy()
        {
            if (GameRun.Current != null) GameRun.Current.ClassApplied -= ClearAll;
        }

        public bool TryBuy(BuffData buff, out PurchaseFailReason reason)
        {
            reason = PurchaseFailReason.SoldOut;
            var run = GameRun.Current;
            if (buff == null || run == null) return false;

            if (IsOwned(buff)) return false;
            int free = FirstFreeSlot();
            if (free < 0) { reason = PurchaseFailReason.NoFreeSlot; return false; }
            if (!run.Water.TrySpend(buff.cost)) { reason = PurchaseFailReason.NotEnoughWater; return false; }

            if (buff.altarPrefab != null)
            {
                var go = Instantiate(buff.altarPrefab, slots[free]);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                placed[free] = go;
            }
            else
            {
                Debug.LogWarning($"[Altar] У бафа '{buff.name}' нет altarPrefab — эффект применён без иконки.", buff);
                placed[free] = new GameObject("Buff_" + buff.name);   // чтобы слот считался занятым
                placed[free].transform.SetParent(slots[free], false);
            }

            owned.Add(buff);
            run.ApplyBuff(buff);
            Changed?.Invoke();
            return true;
        }

        private int FirstFreeSlot()
        {
            for (int i = 0; i < placed.Length; i++) if (placed[i] == null) return i;
            return -1;
        }

        private void ClearAll()
        {
            for (int i = 0; i < placed.Length; i++)
                if (placed[i] != null) { Destroy(placed[i]); placed[i] = null; }
            owned.Clear();
            Changed?.Invoke();
        }

        private void OnDrawGizmos()
        {
            if (slots == null) return;
            Gizmos.color = new Color(1f, 0.85f, 0.3f, 0.8f);
            foreach (var s in slots) if (s != null) Gizmos.DrawWireCube(s.position, Vector3.one * 0.2f);
        }
    }
}