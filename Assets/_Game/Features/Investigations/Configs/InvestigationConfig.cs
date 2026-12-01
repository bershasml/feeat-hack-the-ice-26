using UnityEngine;

namespace Ulybograd.Features.Investigations
{
    [CreateAssetMenu(
        fileName = "Investigation",
        menuName = "Game/Investigation")]
    public class InvestigationConfig : ScriptableObject
    {
        public string id;
        public string title;
        public string buildingId;

        [TextArea]
        public string description;

        public string[] requiredClueIds;
        public int requiredPaymentDays = 3;

        public int rewardCoins = 100;
        public int rewardXp = 50;
    }
}
