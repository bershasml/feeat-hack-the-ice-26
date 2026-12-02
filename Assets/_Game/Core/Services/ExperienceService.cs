using System;
using Ulybograd.Core.Data;

namespace Ulybograd.Core.Services
{
    public class ExperienceService
    {
        private readonly PlayerData data;
        private readonly Action<PlayerData> save;

        public event Action<int> OnXpChanged;

        public int TotalXp => data.xp;

        public string Rank
        {
            get
            {
                if (TotalXp >= 1000)
                {
                    return "Эксперт";
                }

                if (TotalXp >= 600)
                {
                    return "Старший детектив";
                }

                if (TotalXp >= 300)
                {
                    return "Детектив";
                }

                if (TotalXp >= 100)
                {
                    return "Следователь";
                }

                return "Стажёр";
            }
        }

        public ExperienceService(PlayerData data,
            Action<PlayerData> save = null)
        {
            this.data = data;
            this.save = save ?? SaveService.Save;
        }

        public void AddXp(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            data.xp += amount;

            save(data);

            PublishXp();
        }

        internal void PublishXp() => OnXpChanged?.Invoke(TotalXp);
    }
}
