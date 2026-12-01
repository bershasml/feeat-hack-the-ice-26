using System;
using UnityEngine;
using Ulybograd.Core.Data;
using Ulybograd.Core.Services;
using Ulybograd.Features.Investigations;

namespace Ulybograd.DebugTools
{
    public class InvestigationTest : MonoBehaviour
    {
        [SerializeField]
        private InvestigationConfig config;

        private void Start()
        {
            PlayerData data = new PlayerData();

            InvestigationService investigation =
                new InvestigationService(
                    data, new[] { config }, _ => { });

            PaymentService payment =
                new PaymentService(data, _ => { });

            DateTime today = DateTime.Today;

            Debug.Log("Start: " +
                investigation.TryStart(config.id, today));

            Debug.Log("Early complete: " +
                investigation.TryComplete());

            foreach (string clue in config.requiredClueIds)
            {
                Debug.Log(clue + ": " +
                    investigation.TryCollectClue(clue));
            }

            Debug.Log("Duplicate clue: " +
                investigation.TryCollectClue("match3_clue"));

            Debug.Log("Can complete: " +
                investigation.CanComplete());

            for (int i = 0; i < 3; i++)
            {
                payment.TryRegisterPayment(today.AddDays(i));
            }

            Debug.Log("Can complete: " +
                investigation.CanComplete());

            Debug.Log("Complete: " +
                investigation.TryComplete());

            Debug.Log("Repeat complete: " +
                investigation.TryComplete());

            Debug.Log("Restart: " +
                investigation.TryStart(config.id, today));
        }
    }
}
