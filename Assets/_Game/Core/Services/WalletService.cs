using System;
using Ulybograd.Core.Data;

namespace Ulybograd.Core.Services
{
    // Сервис управления игровой валютой
    public class WalletService
    {
        // Ссылка на общие данные игрока
        private readonly PlayerData data;

        private readonly Action<PlayerData> save;

        // Событие изменения баланса
        public event Action<int> OnBalanceChanged;

        public int Balance => data.coins;

        // Конструктор сервиса
        public WalletService(PlayerData data,
            Action<PlayerData> save = null)
        {
            this.data = data;
            this.save = save ?? SaveService.Save;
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

        internal bool TrySpendCoins(int amount, Func<PlayerData, bool> persist)
        {
            if (!CanAfford(amount))
            {
                return false;
            }

            data.coins -= amount;
            if (!persist(data))
            {
                data.coins += amount;
                return false;
            }

            PublishBalance();
            return true;
        }

        // Обновления изменения баланса
        private void BalanceChanged()
        {
            save(data);

            PublishBalance();
        }

        internal void PublishBalance() => OnBalanceChanged?.Invoke(Balance);
    }
}
