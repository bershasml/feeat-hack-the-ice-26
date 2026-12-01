using System;
using UnityEngine;
using Ulybograd.Core.Data;
using Ulybograd.Core.Services;
using Ulybograd.Features.Investigations;

namespace Ulybograd.DebugTools
{
    public class RewardTest : MonoBehaviour
    {
        [SerializeField]
        private InvestigationConfig config;

        private void Start()
        {
            PlayerData data = new PlayerData();

            WalletService wallet =
                new WalletService(data, _ => { });

            PaymentService payment =
                new PaymentService(data, _ => { });

            InvestigationService investigations =
                new InvestigationService(
                    data, new[] { config }, _ => { });

            RewardService rewards =
                new RewardService(
                    data, wallet, investigations, _ => { });

            DateTime today = DateTime.Today;

            investigations.TryStart(config.id, today);

            Debug.Log("Early reward: " +
                rewards.TryClaimInvestigationReward(config.id));

            foreach (string clue in config.requiredClueIds)
            {
                investigations.TryCollectClue(clue);
            }

            payment.TryRegisterPayment(today);
            payment.TryRegisterPayment(today.AddDays(5));
            payment.TryRegisterPayment(today.AddDays(14));

            investigations.TryComplete();

            Debug.Log("Investigation reward: " +
                rewards.TryClaimInvestigationReward(config.id));

            Debug.Log("Repeat reward: " +
                rewards.TryClaimInvestigationReward(config.id));

            Debug.Log("Demo reward: " +
                rewards.TryClaimDemoReward());

            Debug.Log("Repeat demo reward: " +
                rewards.TryClaimDemoReward());

            Debug.Log("Coins: " + wallet.Balance);
            Debug.Log("XP: " + data.xp);
            Debug.Log("Demo bonuses: " + rewards.DemoBonusBalance);
        }
    }
}
