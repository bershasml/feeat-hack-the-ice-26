using System;
using System.Collections.Generic;
using System.Linq;
using Ulybograd.Core.Data;
using Ulybograd.Core.Services;

namespace Ulybograd.Features.City
{
    public enum DecorationResult { Saved, AlreadyOwned, InsufficientFunds, Unavailable, SaveFailed }

    public sealed class DecorationService
    {
        private readonly PlayerData player;
        private readonly WalletService wallet;
        private readonly Func<PlayerData, bool> save;

        public IReadOnlyList<DecorationItem> Items { get; }
        public int OwnedCount => Items.Count(item => Owns(item.Id));
        public int InstalledCount => Items.Count(item => IsInstalled(item.Id));
        public event Action Changed;
        public bool NeedsPlacementTip => !player.decorationPlaced && Items.Any(item => Owns(item.Id));

        public DecorationService(PlayerData player, WalletService wallet, DecorationCatalog catalog,
            Func<PlayerData, bool> save)
        {
            this.player = player;
            this.wallet = wallet;
            this.save = save;
            player.unlockedDecorations ??= new List<string>();
            player.installedDecorations ??= new List<string>();
            Items = (catalog?.Items ?? Array.Empty<DecorationItem>())
                .Where(item => item != null && !string.IsNullOrWhiteSpace(item.Id) && item.Price > 0)
                .GroupBy(item => item.Id, StringComparer.Ordinal)
                .Select(group => group.First())
                .ToArray();
        }

        public bool Owns(string id) => player.unlockedDecorations.Contains(id);
        public bool IsInstalled(string id) => player.installedDecorations.Contains(id);

        public DecorationResult Buy(string id)
        {
            var item = Items.FirstOrDefault(entry => entry.Id == id);
            if (item == null)
            {
                return DecorationResult.Unavailable;
            }
            if (Owns(id))
            {
                return DecorationResult.AlreadyOwned;
            }
            if (!wallet.CanAfford(item.Price))
            {
                return DecorationResult.InsufficientFunds;
            }

            player.unlockedDecorations.Add(id);
            if (!wallet.TrySpendCoins(item.Price, save))
            {
                player.unlockedDecorations.Remove(id);
                return DecorationResult.SaveFailed;
            }
            Changed?.Invoke();
            return DecorationResult.Saved;
        }

        public DecorationResult SetInstalled(string id, bool installed)
        {
            if (!Owns(id) || !Items.Any(entry => entry.Id == id) || installed == IsInstalled(id))
            {
                return DecorationResult.Unavailable;
            }

            bool placedBefore = player.decorationPlaced;
            if (installed)
            {
                player.installedDecorations.Add(id);
                player.decorationPlaced = true;
            }
            else
            {
                player.installedDecorations.Remove(id);
            }

            if (save(player))
            {
                Changed?.Invoke();
                return DecorationResult.Saved;
            }

            player.decorationPlaced = placedBefore;
            if (installed)
            {
                player.installedDecorations.Remove(id);
            }
            else
            {
                player.installedDecorations.Add(id);
            }
            return DecorationResult.SaveFailed;
        }
    }
}
