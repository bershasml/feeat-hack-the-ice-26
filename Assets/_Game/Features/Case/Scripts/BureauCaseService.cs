using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Ulybograd.Core.Data;
using Ulybograd.Core.Services;

namespace Ulybograd.Features.Case
{
    public sealed class BureauCaseService
    {
        public const int BonusAmount = 50;
        public const int BonusValidityDays = 30;
        public const int FreeGameCoins = 20;
        public const int FreeGameXp = 10;
        public const int ParkChallengeCoins = 40;
        public const int ParkChallengeXp = 20;
        public const int PartnerTarget = 2;

        public static IReadOnlyList<CaseShopItem> Catalog { get; } = Array.AsReadOnly(new[]
        {
            new CaseShopItem("desk_lamp", "Настольная лампа", "Тёплый свет для рабочего стола детектива.", 20),
            new CaseShopItem("bureau_plant", "Фикус", "Добавит зелени в кабинет Бюро.", 40),
            new CaseShopItem("detective_magnifier", "Лупа детектива", "Классическая лупа для доски улик.", 60)
        });

        public static CaseShopItem PartnerItem { get; } =
            new CaseShopItem("partner_mug", "Фирменная кружка кафе", "Подарок кафе за две раскрытые улики.", 0);

        private readonly PlayerData player;
        private readonly Func<PlayerData, bool> save;
        private readonly Func<DateTime> clock;

        public event Action Changed;
        public event Action EconomyChanged;
        public event Action<DateTime> PaymentAccepted;

        private BureauCaseData Progress => player.firstCase;
        private DateTime DeviceDate => clock().Date;
        private DateTime? SimulatedDate => ParseDay(Progress.simulatedDay);
        private DateTime CurrentWeek => StartOfWeek(Today);

        public CaseStage Stage => Progress.stage;
        public bool TutorialSeen => Progress.tutorialSeen;
        public string EquippedItemId => Progress.equippedItemId ?? "";
        public int MissionsCompleted => Stage >= CaseStage.RewardReady ? 2 : Stage >= CaseStage.ReturnToCase ? 1 : 0;
        public int PartnerProgress => MissionsCompleted;
        public int PaymentCount => ParseDay(Progress.secondPaymentDay).HasValue ? 2 : ParseDay(Progress.firstPaymentDay).HasValue ? 1 : 0;
        public DateTime Today
        {
            get
            {
                DateTime deviceDate = DeviceDate;
                return SimulatedDate is DateTime simulated && simulated > deviceDate ? simulated : deviceDate;
            }
        }
        public bool IsDemoDateActive => SimulatedDate > DeviceDate;
        public DateTime CurrentWeekEndsOn => CurrentWeek.AddDays(6);
        public DateTime? NextPaymentWeek => ParseDay(Progress.firstPaymentDay) is DateTime first ? StartOfWeek(first).AddDays(7) : (DateTime?)null;
        public DateTime DemoPaymentDate => Stage == CaseStage.SecondPayment && NextPaymentWeek is DateTime nextWeek && nextWeek > Today ? nextWeek : Today;
        public DateTime? LastPaymentDate => Progress.smilePaymentDays.Select(ParseDay).DefaultIfEmpty().Max();
        public bool HasPaidCurrentWeek => LastPaymentDate is DateTime last && StartOfWeek(last) == CurrentWeek;
        public DateTime? BonusExpiresOn => ParseDay(Progress.bonusExpiresDay);
        public int BonusBalance => Stage == CaseStage.Completed && BonusExpiresOn > Today ? BonusAmount : 0;
        public bool ParkChallengeCompletedThisWeek => Progress.parkChallengeWeek == DayKey(CurrentWeek);

        public int PaymentStreak
        {
            get
            {
                var paidWeeks = PaymentWeeks();
                DateTime week = CurrentWeek;
                if (!paidWeeks.Contains(week)) week = week.AddDays(-7);
                int streak = 0;
                while (paidWeeks.Contains(week))
                {
                    streak++;
                    week = week.AddDays(-7);
                }
                return streak;
            }
        }

        public int BestPaymentStreak
        {
            get
            {
                int run = 0;
                int best = 0;
                DateTime? previous = null;
                foreach (DateTime week in PaymentWeeks().OrderBy(date => date))
                {
                    run = previous?.AddDays(7) == week ? run + 1 : 1;
                    best = Math.Max(best, run);
                    previous = week;
                }
                return best;
            }
        }

        public BureauCaseService(PlayerData player, Func<PlayerData, bool> save, Func<DateTime> clock = null)
        {
            this.player = player ?? throw new ArgumentNullException(nameof(player));
            this.save = save ?? throw new ArgumentNullException(nameof(save));
            this.clock = clock ?? (() => DateTime.Today);
            player.firstCase = player.firstCase?.Copy() ?? new BureauCaseData();
        }

        public CaseResult AcceptInvitation() => Advance(CaseStage.Invitation, CaseStage.Intro);

        public CaseResult CompleteIntro()
        {
            if (Stage != CaseStage.Intro) return CaseResult.Unavailable;
            var next = player.CopyForCaseUpdate();
            next.firstCase.stage = CaseStage.Connect;
            return Award(next, FreeGameCoins, FreeGameXp);
        }

        public CaseResult ConnectSmilePayment()
        {
            if (Stage != CaseStage.Connect) return CaseResult.Unavailable;
            var next = player.CopyForCaseUpdate();
            next.firstCase.connectedDay = DayKey(Today);
            next.firstCase.stage = CaseStage.FirstPayment;
            return Commit(next);
        }

        public CaseResult SimulateNextPayment()
        {
            if (Stage != CaseStage.FirstPayment && Stage != CaseStage.SecondPayment)
                return CaseResult.Unavailable;
            return RegisterSmilePayment(DemoPaymentDate, true);
        }

        public CaseResult RegisterSmilePayment(DateTime date) => RegisterSmilePayment(date, false);

        private CaseResult RegisterSmilePayment(DateTime date, bool simulated)
        {
            date = date.Date;
            if (Stage < CaseStage.FirstPayment || !(ParseDay(Progress.connectedDay) is DateTime connected) ||
                date < connected || (!simulated && date > DeviceDate))
                return CaseResult.Unavailable;

            if (Stage == CaseStage.SecondPayment)
            {
                if (!(NextPaymentWeek is DateTime nextWeek)) return CaseResult.Unavailable;
                if (date < nextWeek) return CaseResult.SameWeek;
            }

            string day = DayKey(date);
            if (Progress.smilePaymentDays.Contains(day)) return CaseResult.AlreadyCompleted;

            var next = player.CopyForCaseUpdate(copyPaymentHistory: true);
            next.firstCase.smilePaymentDays.Add(day);
            if (simulated && date > Today) next.firstCase.simulatedDay = day;
            PaymentService.TryRecordDay(next, day);

            if (Stage == CaseStage.FirstPayment)
            {
                next.firstCase.firstPaymentDay = day;
                next.firstCase.stage = CaseStage.FirstMission;
            }
            else if (Stage == CaseStage.SecondPayment)
            {
                UnlockSecondMission(next, day);
            }

            CaseResult result = Commit(next);
            if (result == CaseResult.Saved) PaymentAccepted?.Invoke(date);
            return result;
        }

        public CaseResult CompleteMission(int number)
        {
            if (number == 1) return Advance(CaseStage.FirstMission, CaseStage.ReturnToCase);
            if (number == 2) return Advance(CaseStage.SecondMission, CaseStage.RewardReady);
            return CaseResult.Unavailable;
        }

        public CaseResult ResumeCase()
        {
            if (Stage != CaseStage.ReturnToCase) return CaseResult.Unavailable;
            var next = player.CopyForCaseUpdate();
            next.firstCase.stage = CaseStage.SecondPayment;
            DateTime? preexistingSecondPayment = Progress.smilePaymentDays.Select(ParseDay)
                .Where(date => date >= NextPaymentWeek).DefaultIfEmpty().Min();
            if (preexistingSecondPayment is DateTime date) UnlockSecondMission(next, DayKey(date));
            return Commit(next);
        }

        public CaseResult ClaimBonus()
        {
            if (Stage != CaseStage.RewardReady) return CaseResult.Unavailable;
            var next = player.CopyForCaseUpdate();
            next.firstCase.stage = CaseStage.Completed;
            next.firstCase.bonusExpiresDay = DayKey(Today.AddDays(BonusValidityDays));
            return Commit(next);
        }

        public CaseResult FinishTutorial()
        {
            if (TutorialSeen) return CaseResult.AlreadyCompleted;
            var next = player.CopyForCaseUpdate();
            next.firstCase.tutorialSeen = true;
            return Commit(next);
        }

        public CaseResult CompleteFreeGame(string puzzleId)
        {
            if (string.IsNullOrWhiteSpace(puzzleId)) return CaseResult.Unavailable;
            string day = DayKey(Today);
            if (string.CompareOrdinal(day, Progress.freeGamesDay) < 0 ||
                (day == Progress.freeGamesDay && Progress.rewardedFreeGames.Contains(puzzleId)))
                return CaseResult.AlreadyCompleted;
            var next = player.CopyForCaseUpdate();
            if (day != next.firstCase.freeGamesDay)
            {
                next.firstCase.freeGamesDay = day;
                next.firstCase.rewardedFreeGames.Clear();
            }
            next.firstCase.rewardedFreeGames.Add(puzzleId);
            return Award(next, FreeGameCoins, FreeGameXp);
        }

        public CaseResult CompleteParkChallenge()
        {
            string week = DayKey(CurrentWeek);
            if (string.CompareOrdinal(week, Progress.parkChallengeWeek) <= 0)
                return CaseResult.AlreadyCompleted;
            var next = player.CopyForCaseUpdate();
            next.firstCase.parkChallengeWeek = week;
            return Award(next, ParkChallengeCoins, ParkChallengeXp);
        }

        public bool OwnsItem(string itemId) =>
            !string.IsNullOrEmpty(itemId) && player.unlockedDecorations?.Contains(itemId) == true;

        public CaseResult BuyItem(string itemId)
        {
            CaseShopItem item = Catalog.FirstOrDefault(entry => entry.Id == itemId);
            if (item == null) return CaseResult.Unavailable;
            if (OwnsItem(item.Id)) return CaseResult.AlreadyOwned;
            if (player.coins < item.Price) return CaseResult.InsufficientCoins;
            var next = player.CopyForCaseUpdate();
            AddOwnedItem(next, item.Id);
            next.coins -= item.Price;
            return Commit(next);
        }

        public CaseResult EquipItem(string itemId)
        {
            if (!OwnsItem(itemId)) return CaseResult.Unavailable;
            if (EquippedItemId == itemId) return CaseResult.AlreadyCompleted;
            var next = player.CopyForCaseUpdate();
            next.firstCase.equippedItemId = itemId;
            return Commit(next);
        }

        public CaseResult ClaimPartnerItem()
        {
            if (OwnsItem(PartnerItem.Id)) return CaseResult.AlreadyOwned;
            if (PartnerProgress < PartnerTarget) return CaseResult.Unavailable;
            var next = player.CopyForCaseUpdate();
            AddOwnedItem(next, PartnerItem.Id);
            return Commit(next);
        }

        private CaseResult Advance(CaseStage from, CaseStage to)
        {
            if (Stage != from) return CaseResult.Unavailable;
            var next = player.CopyForCaseUpdate();
            next.firstCase.stage = to;
            return Commit(next);
        }

        private CaseResult Award(PlayerData next, int coins, int xp)
        {
            next.coins += coins;
            next.xp += xp;
            return Commit(next);
        }

        private CaseResult Commit(PlayerData next)
        {
            if (!save(next)) return CaseResult.SaveFailed;
            bool economyChanged = player.coins != next.coins || player.xp != next.xp;
            player.firstCase = next.firstCase;
            player.coins = next.coins;
            player.xp = next.xp;
            player.unlockedDecorations = next.unlockedDecorations;
            player.paymentDays = next.paymentDays;
            player.investigations = next.investigations;
            if (economyChanged) EconomyChanged?.Invoke();
            Changed?.Invoke();
            return CaseResult.Saved;
        }

        private static void AddOwnedItem(PlayerData next, string itemId)
        {
            next.unlockedDecorations = next.unlockedDecorations == null
                ? new List<string>()
                : new List<string>(next.unlockedDecorations);
            next.unlockedDecorations.Add(itemId);
        }

        private static void UnlockSecondMission(PlayerData next, string day)
        {
            next.firstCase.secondPaymentDay = day;
            next.firstCase.stage = CaseStage.SecondMission;
        }

        private HashSet<DateTime> PaymentWeeks() => new HashSet<DateTime>(
            Progress.smilePaymentDays.Select(ParseDay).Where(day => day.HasValue).Select(day => StartOfWeek(day.Value)));

        private static DateTime StartOfWeek(DateTime date) =>
            date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

        private static DateTime? ParseDay(string day) =>
            DateTime.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date)
                ? date
                : (DateTime?)null;

        private static string DayKey(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    public sealed class CaseShopItem
    {
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        public int Price { get; }

        internal CaseShopItem(string id, string name, string description, int price)
        {
            Id = id;
            Name = name;
            Description = description;
            Price = price;
        }
    }
}
