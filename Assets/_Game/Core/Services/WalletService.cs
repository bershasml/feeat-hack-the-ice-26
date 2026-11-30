using System;
using Ulybograd.Core.Data;

namespace Ulybograd.Core.Services
{
    // Сервис управления игровой валютой
    public class WalletService
    {
        // Ссылка на общие данные игрока
        private readonly PlayerData data;

        // Событие изменения баланса
        public event Action<int> OnBalanceChanged;

        public int Balance => data.coins;

        // Конструктор сервиса
        public WalletService(PlayerData data)
        {
            this.data = data;
        }

        // Начисление монет
        public void AddCoins(int amount)
        {
            if (amount <= 0)
                return;

            data.coins += amount;

            BalanceChanged();
        }

        // Проверка достаточности средств
        public bool CanAfford(int amount)
        {
            return amount > 0 && Balance >= amount;
        }

        public bool TrySpendCoins(int amount)
        {
            if (!CanAfford(amount))
                return false;

            data.coins -= amount;

            BalanceChanged();

            return true;
        }

        // Обновления изменения баланса
        private void BalanceChanged()
        {
            SaveService.Save(data);

            OnBalanceChanged?.Invoke(Balance);
        }
    }
}
