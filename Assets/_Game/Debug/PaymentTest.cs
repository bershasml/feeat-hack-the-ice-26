using System;
using UnityEngine;
using Ulybograd.Core.Data;
using Ulybograd.Core.Services;

namespace Ulybograd.DebugTools
{
    public class PaymentTest : MonoBehaviour
    {
        private void Start()
        {
            PlayerData data = new PlayerData();

            DateTime today = new DateTime(2026, 12, 1);

            InvestigationData investigation = new InvestigationData
            {
                id = "missing_smiles",
                startedOn = "2026-12-01"
            };

            data.investigations.Add(investigation);
            data.activeInvestigationId = investigation.id;

            PaymentService payment =
                new PaymentService(data, _ => { });

            payment.OnPaymentRegistered += ShowPayment;

            Debug.Log(payment.TryRegisterPayment(today));
            Debug.Log(payment.TryRegisterPayment(today));
            Debug.Log(payment.TryRegisterPayment(today.AddDays(1)));
            Debug.Log(payment.TryRegisterPayment(today.AddDays(2)));

            Debug.Log("Total: " + payment.TotalPaymentDays);

            Debug.Log("Investigation: " +
                investigation.paymentDays.Count);

            payment.OnPaymentRegistered -= ShowPayment;
        }

        private void ShowPayment(string day)
        {
            Debug.Log("Payment registered: " + day);
        }
    }
}
