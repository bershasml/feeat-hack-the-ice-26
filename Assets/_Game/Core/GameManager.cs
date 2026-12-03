using System;
using DeloUlybki.City;
using Ulybograd.Core.Data;
using Ulybograd.Core.Services;
using Ulybograd.Features.Case;
using Ulybograd.Features.Investigations;
using Ulybograd.Features.Payments;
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
        public QuestSystem Quests { get; private set; }
        public BureauCaseService FirstCase { get; private set; }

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
            Payments = new PaymentService(data);
            Emulator = new PaymentEmulator(Payments, DateTime.Today);

            Investigations = new InvestigationService(
                data, investigationConfigs);

            Rewards = new RewardService(
                data, Wallet, Investigations);

            Debug.Log("GameManager initialized");

            EnergySystem = new EnergyService(data);
            Experience = new ExperienceService(data);

            EnergySystem.RefreshDailyEnergy();
            Quests = new QuestSystem(data, SaveService.TrySave);
            Quests.EconomyChanged += PublishCityEconomy;
            FirstCase = new BureauCaseService(data, SaveService.TrySave);
            FirstCase.EconomyChanged += PublishCityEconomy;

            Dialogue = new DialogueService();

            Dialogue.OnDialogueCompleted += HandleDialogueCompleted;

            City = new CityService(
                Investigations, investigationConfigs);
        }

        private void Start()
        {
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
                if (Quests != null) Quests.EconomyChanged -= PublishCityEconomy;
                if (FirstCase != null) FirstCase.EconomyChanged -= PublishCityEconomy;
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
