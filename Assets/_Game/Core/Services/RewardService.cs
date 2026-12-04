using System;
using System.Globalization;
using System.Collections.Generic;
using Ulybograd.Core.Data;
using Ulybograd.Features.Investigations;

namespace Ulybograd.Core.Services
{
    public class RewardService
    {
        private readonly PlayerData data;
        private readonly WalletService wallet;
        private readonly InvestigationService investigations;
        private readonly Action<PlayerData> save;

        public const int DemoRewardAmount = 50;
        public const int DemoRequiredDays = 3;
        public const int DemoDurationDays = 14;
        public const int DemoStreakRuleVersion = 2;
        public const string DemoInvestigationId = "missing_smiles";

        public event Action OnRewardClaimed;

        public int DemoBonusBalance =>
            data.demoRewardClaimed ? DemoRewardAmount : 0;

        public RewardService(
            PlayerData data,
            WalletService wallet,
            InvestigationService investigations,
            Action<PlayerData> save = null)
        {
            this.data = data;
            this.wallet = wallet;
            this.investigations = investigations;
            this.save = save;
        }

        // Проверка награды за раскрытое дело
        public bool CanClaimInvestigationReward(string id)
        {
            InvestigationData progress =
                investigations.GetProgress(id);

            InvestigationConfig config =
                investigations.GetConfig(id);

            return progress != null &&
                config != null &&
                progress.isCompleted &&
                !progress.rewardClaimed;
        }

        public bool TryClaimInvestigationReward(string id)
        {
            if (!CanClaimInvestigationReward(id))
            {
                return false;
            }

            InvestigationData progress =
                investigations.GetProgress(id);

            InvestigationConfig config =
                investigations.GetConfig(id);

            if (config.rewardCoins < 0 || config.rewardXp < 0)
            {
                return false;
            }

            progress.rewardClaimed = true;
            data.xp += config.rewardXp;

            data.coins += config.rewardCoins;
            if (!SaveService.TryPersist(data, save))
            {
                progress.rewardClaimed = false;
                data.xp -= config.rewardXp;
                data.coins -= config.rewardCoins;
                return false;
            }

            wallet.PublishBalance();
            OnRewardClaimed?.Invoke();

            return true;
        }

        public int GetDemoPaymentStreak()
        {
            InvestigationData progress =
                investigations.GetProgress(DemoInvestigationId);

            if (progress == null)
            {
                return 0;
            }

            if (!TryParseDate(progress.startedOn, out DateTime start))
            {
                return 0;
            }

            var validDays = new SortedSet<DateTime>();
            foreach (string day in data.paymentDays)
            {
                if (TryParseDate(day, out DateTime date) &&
                    (date - start).Days >= 0 && (date - start).Days < DemoDurationDays)
                {
                    validDays.Add(date);
                }
            }

            int best = 0;
            int streak = 0;
            DateTime? previous = null;
            foreach (DateTime date in validDays)
            {
                streak = previous.HasValue && (date - previous.Value).Days == 1 ? streak + 1 : 1;
                best = Math.Max(best, streak);
                previous = date;
            }
            return best;
        }

        public bool CanClaimDemoReward()
        {
            InvestigationData progress =
                investigations.GetProgress(DemoInvestigationId);

            return !data.demoRewardClaimed &&
                progress != null &&
                progress.isCompleted &&
                GetDemoPaymentStreak() >= DemoRequiredDays;
        }

        public bool TryClaimDemoReward()
        {
            if (!CanClaimDemoReward())
            {
                return false;
            }

            int previousRule = data.demoRewardClaimRule;
            data.demoRewardClaimed = true;
            data.demoRewardClaimRule = DemoStreakRuleVersion;

            if (!SaveService.TryPersist(data, save))
            {
                data.demoRewardClaimed = false;
                data.demoRewardClaimRule = previousRule;
                return false;
            }

            OnRewardClaimed?.Invoke();

            return true;
        }

        private bool TryParseDate(string value, out DateTime date)
        {
            return DateTime.TryParseExact(
                value,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out date);
        }
    }
}
