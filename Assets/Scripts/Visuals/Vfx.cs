using UnityEngine;

namespace HolyTD
{
    public static class Vfx
    {
        /// <summary>Создать отдельный объект с эффектом и удалить его через lifetime (0 = не удалять).</summary>
        public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, float lifetime = 3f)
        {
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab, position, rotation);
            if (lifetime > 0f) Object.Destroy(go, lifetime);
            return go;
        }
    }
}