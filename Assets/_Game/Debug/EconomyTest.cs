using System;
using UnityEngine;
using Ulybograd.Core.Data;
using Ulybograd.Core.Services;

namespace Ulybograd.DebugTools
{
    public class EconomyTest : MonoBehaviour
    {
        private void Start()
        {
            PlayerData data = new PlayerData();

            EnergyService energy =
                new EnergyService(data, _ => { });

            ExperienceService experience =
                new ExperienceService(data, _ => { });

            WalletService wallet =
                new WalletService(data, _ => { });


            for (int i = 0; i < 7; i++)
            {
                bool success = energy.TryConsume();

                if (success)
                {
                    wallet.AddCoins(20);
                    experience.AddXp(10);
                }

                Debug.Log("Game " + (i + 1) + ": " + success);
            }

            Debug.Log("Energy: " + energy.Remaining);
            Debug.Log("Coins: " + wallet.Balance);
            Debug.Log("XP: " + experience.TotalXp);
            Debug.Log("Rank: " + experience.Rank);

            var payments = new PaymentService(data, _ => { });
            payments.TryRegisterPayment(DateTime.Today.AddDays(1));
            Debug.Log("Energy after payment: " + energy.Remaining);

            experience.AddXp(50);

            Debug.Log("New rank: " + experience.Rank);
        }
    }
}
