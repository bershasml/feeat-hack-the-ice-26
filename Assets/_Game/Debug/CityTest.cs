using System;
using UnityEngine;
using Ulybograd.Core.Data;
using Ulybograd.Core.Services;
using Ulybograd.Features.City;
using Ulybograd.Features.Investigations;

namespace Ulybograd.DebugTools
{
    public class CityTest : MonoBehaviour
    {
        [SerializeField] private InvestigationConfig config;

        private void Start()
        {
            PlayerData data = new PlayerData();

            InvestigationService investigations =
                new InvestigationService(
                    data, new[] { config }, _ => { });

            PaymentService payments =
                new PaymentService(data, _ => { });

            CityService city =
                new CityService(
                    investigations, new[] { config });

            DateTime today = DateTime.Today;

            investigations.TryStart(config.id, today);

            Debug.Log("Stage: " +
                city.GetBuildingStage("grocery"));

            for (int i = 0; i < 5; i++)
            {
                payments.TryRegisterPayment(today.AddDays(i));

                Debug.Log("Stage: " +
                    city.GetBuildingStage("grocery"));
            }
        }
    }
}
