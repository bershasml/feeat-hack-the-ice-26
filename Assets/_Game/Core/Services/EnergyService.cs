using System;
using System.Globalization;
using Ulybograd.Core.Data;

namespace Ulybograd.Core.Services
{
    public class EnergyService
    {
        private readonly PlayerData data;
        private readonly Action<PlayerData> save;

        private readonly Func<DateTime> today;

        public const int MaxEnergy = 5;

        public event Action<int> OnEnergyChanged;

        public int Remaining => data.energy;

        public EnergyService(PlayerData data,
            Action<PlayerData> save = null, Func<DateTime> today = null)
        {
            this.data = data;
            this.today = today ?? (() => DateTime.Today);
            this.save = save ?? SaveService.Save;
        }

        // Ежедневное восстановление энергии
        public void RefreshDailyEnergy()
        {
            RefreshDailyEnergy(today());
        }

        public void RefreshDailyEnergy(DateTime date)
        {
            string day = date.ToString(
                "yyyy-MM-dd", CultureInfo.InvariantCulture);

            if (string.CompareOrdinal(
                day, data.lastEnergyResetDay) <= 0)
            {
                return;
            }

            data.lastEnergyResetDay = day;
            data.energy = MaxEnergy;

            NotifyChanged();
        }

        public bool TryConsume(int amount = 1)
        {
            RefreshDailyEnergy();

            if (amount <= 0 || data.energy < amount)
            {
                return false;
            }

            data.energy -= amount;

            NotifyChanged();

            return true;
        }

        private void NotifyChanged()
        {
            save(data);

            PublishEnergy();
        }

        internal void PublishEnergy() => OnEnergyChanged?.Invoke(Remaining);
    }
}
