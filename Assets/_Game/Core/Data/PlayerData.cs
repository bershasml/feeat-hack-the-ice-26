using System;
using System.Collections.Generic;

namespace Ulybograd.Core.Data
{
    [Serializable]
    public class PlayerData
    {
        // Игровые монеты
        public int coins = 0;

        // Даты совершения оплат улыбкой
        public List<string> paymentDays = new List<string>();

        // Получена ли демонстрационная награда
        public bool demoRewardClaimed = false;

        // Прогресс развития зданий
        public List<BuildingData> buildings = new List<BuildingData>();

        // Купленные декорации
        public List<string> unlockedDecorations = new List<string>();
    }

    [Serializable]
    public class BuildingData
    {
        public string id;
        public int level = 1;
    }
}
