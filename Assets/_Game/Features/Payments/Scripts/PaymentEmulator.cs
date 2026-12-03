using System;
using System.Globalization;
using Ulybograd.Core.Data;
using Ulybograd.Core.Services;

namespace Ulybograd.Features.Payments
{
    public class PaymentEmulator
    {
        private readonly PaymentService payments;

        private DateTime currentDate;
        private readonly PlayerData player;

        public DateTime CurrentDate => player != null && DateTime.Today > currentDate
            ? DateTime.Today : currentDate;

        public event Action<DateTime> OnDateChanged;

        public PaymentEmulator(PaymentService payments,
            DateTime startDate)
        {
            this.payments = payments;
            currentDate = startDate.Date;
        }

        public PaymentEmulator(PaymentService payments, PlayerData player)
            : this(payments, DateTime.Today)
        {
            this.player = player;
            RestoreDay(player.emulatorDay);
            RestoreDay(player.cityProgress?.day);
            foreach (string day in player.paymentDays)
            {
                RestoreDay(day);
            }
        }

        private void RestoreDay(string day)
        {
            if (DateTime.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date) && date > currentDate)
            {
                currentDate = date;
            }
        }

        public bool TryPay()
        {
            return payments.TryRegisterPayment(CurrentDate);
        }

        public bool NextDay()
        {
            DateTime next = CurrentDate.AddDays(1);
            if (player != null)
            {
                string previous = player.emulatorDay;
                player.emulatorDay = next.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                if (!SaveService.TrySave(player))
                {
                    player.emulatorDay = previous;
                    return false;
                }
            }
            currentDate = next;

            OnDateChanged?.Invoke(CurrentDate);
            return true;
        }

        public bool HasPaidCurrentDay()
        {
            return payments.HasPaidOn(CurrentDate);
        }
    }
}