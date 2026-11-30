using UnityEngine;
using UnityEngine.SceneManagement;
using Ulybograd.Core.Data;
using Ulybograd.Core.Services;
using Ulybograd.Features.Investigations;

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

        public int XP => data.xp;
        public int Energy => data.energy;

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

            Investigations = new InvestigationService(
                data, investigationConfigs);

            Rewards = new RewardService(
                data, Wallet, Investigations);

            Debug.Log("GameManager initialized");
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
                Instance = null;
            }
        }
    }
}
