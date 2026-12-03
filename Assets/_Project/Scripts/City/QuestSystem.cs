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
            new Achievement("all_districts", "Весь Улыбоград", "Выполнить задание в каждом здании", 5, p => p.completedLocations.Count),
            new Achievement("ten_cases", "Опытный детектив", "Выполнить десять заданий", 10, p => p.completedQuests),
            new Achievement("three_gifts", "Частый гость", "Забрать бонус в три разных дня", 3, p => p.gifts)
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

        public QuestSystem(PlayerData player, Func<PlayerData, bool> save, Func<DateTime> today = null)
        {
            this.player = player ?? throw new ArgumentNullException(nameof(player));
            this.save = save ?? throw new ArgumentNullException(nameof(save));
            this.today = today ?? (() => DateTime.Today);
            player.cityProgress = player.cityProgress?.Copy() ?? new CityProgress();
        }

        public bool IsDone(CityLocation location) =>
            Progress.day == TodayKey && Progress.winsToday.Contains(location.ToString());

        public bool IsChestClaimed(CityLocation location) =>
            Progress.day == TodayKey && Progress.chestsToday.Contains(location.ToString());

        public int AchievementProgress(Achievement achievement) => Math.Min(achievement.Target, achievement.Count(Progress));

        public bool IsUnlocked(Achievement achievement) => Progress.achievements.Contains(achievement.Id);

        public Attempt Begin(CityLocation location)
        {
            if (active != null || (Energy <= 0 && !IsDone(location))) return null;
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

        private QuestOutcome Commit(PlayerData next)
        {
            foreach (Achievement achievement in Achievements)
            {
                if (next.cityProgress.achievements.Contains(achievement.Id) ||
                    achievement.Count(next.cityProgress) < achievement.Target) continue;
                next.cityProgress.achievements.Add(achievement.Id);
                next.cityProgress.pendingToasts.Add(achievement.Id);
            }

            if (!save(next)) return QuestOutcome.SaveFailed;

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
