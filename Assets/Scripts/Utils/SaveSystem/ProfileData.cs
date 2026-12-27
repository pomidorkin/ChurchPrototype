using System;
using System.Collections.Generic;

namespace HolyTD
{
    /// <summary>Данные профиля игрока, которые лежат в сохранении под ключом "profile". Новые поля просто дописывай.</summary>
    [Serializable]
    public class ProfileData
    {
        /// <summary>Мета-валюта в сотых долях монеты (0.1 монеты = 10). Целое число — без ошибок округления.</summary>
        public long coinUnits;
        public List<string> unlockedClasses = new List<string>();
        public string selectedClassId = "";
        public long totalKills;
    }
}