using System;
using System.Collections.Generic;

namespace Ulybograd.Features.Case
{
    public enum CaseStage
    {
        Invitation = 0,
        Intro = 1,
        Connect = 2,
        FirstPayment = 3,
        FirstMission = 4,
        ReturnToCase = 5,
        SecondPayment = 6,
        SecondMission = 7,
        RewardReady = 8,
        Completed = 9
    }

    public enum CaseResult
    {
        Saved,
        Unavailable,
        SameWeek,
        InsufficientCoins,
        AlreadyOwned,
        AlreadyCompleted,
        SaveFailed
    }

    [Serializable]
    public sealed class BureauCaseData
    {
        public CaseStage stage;
        public bool tutorialSeen;
        public string connectedDay = "";
        public string firstPaymentDay = "";
        public string secondPaymentDay = "";
        public string simulatedDay = "";
        public string bonusExpiresDay = "";
        public string equippedItemId = "";
        public string freeGamesDay = "";
        public string parkChallengeWeek = "";
        public List<string> smilePaymentDays = new List<string>();
        public List<string> rewardedFreeGames = new List<string>();

        internal BureauCaseData Copy()
        {
            var copy = (BureauCaseData)MemberwiseClone();
            copy.smilePaymentDays = CopyList(smilePaymentDays);
            copy.rewardedFreeGames = CopyList(rewardedFreeGames);
            return copy;
        }

        private static List<string> CopyList(List<string> source) =>
            source == null ? new List<string>() : new List<string>(source);
    }
}
