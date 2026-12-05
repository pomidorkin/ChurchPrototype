using UnityEngine;

namespace HolyTD
{
    public class EnemyPath : MonoBehaviour
    {
        [SerializeField] private Transform[] waypoints;
        public int Count => waypoints.Length;
        public Vector3 Point(int i) => waypoints[i].position;

        private void OnDrawGizmos()
        {
            if (waypoints == null) return;
            Gizmos.color = Color.cyan;
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null) continue;
                Gizmos.DrawSphere(waypoints[i].position, 0.15f);
                if (i > 0 && waypoints[i - 1] != null) Gizmos.DrawLine(waypoints[i - 1].position, waypoints[i].position);
            }
        }
    }
}
