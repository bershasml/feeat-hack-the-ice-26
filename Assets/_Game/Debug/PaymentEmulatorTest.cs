using System;
using UnityEngine;
using Ulybograd.Core.Data;
using Ulybograd.Core.Services;
using Ulybograd.Features.Payments;

namespace Ulybograd.DebugTools
{
    public class PaymentEmulatorTest : MonoBehaviour
    {
        private void Start()
        {
            PlayerData data = new PlayerData();

            PaymentService payments =
                new PaymentService(data, _ => { });

            PaymentEmulator emulator =
                new PaymentEmulator(payments, DateTime.Today);

            for (int i = 0; i < 3; i++)
            {
                Debug.Log(emulator.CurrentDate.ToString("yyyy-MM-dd"));

                Debug.Log("Payment: " + emulator.TryPay());
                Debug.Log("Duplicate: " + emulator.TryPay());
                Debug.Log("Paid: " + emulator.HasPaidCurrentDay());

                emulator.NextDay();
            }

            Debug.Log("Total: " + payments.TotalPaymentDays);
        }
    }
}