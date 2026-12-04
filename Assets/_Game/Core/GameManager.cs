using System;
using DeloUlybki.City;
using Ulybograd.Core.Data;
using Ulybograd.Core.Services;
using Ulybograd.Features.Investigations;
using Ulybograd.Features.Payments;
using Ulybograd.Features.Notifications;
using UnityEngine;
using UnityEngine.SceneManagement;
using Ulybograd.Features.Dialogue;
using Ulybograd.Features.City;

namespace Ulybograd.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField]
        private InvestigationConfig[] investigationConfigs;

        [SerializeField] private DialogueConfig investigationIntro;
        public DialogueConfig InvestigationIntro => investigationIntro;

        private PlayerData data;

        public WalletService Wallet { get; private set; }
        public PaymentService Payments { get; private set; }
        public InvestigationService Investigations { get; private set; }
        public RewardService Rewards { get; private set; }
        public EnergyService EnergySystem { get; private set; }
        public ExperienceService Experience { get; private set; }
        public PaymentEmulator Emulator { get; private set; }
        public DialogueService Dialogue { get; private set; }
        public CityService City { get; private set; }
        public DecorationService Decorations { get; private set; }
        public QuestSystem Quests { get; private set; }
        public BureauNotifications Notifications { get; private set; }
        public BackendService Backend { get; private set; }
        private float nextRouteCheck;

        public bool HasSeenOnboarding => data.onboardingSeen;
        public bool IsSmilePayConnected => data.smilePayConnected || Payments.TotalPaymentDays > 0;
        public bool ReturningFromArchive { get; private set; }

        public bool FinishOnboarding()
        {
            if (data.onboardingSeen)
            {
                return true;
            }
            data.onboardingSeen = true;
            if (SaveService.TrySave(data))
            {
                return true;
            }
            data.onboardingSeen = false;
            return false;
        }

        public bool ConnectSmilePay()
        {
            if (IsSmilePayConnected)
            {
                return true;
            }
            data.smilePayConnected = true;
            if (SaveService.TrySave(data))
            {
                return true;
            }
            data.smilePayConnected = false;
            return false;
        }

        public void OpenArchive()
        {
            ReturningFromArchive = true;
            SceneManager.LoadScene("Memory");
        }

        public bool ConsumeArchiveReturn()
        {
            bool returning = ReturningFromArchive;
            ReturningFromArchive = false;
            return returning;
        }

        public int XP => Experience.TotalXp;
        public int Energy => EnergySystem.Remaining;

        private void Awake()
        {
            // Защита от дублирования GameManager
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            Initialize();
        }

        private void Initialize()
        {
            data = SaveService.Load();

            Wallet = new WalletService(data);
            Decorations = new DecorationService(data, Wallet,
                Resources.Load<DecorationCatalog>("DecorationCatalog"), SaveService.TrySave);
            Payments = new PaymentService(data);
            Emulator = new PaymentEmulator(Payments, data);

            Investigations = new InvestigationService(
                data, investigationConfigs);

            Rewards = new RewardService(
                data, Wallet, Investigations);

            Debug.Log("GameManager initialized");

            EnergySystem = new EnergyService(data, today: () => Emulator.CurrentDate);
            Experience = new ExperienceService(data);

            EnergySystem.RefreshDailyEnergy();
            Quests = new QuestSystem(data, SaveService.TrySave, () => Emulator.CurrentDate);
            Payments.OnPaymentRegistered += HandlePayment;
            Emulator.OnDateChanged += HandleDay;
            Quests.EconomyChanged += PublishCityEconomy;

            Dialogue = new DialogueService();

            Dialogue.OnDialogueCompleted += HandleDialogueCompleted;

            City = new CityService(
                Investigations, investigationConfigs);
            Notifications = new BureauNotifications(this);
            Backend = gameObject.AddComponent<BackendService>();
            Backend.Initialize(data);
        }

        private void Start()
        {
            Notifications.OnActivity();
            if (SceneManager.GetActiveScene().name == "Bootstrap")
            {
                SceneManager.LoadScene("Main");
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                if (Dialogue != null)
                {
                    Dialogue.OnDialogueCompleted -= HandleDialogueCompleted;
                }
                if (Quests != null)
                {
                    Quests.EconomyChanged -= PublishCityEconomy;
                    Payments.OnPaymentRegistered -= HandlePayment;
                    Emulator.OnDateChanged -= HandleDay;
                }
                Notifications?.Dispose();
                Instance = null;
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && Instance == this)
            {
                EnergySystem?.RefreshDailyEnergy();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            Notifications?.OnActivity();
        }

        private void Update()
        {
            if (Notifications == null || !Notifications.Available || !Application.isFocused ||
                Time.unscaledTime < nextRouteCheck)
            {
                return;
            }
            nextRouteCheck = Time.unscaledTime + .5f;
            Notifications.PollRoute();
            if (Notifications.PendingRoute != NotificationRoute.None &&
                SceneManager.GetActiveScene().name != "App" &&
                Application.CanStreamedLevelBeLoaded("App"))
            {
                SceneManager.LoadScene("App");
            }
        }

        private void HandlePayment(string day)
        {
            Quests.RefreshPayments();
        }

        private void HandleDay(DateTime date)
        {
            EnergySystem.RefreshDailyEnergy(date);
            Quests.RefreshPayments();
        }

        private void PublishCityEconomy()
        {
            Wallet.PublishBalance();
            Experience.PublishXp();
            EnergySystem.PublishEnergy();
        }

        public bool TryRewardMiniGame()
        {
            if (!EnergySystem.TryConsume())
            {
                return false;
            }

            Wallet.AddCoins(20);
            Experience.AddXp(10);

            return true;
        }

        private void HandleDialogueCompleted(DialogueConfig config)
        {
            if (!string.IsNullOrEmpty(config.investigationIdToStart))
            {
                Investigations.TryStart(
                    config.investigationIdToStart,
                    Emulator.CurrentDate);
            }
        }
    }
}
