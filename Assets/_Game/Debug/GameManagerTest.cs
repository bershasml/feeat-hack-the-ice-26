using UnityEngine;
using Ulybograd.Core;

namespace Ulybograd.DebugTools
{
    public class GameManagerTest : MonoBehaviour
    {
        private void Start()
        {
            GameManager game = GameManager.Instance;

            Debug.Log("Coins: " + game.Wallet.Balance);
            Debug.Log("Energy: " + game.Energy);
            Debug.Log("XP: " + game.XP);

            Debug.Log("Config found: " +
                (game.Investigations.GetConfig("missing_smiles") != null));
        }
    }
}
