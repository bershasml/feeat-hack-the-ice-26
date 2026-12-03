using System;
using System.Collections.Generic;

namespace DeloUlybki.City
{
    [Serializable]
    public sealed class CityProgress
    {
        public string day = "";
        public string lastGiftDay = "";
        public int gifts;
        public int completedQuests;

        // Геймификация: серия оплат, недельный челлендж и персональные награды.
        public int streak;
        public int bestStreak;
        public string lastStreakDay = "";
        public string weekStart = "";
        public int weekPayments;
        public string challengeClaimedWeek = "";
        public string lastCashbackDay = "";
        public int cashbacks;
        public int challengesWon;
        public int level = 1;
        public List<string> winsToday = new List<string>();
        public List<string> chestsToday = new List<string>();
        public List<string> completedLocations = new List<string>();
        public List<string> achievements = new List<string>();
        public List<string> pendingToasts = new List<string>();

        internal CityProgress Copy()
        {
            var copy = (CityProgress)MemberwiseClone();
            copy.winsToday = CopyList(winsToday);
            copy.chestsToday = CopyList(chestsToday);
            copy.completedLocations = CopyList(completedLocations);
            copy.achievements = CopyList(achievements);
            copy.pendingToasts = CopyList(pendingToasts);
            return copy;
        }

        private static List<string> CopyList(List<string> source) =>
            source == null ? new List<string>() : new List<string>(source);
    }
}
