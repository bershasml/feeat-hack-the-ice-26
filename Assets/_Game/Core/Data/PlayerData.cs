using System;
using System.Collections.Generic;
using DeloUlybki.City;

namespace Ulybograd.Core.Data
{
    [Serializable]
    public class PlayerData
    {
        // Игровые ресурсы
        public int coins = 0;
        public int energy = 5;
        public int xp = 0;

        public string lastEnergyResetDay = "";

        // Платёжный прогресс
        public bool onboardingSeen;
        public bool smilePayConnected;

        public string emulatorDay = "";
        public List<string> paymentDays = new List<string>();
        public bool demoRewardClaimed = false;
        public int demoRewardClaimRule;

        // Расследования
        public string activeInvestigationId = "";
        public List<InvestigationData> investigations =
            new List<InvestigationData>();

        // Город и декорации
        public CityProgress cityProgress = new CityProgress();

        internal PlayerData CopyForCityUpdate()
        {
            var copy = (PlayerData)MemberwiseClone();
            copy.cityProgress = cityProgress.Copy();
            return copy;
        }

        public List<BuildingData> buildings =
            new List<BuildingData>();

        public List<string> unlockedDecorations = new List<string>();
        public List<string> installedDecorations = new List<string>();
        public bool decorationPlaced;
    }

    [Serializable]
    public class BuildingData
    {
        public string id;
        public int level = 1;
    }

    [Serializable]
    public class InvestigationData
    {
        public string id;
        public string startedOn;

        public bool isCompleted = false;
        public bool rewardClaimed = false;

        public List<string> collectedClues =
            new List<string>();

        public List<string> paymentDays =
            new List<string>();
    }
}
