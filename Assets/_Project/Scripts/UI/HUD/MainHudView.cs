using TMPro;
using UnityEngine;
using Ulybograd.Core;
using Ulybograd.Core.Services;

namespace DeloUlybki.UI.HUD
{
    /// <summary>
    /// HUD adapter for the new Main screen.
    /// Binds to legacy GameManager services when they are present.
    /// Keeps UI code isolated from service implementation details.
    /// </summary>
    public class MainHudView : MonoBehaviour
    {
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text energyText;
        [SerializeField] private TMP_Text xpText;
        [SerializeField] private TMP_Text rankText;

        private GameManager game;
        private bool subscribed;

        public void BindCityLabels(TMP_Text energy, TMP_Text xp)
        {
            energyText = energy;
            xpText = xp;
            TryBind();
        }

        private void OnEnable()
        {
            TryBind();
        }

        private void Update()
        {
            if (!subscribed)
            {
                TryBind();
            }
        }

        private void OnDisable()
        {
            Unbind();
        }

        private void TryBind()
        {
            game = GameManager.Instance;
            if (game == null)
            {
                RenderPlaceholder();
                return;
            }

            if (!subscribed)
            {
                game.Wallet.OnBalanceChanged += UpdateCoins;
                game.EnergySystem.OnEnergyChanged += UpdateEnergy;
                game.Experience.OnXpChanged += UpdateExperience;
                if (game.Rewards != null)
                {
                    game.Rewards.OnRewardClaimed += Refresh;
                }

                subscribed = true;
            }

            Refresh();
        }

        private void Unbind()
        {
            if (!subscribed || game == null)
            {
                subscribed = false;
                game = null;
                return;
            }

            game.Wallet.OnBalanceChanged -= UpdateCoins;
            game.EnergySystem.OnEnergyChanged -= UpdateEnergy;
            game.Experience.OnXpChanged -= UpdateExperience;
            if (game.Rewards != null)
            {
                game.Rewards.OnRewardClaimed -= Refresh;
            }

            subscribed = false;
            game = null;
        }

        private void Refresh()
        {
            if (game == null)
            {
                RenderPlaceholder();
                return;
            }

            UpdateCoins(game.Wallet.Balance);
            UpdateEnergy(game.EnergySystem.Remaining);
            UpdateExperience(game.Experience.TotalXp);
        }

        private void UpdateCoins(int coins)
        {
            if (coinsText != null) coinsText.text = coins.ToString();
        }

        private void UpdateEnergy(int energy)
        {
            if (energyText != null) energyText.text = $"{energy}/{EnergyService.MaxEnergy}";
        }

        private void UpdateExperience(int xp)
        {
            if (xpText != null) xpText.text = xp.ToString();
            if (rankText != null && game != null) rankText.text = game.Experience.Rank;
        }

        private void RenderPlaceholder()
        {
            if (coinsText != null) coinsText.text = "-";
            if (energyText != null) energyText.text = "-";
            if (xpText != null) xpText.text = "-";
            if (rankText != null) rankText.text = "-";
        }
    }
}
