using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HolyTD
{
    /// <summary>
    /// Универсальное хранилище сохранений: ключ → любой [Serializable]-класс.
    ///
    /// Как сделать что-то сохраняемым (3 строки):
    ///     [Serializable] public class StatsData { public int gamesPlayed; }          // 1. класс с данными
    ///     var stats = SaveSystem.Get&lt;StatsData&gt;("stats");                            // 2. взять (или создать по умолчанию)
    ///     stats.gamesPlayed++; SaveSystem.MarkDirty();                                // 3. изменить и пометить
    /// Всё остальное автоматически: файл, автосохранение раз в несколько секунд, сохранение при сворачивании
    /// приложения и выходе, резервная копия. Новые поля в классе безопасны: у старых сохранений они получат значения по умолчанию.
    ///
    /// Формат: один JSON-файл persistentDataPath/save.json со списком записей (ключ + JSON данных).
    /// Ключи, которые ещё не запрашивали, не теряются при записи.
    /// </summary>
    public static class SaveSystem
    {
        [Serializable] public class SaveEntry { public string key; public string json; }
        [Serializable] public class SaveRoot
        {
            public int version = CurrentVersion;
            public List<SaveEntry> entries = new List<SaveEntry>();
        }

        public const int CurrentVersion = 1;

        /// <summary>Через сколько секунд после MarkDirty данные пишутся на диск.</summary>
        public static float AutosaveInterval = 3f;
        public static bool IsDirty => dirty;
        public static event Action Saved;

        private static SaveRoot root;
        private static readonly Dictionary<string, object> live = new Dictionary<string, object>();
        private static bool loaded, dirty;

        private static string SavePath => Path.Combine(Application.persistentDataPath, "save.json");
        private static string BackupPath => SavePath + ".bak";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            root = null; live.Clear(); loaded = false; dirty = false; Saved = null;
        }

        // ── API ──────────────────────────────────────────────────────────────────

        /// <summary>Вернуть живой объект данных по ключу (создаст по умолчанию, если сохранения ещё нет).
        /// Один и тот же объект возвращается при каждом вызове — меняй его и зови MarkDirty().</summary>
        public static T Get<T>(string key) where T : class, new()
        {
            EnsureLoaded();

            if (live.TryGetValue(key, out var existing))
            {
                if (existing is T typed) return typed;
                Debug.LogError($"[SaveSystem] Ключ '{key}' уже занят другим типом: {existing.GetType().Name}.");
                return new T();
            }

            T obj = null;
            var entry = Find(key);
            if (entry != null)
            {
                try { obj = JsonUtility.FromJson<T>(entry.json); }
                catch (Exception e) { Debug.LogWarning($"[SaveSystem] Не удалось прочитать '{key}', взяты значения по умолчанию. {e.Message}"); }
            }

            if (obj == null) obj = new T();
            live[key] = obj;
            return obj;
        }

        public static bool Has(string key)
        {
            EnsureLoaded();
            return live.ContainsKey(key) || Find(key) != null;
        }

        /// <summary>Данные изменились — записать на диск при ближайшем автосохранении.</summary>
        public static void MarkDirty() { dirty = true; }

        public static void Delete(string key)
        {
            EnsureLoaded();
            live.Remove(key);
            root.entries.RemoveAll(e => e.key == key);
            dirty = true;
        }

        /// <summary>Записать на диск немедленно (если есть изменения).</summary>
        public static void Flush()
        {
            if (!loaded || !dirty) return;

            foreach (var kv in live)
            {
                var e = Find(kv.Key);
                if (e == null) { e = new SaveEntry { key = kv.Key }; root.entries.Add(e); }
                e.json = JsonUtility.ToJson(kv.Value);
            }
            root.version = CurrentVersion;

            try
            {
#if UNITY_EDITOR
                string text = JsonUtility.ToJson(root, true);
#else
                string text = JsonUtility.ToJson(root);
#endif
                string tmp = SavePath + ".tmp";
                File.WriteAllText(tmp, text);                         // сначала во временный файл
                if (File.Exists(SavePath)) File.Copy(SavePath, BackupPath, true);   // предыдущая версия = бэкап
                File.Copy(tmp, SavePath, true);
                File.Delete(tmp);
                dirty = false;
                Saved?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogError("[SaveSystem] Не удалось записать сохранение: " + e.Message);
            }
        }

        /// <summary>Удалить всё сохранение (для отладки). После вызова лучше перезапустить игру.</summary>
        public static void DeleteAll()
        {
            live.Clear();
            root = new SaveRoot();
            loaded = true;
            dirty = false;
            try
            {
                if (File.Exists(SavePath)) File.Delete(SavePath);
                if (File.Exists(BackupPath)) File.Delete(BackupPath);
            }
            catch (Exception e) { Debug.LogWarning("[SaveSystem] " + e.Message); }
        }

        // ── Internals ────────────────────────────────────────────────────────────

        private static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            root = TryRead(SavePath) ?? TryRead(BackupPath) ?? new SaveRoot();
            // Здесь можно делать миграции: if (root.version < 2) { ... }
        }

        private static SaveRoot TryRead(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var r = JsonUtility.FromJson<SaveRoot>(File.ReadAllText(path));
                return r != null && r.entries != null ? r : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] Файл '{Path.GetFileName(path)}' повреждён: {e.Message}");
                return null;
            }
        }

        private static SaveEntry Find(string key)
        {
            foreach (var e in root.entries) if (e.key == key) return e;
            return null;
        }
    }
}