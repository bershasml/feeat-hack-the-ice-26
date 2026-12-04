using System;
using System.Globalization;
using Ulybograd.Core.Data;

namespace Ulybograd.Core.Services
{
    public class PaymentService
    {
        private readonly PlayerData data;
        private readonly Action<PlayerData> save;

        public event Action<string> OnPaymentRegistered;

        public int TotalPaymentDays => data.paymentDays.Count;

        public PaymentService(PlayerData data,
            Action<PlayerData> save = null)
        {
            this.data = data;
            this.save = save;
        }

        public bool TryRegisterPayment()
        {
            return TryRegisterPayment(DateTime.Today);
        }

        // Регистрация оплаты с указанной датой
        public bool TryRegisterPayment(DateTime date)
        {
            string day = date.ToString(
                "yyyy-MM-dd", CultureInfo.InvariantCulture);

            if (data.paymentDays.Contains(day))
            {
                return false;
            }

            int previousEnergy = data.energy;
            data.paymentDays.Add(day);
            data.energy = EnergyService.MaxEnergy;

            // Поиск активного расследования
            InvestigationData investigation =
                data.investigations.Find(
                    x => x.id == data.activeInvestigationId);

            bool addToCase = investigation != null &&
                !investigation.isCompleted &&
                !string.IsNullOrEmpty(investigation.startedOn) &&
                string.CompareOrdinal(day, investigation.startedOn) >= 0 &&
                !investigation.paymentDays.Contains(day);
            if (addToCase)
            {
                investigation.paymentDays.Add(day);
            }

            if (!SaveService.TryPersist(data, save))
            {
                data.paymentDays.Remove(day);
                data.energy = previousEnergy;
                if (addToCase)
                {
                    investigation.paymentDays.Remove(day);
                }
                return false;
            }

            OnPaymentRegistered?.Invoke(day);

            return true;
        }

        public bool HasPaidOn(DateTime date)
        {
            string day = date.ToString(
                "yyyy-MM-dd", CultureInfo.InvariantCulture);

            return data.paymentDays.Contains(day);
        }

        public bool HasPaidToday()
        {
            return HasPaidOn(DateTime.Today);
        }
    }
}
