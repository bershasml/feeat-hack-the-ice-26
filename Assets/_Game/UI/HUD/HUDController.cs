using UnityEngine;
using TMPro;
using Ulybograd.Core;
using Ulybograd.Core.Services;

namespace Ulybograd.UI
{
    public class HUDController : MonoBehaviour
    {
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text energyText;
        [SerializeField] private TMP_Text xpText;
        [SerializeField] private TMP_Text rankText;

        private GameManager game;

        private void OnEnable()
        {
            game = GameManager.Instance;

            if (game == null)
            {
                Debug.LogError("GameManager not found");
                return;
            }

            game.Wallet.OnBalanceChanged += UpdateCoins;
            game.EnergySystem.OnEnergyChanged += UpdateEnergy;
            game.Experience.OnXpChanged += UpdateExperience;
            game.Rewards.OnRewardClaimed += Refresh;

            Refresh();
        }

        private void OnDisable()
        {
            if (game == null)
            {
                return;
            }

            game.Wallet.OnBalanceChanged -= UpdateCoins;
            game.EnergySystem.OnEnergyChanged -= UpdateEnergy;
            game.Experience.OnXpChanged -= UpdateExperience;
            game.Rewards.OnRewardClaimed -= Refresh;
        }

        private void Refresh()
        {
            UpdateCoins(game.Wallet.Balance);
            UpdateEnergy(game.Energy);
            UpdateExperience(game.XP);
        }

        private void UpdateCoins(int coins)
        {
            coinsText.text = coins.ToString();
        }

        private void UpdateEnergy(int energy)
        {
            energyText.text = $"{energy}/{EnergyService.MaxEnergy}";
        }

        private void UpdateExperience(int xp)
        {
            xpText.text = $"{xp} XP";
            rankText.text = game.Experience.Rank;
        }
    }
}
