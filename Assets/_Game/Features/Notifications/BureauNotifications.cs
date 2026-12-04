using System;
using System.Globalization;
using UnityEngine;
using Ulybograd.Core;
using Ulybograd.Core.Data;
using Ulybograd.Core.Services;

namespace Ulybograd.Features.Notifications
{
    public enum NotificationRoute { None, Home, Case, Benefit, Puzzles, Cabinet }

    [Serializable]
    public sealed class NativeBureauState
    {
        public int schemaVersion = 1;
        public string caseKey;
        public string virtualDay;
        public int coins;
        public int energy;
        public int xp;
        public int clues;
        public int requiredClues;
        public int requiredPaymentDays;
        public int requiredPromoPaymentDays;
        public int ownedDecorations;
        public int installedDecorations;
        public int paymentDays;
        public int promoPaymentStreak;
        public int promoDaysRemaining;
        public bool promoNeedsPayment;
        public bool caseCompleted;
        public bool rewardReady;
        public bool demoRewardReady;
        public int demoBonusBalance;
    }

    public sealed class BureauNotifications : IDisposable
    {
        private const string EnabledKey = "bureau.notifications.enabled";
        private const string PermissionName = "android.permission.POST_NOTIFICATIONS";

        private readonly GameManager game;
        private readonly INotificationBridge bridge;
        private string publishedJson;
        private bool publishedEnabled;
        private string pendingTicket;
        public bool Available => bridge.Available;
        public bool Enabled => PlayerPrefs.GetInt(EnabledKey, 0) != 0;
        public bool Allowed => bridge.Allowed;
        public NotificationRoute PendingRoute { get; private set; }
        public event Action SettingsChanged;

        internal BureauNotifications(GameManager game, INotificationBridge bridge = null)
        {
            this.game = game;
            this.bridge = bridge ?? new AndroidNotificationBridge();
            game.Payments.OnPaymentRegistered += OnPayment;
            game.Investigations.OnClueCollected += OnClue;
            game.Investigations.OnInvestigationChanged += OnInvestigationChanged;
            game.Rewards.OnRewardClaimed += Sync;
            game.Decorations.Changed += Sync;
            game.Emulator.OnDateChanged += OnDay;
            game.Wallet.OnBalanceChanged += OnBalance;
            game.EnergySystem.OnEnergyChanged += OnBalance;
            game.Experience.OnXpChanged += OnBalance;
        }

        public bool SetEnabled(bool enabled)
        {
            if (!Available)
            {
                return false;
            }

            PlayerPrefs.SetInt(EnabledKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            if (!enabled)
            {
                bridge.Disable();
                PollRoute();
            }
            Publish();
#if UNITY_ANDROID && !UNITY_EDITOR
            if (enabled && bridge.NeedsPermission &&
                !UnityEngine.Android.Permission.HasUserAuthorizedPermission(PermissionName))
            {
                var callbacks = new UnityEngine.Android.PermissionCallbacks();
                callbacks.PermissionGranted += OnPermissionResult;
                callbacks.PermissionDenied += OnPermissionResult;
                UnityEngine.Android.Permission.RequestUserPermission(PermissionName, callbacks);
            }
#endif
            SettingsChanged?.Invoke();
            return true;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void OnPermissionResult(string permission)
        {
            Publish(force: true);
            SettingsChanged?.Invoke();
        }
#endif

        public bool SendTest() => Enabled && bridge.Test();
        public void OpenSystemSettings() => bridge.OpenSystemSettings();
        public bool RequestPinWidget() => Available && bridge.RequestPinWidget();

        public void OnActivity()
        {
            Publish(true);
            PollRoute();
            SettingsChanged?.Invoke();
        }

        public void PollRoute()
        {
            if (!Available)
            {
                return;
            }
            pendingTicket = bridge.PeekRoute() ?? "";
            int separator = pendingTicket.IndexOf('|');
            string target = separator < 0 ? pendingTicket : pendingTicket.Substring(0, separator);
            PendingRoute = target switch
            {
                "home" => NotificationRoute.Home,
                "case" => NotificationRoute.Case,
                "benefit" => NotificationRoute.Benefit,
                "puzzles" => NotificationRoute.Puzzles,
                "cabinet" => NotificationRoute.Cabinet,
                _ => NotificationRoute.None
            };
        }

        public NotificationRoute TakeRoute()
        {
            var route = PendingRoute;
            if (route != NotificationRoute.None)
            {
                bridge.AcknowledgeRoute(pendingTicket);
            }
            PendingRoute = NotificationRoute.None;
            pendingTicket = null;
            return route;
        }

        public NativeBureauState Capture()
        {
            string id = RewardService.DemoInvestigationId;
            InvestigationData investigation = game.Investigations.GetProgress(id);
            var config = game.Investigations.GetConfig(id);
            DateTime virtualDay = game.Emulator.CurrentDate;
            int remaining = 0;
            if (DateTime.TryParseExact(investigation?.startedOn, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateTime start))
            {
                remaining = Math.Max(0, (start.AddDays(RewardService.DemoDurationDays) - virtualDay).Days);
            }

            int promoStreak = game.Rewards.GetDemoPaymentStreak();
            return new NativeBureauState
            {
                caseKey = investigation == null ? "" : investigation.id + ":" + investigation.startedOn,
                virtualDay = virtualDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                coins = game.Wallet.Balance,
                energy = game.Energy,
                xp = game.XP,
                clues = investigation?.collectedClues.Count ?? 0,
                requiredClues = config?.requiredClueIds?.Length ?? 0,
                requiredPaymentDays = config?.requiredPaymentDays ?? RewardService.DemoRequiredDays,
                requiredPromoPaymentDays = RewardService.DemoRequiredDays,
                ownedDecorations = game.Decorations.OwnedCount,
                installedDecorations = game.Decorations.InstalledCount,
                paymentDays = investigation?.paymentDays.Count ?? 0,
                promoPaymentStreak = promoStreak,
                promoDaysRemaining = remaining,
                promoNeedsPayment = investigation != null && game.Rewards.DemoBonusBalance == 0 &&
                    remaining > 0 && promoStreak < RewardService.DemoRequiredDays,
                caseCompleted = investigation?.isCompleted ?? false,
                rewardReady = game.Rewards.CanClaimInvestigationReward(id),
                demoRewardReady = game.Rewards.CanClaimDemoReward(),
                demoBonusBalance = game.Rewards.DemoBonusBalance
            };
        }

        private void Publish(bool activity = false, bool force = false)
        {
            if (!Available)
            {
                return;
            }

            string json = JsonUtility.ToJson(Capture());
            bool enabled = Enabled;
            if (activity || force || json != publishedJson || enabled != publishedEnabled)
            {
                bridge.Publish(json, enabled, activity);
                publishedJson = json;
                publishedEnabled = enabled;
            }
        }

        private void OnPayment(string day)
        {
            Publish();
            if (Enabled && Available)
            {
                bridge.Post("payment:" + day, "Демооплата в журнале, энергия пополнена. Следи за серией в «Бонусах».", "benefit");
            }
            NotifyReward();
        }

        private void OnClue(string caseId, string clue)
        {
            if (!Enabled || !Available)
            {
                return;
            }
            var progress = game.Investigations.GetProgress(caseId);
            bridge.Post("clue:" + caseId + ":" + progress?.startedOn + ":" + clue,
                "Новая улика в папке дела. Открой расследование и сверь зацепки.", "case");
        }

        private void OnInvestigationChanged()
        {
            Publish();
            NotifyReward();
        }

        private void NotifyReward()
        {
            if (!Enabled || !Available)
            {
                return;
            }
            var state = Capture();
            if (state.rewardReady || state.demoRewardReady)
            {
                string text = state.demoRewardReady
                    ? "Дело раскрыто, серия собрана. Тестовые бонусы Спасибо ждут в «Бонусах»."
                    : "Дело раскрыто. Забери монеты и опыт в папке расследования.";
                string key = "reward:" + state.caseKey + (state.demoRewardReady ? ":promo" : "");
                bridge.Post(key, text, state.demoRewardReady ? "benefit" : "case");
            }
        }

        private void Sync() => Publish();
        private void OnDay(DateTime date) => Publish();
        private void OnBalance(int amount) => Publish();

        public void Dispose()
        {
            game.Payments.OnPaymentRegistered -= OnPayment;
            game.Investigations.OnClueCollected -= OnClue;
            game.Investigations.OnInvestigationChanged -= OnInvestigationChanged;
            game.Rewards.OnRewardClaimed -= Sync;
            game.Decorations.Changed -= Sync;
            game.Emulator.OnDateChanged -= OnDay;
            game.Wallet.OnBalanceChanged -= OnBalance;
            game.EnergySystem.OnEnergyChanged -= OnBalance;
            game.Experience.OnXpChanged -= OnBalance;
        }
    }
}
