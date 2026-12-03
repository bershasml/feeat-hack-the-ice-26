using System;
using System.Collections.Generic;
using DeloUlybki.City;
using Ulybograd.Features.Case;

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
        public List<string> paymentDays = new List<string>();
        public bool demoRewardClaimed = false;

        // Расследования
        public string activeInvestigationId = "";
        public List<InvestigationData> investigations =
            new List<InvestigationData>();

        // Город и декорации
        public CityProgress cityProgress = new CityProgress();
        public BureauCaseData firstCase = new BureauCaseData();

        internal PlayerData CopyForCityUpdate()
        {
            var copy = (PlayerData)MemberwiseClone();
            copy.cityProgress = cityProgress.Copy();
            return copy;
        }

        internal PlayerData CopyForCaseUpdate(bool copyPaymentHistory = false)
        {
            var copy = (PlayerData)MemberwiseClone();
            copy.firstCase = firstCase.Copy();
            if (copyPaymentHistory)
            {
                copy.paymentDays = paymentDays == null ? new List<string>() : new List<string>(paymentDays);
                copy.investigations = investigations == null
                    ? new List<InvestigationData>()
                    : new List<InvestigationData>(investigations);
                int activeIndex = copy.investigations.FindIndex(entry => entry != null && entry.id == activeInvestigationId);
                if (activeIndex >= 0) copy.investigations[activeIndex] = copy.investigations[activeIndex].CopyForPaymentUpdate();
            }
            return copy;
        }

        public List<BuildingData> buildings =
            new List<BuildingData>();

        public List<string> unlockedDecorations =
            new List<string>();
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

        internal InvestigationData CopyForPaymentUpdate()
        {
            var copy = (InvestigationData)MemberwiseClone();
            copy.paymentDays = paymentDays == null ? new List<string>() : new List<string>(paymentDays);
            return copy;
        }
    }
}
