using UnityEditor;
using UnityEngine;

namespace HolyTD
{
    /// <summary>Отладочные команды сохранений: меню HolyTD → Save.</summary>
    public static class SaveMenu
    {
        [MenuItem("HolyTD/Save/Open Save Folder")]
        private static void OpenFolder() => EditorUtility.RevealInFinder(Application.persistentDataPath);

        [MenuItem("HolyTD/Save/Delete Save File")]
        private static void DeleteSave()
        {
            if (!EditorUtility.DisplayDialog("Удалить сохранение?",
                    "Баланс, купленные классы и настройки будут сброшены. Остановите игру перед удалением.", "Удалить", "Отмена"))
                return;
            SaveSystem.DeleteAll();
            Debug.Log("[SaveMenu] Сохранение удалено.");
        }

        [MenuItem("HolyTD/Save/Add 10 Coins")]
        private static void AddCoins() => PlayerProfile.AddCoins(10f);
    }
}