using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DeloMiniGames;
using Ulybograd.Core.Data;
using Ulybograd.Core.Services;

namespace DeloUlybki.City
{
    public enum QuestOutcome { Saved, AlreadyDone, NoEnergy, Unavailable, SaveFailed }

    public sealed class QuestSystem
    {
        public const int QuestCoins = 20;
        public const int QuestXp = 10;
        public const int GiftCoins = 30;
        public const int ChestCoins = 15;

        // Геймификация: серии, челленджи и персональные награды.
        public const int ChallengeTarget = 5;
        public const int ChallengeCoins = 100;
        public const int ChallengeXp = 25;
        public const int CashbackCoins = 50;
        public const int SmileBonusBase = 100;
        public const int SmileBonusPerStreak = 25;
        public const int SmileBonusMax = 300;

        public sealed class Attempt
        {
            public CityLocation Location { get; }
            public string TaskId { get; }
            public string Day { get; }
            public MiniGameKind Game { get; }
            public bool Practice { get; }
            internal bool Rewarded { get; set; }

            internal Attempt(CityLocation location, string day, bool practice)
            {
                Location = location;
                Day = day;
                Practice = practice;
                Game = CityLocations.Get(location).Game;
                TaskId = day + "/" + location + "/" + Guid.NewGuid().ToString("N");
            }
        }

        public sealed class Achievement
        {
            public string Id { get; }
            public string Title { get; }
            public string Description { get; }
            public int Target { get; }
            internal Func<CityProgress, int> Count { get; }

            internal Achievement(string id, string title, string description, int target, Func<CityProgress, int> count)
            {
                Id = id;
                Title = title;
                Description = description;
                Target = target;
                Count = count;
            }
        }

        public static IReadOnlyList<Achievement> Achievements { get; } = Array.AsReadOnly(new[]
        {
            new Achievement("first_case", "Первое дело", "Выполнить задание", 1, p => p.completedQuests),
            new Achievement("first_payment", "Первая оплата", "Оплатить улыбкой", 1, p => p.bestStreak),
            new Achievement("all_districts", "Все локации Бюро", "Выполнить задание в каждом здании", 5, p => p.completedLocations.Count),
            new Achievement("ten_cases", "Опытный детектив", "Выполнить десять заданий", 10, p => p.completedQuests),
            new Achievement("three_gifts", "Частый гость", "Забрать бонус в три разных дня", 3, p => p.gifts),
            new Achievement("streak_3", "Три дня подряд", "Оплачивать улыбкой 3 дня подряд", 3, p => p.bestStreak),
            new Achievement("streak_7", "Неделя улыбок", "Оплачивать улыбкой 7 дней подряд", 7, p => p.bestStreak),
            new Achievement("level_4", "Уровень 4", "Достичь четвёртого уровня", 4, p => p.level),
            new Achievement("cashback_1", "Первый кэшбэк", "Забрать персональный кэшбэк", 1, p => p.cashbacks),
            new Achievement("challenge_1", "Победитель челленджа", "Закрыть недельный челлендж", 1, p => p.challengesWon)
        });

        private readonly PlayerData player;
        private readonly Func<PlayerData, bool> save;
        private readonly Func<DateTime> today;
        private Attempt active;

        public event Action Changed;
        public event Action EconomyChanged;
        public string Day => TodayKey;
        public int Energy => HasEnergyForDay ? player.energy : EnergyService.MaxEnergy;
        public int CompletedCount => Progress.achievements.Count(id => Achievements.Any(a => a.Id == id));
        public bool CanClaimGift => string.CompareOrdinal(Progress.lastGiftDay, TodayKey) < 0;
        public Achievement PendingAchievement => Achievements.FirstOrDefault(a => Progress.pendingToasts.Contains(a.Id));

        public int Streak => Progress.streak;
        // Счётчики для экрана профиля
        public int CompletedQuests => Progress.completedQuests;
        public int CasesSolved => player.investigations.Count(item => item.isCompleted);
        public int RewardsClaimed => Progress.gifts + Progress.cashbacks + Progress.challengesWon + CompletedCount
            + player.investigations.Count(item => item.rewardClaimed) + (player.demoRewardClaimed ? 1 : 0);
        public int BestStreak => Math.Max(Progress.bestStreak, Progress.streak);
        public int Level => 1 + Math.Max(0, player.xp) / 100;
        public int LevelProgress => Math.Max(0, player.xp) % 100;
        public int SmileBonus => Math.Min(SmileBonusMax, SmileBonusBase + Progress.streak * SmileBonusPerStreak);
        public int WeeklyChallengeProgress => Progress.weekStart == WeekKey ? Progress.weekPayments : 0;
        public bool CanClaimChallenge => WeeklyChallengeProgress >= ChallengeTarget && Progress.challengeClaimedWeek != WeekKey;
        public bool PaidToday => player.paymentDays.Contains(TodayKey);
        public bool CanClaimCashback => PaidToday && Progress.lastCashbackDay != TodayKey;

        private CityProgress Progress => player.cityProgress;
        private string TodayKey
        {
            get
            {
                string key = today().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                return string.CompareOrdinal(key, Progress.day) < 0 ? Progress.day : key;
            }
        }
        private bool HasEnergyForDay => string.CompareOrdinal(TodayKey, player.lastEnergyResetDay) <= 0;
        private string WeekKey
        {
            get
            {
                DateTime date = today().Date;
                int offset = ((int)date.DayOfWeek + 6) % 7;
                return date.AddDays(-offset).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }
        }

        public QuestSystem(PlayerData player, Func<PlayerData, bool> save, Func<DateTime> today = null)
        {
            this.player = player ?? throw new ArgumentNullException(nameof(player));
            this.save = save ?? throw new ArgumentNullException(nameof(save));
            this.today = today ?? (() => DateTime.Today);
            player.cityProgress = player.cityProgress?.Copy() ?? new CityProgress();
            RefreshPayments();
        }

        public bool IsDone(CityLocation location) =>
            Progress.day == TodayKey && Progress.winsToday.Contains(location.ToString());

        public bool IsChestClaimed(CityLocation location) =>
            Progress.day == TodayKey && Progress.chestsToday.Contains(location.ToString());

        public int AchievementProgress(Achievement achievement) => Math.Min(achievement.Target, achievement.Count(Progress));

        public bool IsUnlocked(Achievement achievement) => Progress.achievements.Contains(achievement.Id);

        public Attempt Begin(CityLocation location)
        {
            if (active != null || (Energy <= 0 && !IsDone(location) && CityLocations.Get(location).ClueId == null))
            {
                return null;
            }
            active = new Attempt(location, TodayKey, IsDone(location));
            return active;
        }

        public void End(Attempt attempt)
        {
            if (ReferenceEquals(active, attempt)) active = null;
        }

        public QuestOutcome Complete(Attempt attempt, MiniGameResult result)
        {
            if (attempt == null || !ReferenceEquals(active, attempt) || result == null ||
                result.TaskId != attempt.TaskId || result.Kind != attempt.Game || string.IsNullOrWhiteSpace(result.CaseId))
                return QuestOutcome.Unavailable;
            if (attempt.Practice || attempt.Rewarded) return QuestOutcome.AlreadyDone;
            if (IsDone(attempt.Location)) return QuestOutcome.AlreadyDone;
            if (Energy <= 0) return QuestOutcome.NoEnergy;

            var next = CopyForToday();
            string location = attempt.Location.ToString();
            next.cityProgress.winsToday.Add(location);
            if (!next.cityProgress.completedLocations.Contains(location)) next.cityProgress.completedLocations.Add(location);
            next.cityProgress.completedQuests++;
            next.energy--;
            next.coins += QuestCoins;
            next.xp += QuestXp;
            QuestOutcome outcome = Commit(next);
            if (outcome == QuestOutcome.Saved) attempt.Rewarded = true;
            return outcome;
        }

        public QuestOutcome ClaimGift()
        {
            if (!CanClaimGift) return QuestOutcome.AlreadyDone;
            var next = CopyForToday();
            next.cityProgress.lastGiftDay = next.cityProgress.day;
            next.cityProgress.gifts++;
            next.coins += GiftCoins;
            return Commit(next);
        }

        public QuestOutcome ClaimChest(CityLocation location)
        {
            if (IsChestClaimed(location)) return QuestOutcome.AlreadyDone;
            if (!IsDone(location)) return QuestOutcome.Unavailable;
            var next = CopyForToday();
            next.cityProgress.chestsToday.Add(location.ToString());
            next.coins += ChestCoins;
            return Commit(next);
        }

        /// <summary>Награда за недельный челлендж: 5 оплат улыбкой за неделю.</summary>
        public QuestOutcome ClaimChallenge()
        {
            if (!CanClaimChallenge) return QuestOutcome.AlreadyDone;
            var next = CopyForToday();
            next.cityProgress.challengeClaimedWeek = WeekKey;
            next.cityProgress.challengesWon++;
            next.coins += ChallengeCoins;
            next.xp += ChallengeXp;
            return Commit(next);
        }

        /// <summary>Персональный кэшбэк: доступен раз в день.</summary>
        public QuestOutcome ClaimCashback()
        {
            if (!CanClaimCashback) return QuestOutcome.AlreadyDone;
            var next = CopyForToday();
            next.cityProgress.lastCashbackDay = TodayKey;
            next.cityProgress.cashbacks++;
            next.coins += CashbackCoins;
            return Commit(next);
        }

        public void RefreshPayments()
        {
            DateTime previous = DateTime.MinValue;
            DateTime current = today().Date;
            string week = WeekKey;
            int run = 0;
            var progress = Progress;
            progress.bestStreak = 0;
            progress.weekStart = week;
            progress.weekPayments = 0;
            foreach (string key in player.paymentDays.Distinct().OrderBy(day => day, StringComparer.Ordinal))
            {
                if (!DateTime.TryParseExact(key, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date) || date > current)
                {
                    continue;
                }

                run = (date - previous).Days == 1 ? run + 1 : 1;
                previous = date;
                progress.bestStreak = Math.Max(progress.bestStreak, run);
                if (string.CompareOrdinal(key, week) >= 0)
                {
                    progress.weekPayments++;
                }
            }
            progress.streak = (current - previous).Days <= 1 ? run : 0;

            foreach (var item in Achievements)
            {
                bool paymentBased = item.Id == "first_payment" || item.Id == "streak_3" || item.Id == "streak_7";
                if (paymentBased && item.Count(progress) < item.Target)
                {
                    progress.achievements.Remove(item.Id);
                    progress.pendingToasts.Remove(item.Id);
                }
            }

            UpdateAchievements(player);
            Changed?.Invoke();
        }

        public void MarkToastShown(Achievement achievement)
        {
            if (achievement == null || !Progress.pendingToasts.Contains(achievement.Id)) return;
            var next = player.CopyForCityUpdate();
            next.cityProgress.pendingToasts.Remove(achievement.Id);
            Commit(next);
        }

        private PlayerData CopyForToday()
        {
            var next = player.CopyForCityUpdate();
            string key = TodayKey;
            if (next.cityProgress.day != key)
            {
                next.cityProgress.day = key;
                next.cityProgress.winsToday.Clear();
                next.cityProgress.chestsToday.Clear();
            }
            if (string.CompareOrdinal(key, next.lastEnergyResetDay) > 0)
            {
                next.lastEnergyResetDay = key;
                next.energy = EnergyService.MaxEnergy;
            }
            return next;
        }

        private static void UpdateAchievements(PlayerData next)
        {
            next.cityProgress.level = 1 + Math.Max(0, next.xp) / 100;
            foreach (Achievement achievement in Achievements)
            {
                if (next.cityProgress.achievements.Contains(achievement.Id) ||
                    achievement.Count(next.cityProgress) < achievement.Target)
                {
                    continue;
                }
                next.cityProgress.achievements.Add(achievement.Id);
                next.cityProgress.pendingToasts.Add(achievement.Id);
            }
        }

        private QuestOutcome Commit(PlayerData next)
        {
            UpdateAchievements(next);
            if (!save(next))
            {
                return QuestOutcome.SaveFailed;
            }

            bool economyChanged = player.coins != next.coins || player.xp != next.xp || player.energy != next.energy;
            player.cityProgress = next.cityProgress;
            player.coins = next.coins;
            player.xp = next.xp;
            player.energy = next.energy;
            player.lastEnergyResetDay = next.lastEnergyResetDay;
            if (economyChanged) EconomyChanged?.Invoke();
            Changed?.Invoke();
            return QuestOutcome.Saved;
        }
    }
}
