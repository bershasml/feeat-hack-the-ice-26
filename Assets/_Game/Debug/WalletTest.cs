
using UnityEngine;
using Ulybograd.Core.Data;
using Ulybograd.Core.Services;

namespace Ulybograd.DebugTools
{
    public class WalletTest : MonoBehaviour
    {
        private void Start()
        {
            PlayerData data = new PlayerData();

            WalletService wallet = new WalletService(data);

            wallet.OnBalanceChanged += ShowBalance;

            wallet.AddCoins(100);
            wallet.AddCoins(50);

            Debug.Log(wallet.TrySpendCoins(70));

            Debug.Log(wallet.TrySpendCoins(200));

            wallet.AddCoins(-100);

            Debug.Log("Final balance: " + wallet.Balance);

            wallet.OnBalanceChanged -= ShowBalance;
        }

        private void ShowBalance(int balance)
        {
            Debug.Log("Balance changed: " + balance);
        }
    }
}
