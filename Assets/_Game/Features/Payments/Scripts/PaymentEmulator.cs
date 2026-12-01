using System;
using Ulybograd.Core.Services;

namespace Ulybograd.Features.Payments
{
    public class PaymentEmulator
    {
        private readonly PaymentService payments;

        public DateTime CurrentDate { get; private set; }

        public event Action<DateTime> OnDateChanged;

        public PaymentEmulator(PaymentService payments,
            DateTime startDate)
        {
            this.payments = payments;
            CurrentDate = startDate.Date;
        }

        public bool TryPay()
        {
            return payments.TryRegisterPayment(CurrentDate);
        }

        public void NextDay()
        {
            CurrentDate = CurrentDate.AddDays(1);

            OnDateChanged?.Invoke(CurrentDate);
        }

        public bool HasPaidCurrentDay()
        {
            return payments.HasPaidOn(CurrentDate);
        }
    }
}