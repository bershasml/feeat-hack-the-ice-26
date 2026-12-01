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
            this.save = save ?? SaveService.Save;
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

            data.paymentDays.Add(day);

            // Поиск активного расследования
            InvestigationData investigation =
                data.investigations.Find(
                    x => x.id == data.activeInvestigationId);

            if (investigation != null &&
                !investigation.isCompleted &&
                !string.IsNullOrEmpty(investigation.startedOn) &&
                string.CompareOrdinal(day, investigation.startedOn) >= 0)
            {
                investigation.paymentDays.Add(day);
            }

            save(data);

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
