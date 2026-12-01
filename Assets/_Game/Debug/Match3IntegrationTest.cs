using UnityEngine;
using Ulybograd.Core;

namespace Ulybograd.DebugTools
{
    public class Match3IntegrationTest : MonoBehaviour
    {
        private void Start()
        {
            GameManager game = GameManager.Instance;

            if (game == null)
            {
                Debug.LogError("GameManager not found");
                return;
            }

            game.Investigations.TryStart(
                "missing_smiles",
                game.Emulator.CurrentDate);

            Debug.Log("Coins: " + game.Wallet.Balance);
            Debug.Log("Energy: " + game.Energy);
            Debug.Log("XP: " + game.XP);

            var progress = game.Investigations
                .GetProgress("missing_smiles");

            if (progress != null)
            {
                Debug.Log("Clues: " +
                    string.Join(", ", progress.collectedClues));
            }

            Debug.Log("Active case: " +
                game.Investigations.ActiveInvestigation?.id);
        }
    }
}
