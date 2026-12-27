using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Создаётся автоматически при запуске (ставить на сцену не нужно). Пишет изменения на диск
    /// через AutosaveInterval секунд, а также при сворачивании приложения и выходе.
    /// </summary>
    internal class SaveRunner : MonoBehaviour
    {
        private static SaveRunner instance;
        private float timer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (instance != null) return;
            var go = new GameObject("[SaveRunner]") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SaveRunner>();
        }

        private void Update()
        {
            if (!SaveSystem.IsDirty) { timer = 0f; return; }
            timer += Time.unscaledDeltaTime;
            if (timer >= SaveSystem.AutosaveInterval) { timer = 0f; SaveSystem.Flush(); }
        }

        // Android/iOS часто убивают свёрнутое приложение без OnApplicationQuit — сохраняемся при сворачивании
        private void OnApplicationPause(bool paused) { if (paused) SaveSystem.Flush(); }
        private void OnApplicationFocus(bool focus) { if (!focus) SaveSystem.Flush(); }
        private void OnApplicationQuit() { SaveSystem.Flush(); }
    }
}