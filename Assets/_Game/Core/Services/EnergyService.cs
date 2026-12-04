using System;
using Ulybograd.Core.Data;

namespace Ulybograd.Core.Services
{
    public class EnergyService
    {
        private readonly PlayerData data;
        private readonly Action<PlayerData> save;

        public const int MaxEnergy = 5;

        public event Action<int> OnEnergyChanged;

        public int Remaining => data.energy;

        public EnergyService(PlayerData data,
            Action<PlayerData> save = null)
        {
            this.data = data;
            this.save = save ?? SaveService.Save;
        }

        public bool TryConsume(int amount = 1)
        {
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
