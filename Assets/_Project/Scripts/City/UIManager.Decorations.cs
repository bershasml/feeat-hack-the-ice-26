using TMPro;
using DeloUlybki.UI.Components;
using Ulybograd.Features.City;
using UnityEngine;

namespace DeloUlybki.City
{
    public sealed partial class UIManager
    {
        private void OpenShop() => OpenBuilding(CityLocation.Shop, BuildingTab.Decorations);
        private void OpenCabinet() => OpenBuilding(CityLocation.Bureau, BuildingTab.Decorations);

        private float DrawShop()
        {
            float y = 160;
            Label("Каталог · за игровые монеты", y, 32, 18, true);
            y += 39;

            if (game.Decorations.NeedsPlacementTip)
            {
                y = DrawLupikTip(y, "Покупка уже в инвентаре! Загляни в кабинет Бюро и установи предмет.");
                kit.Button(Row("OpenCabinet", y, 46), "Установить предмет в кабинете", OpenCabinet, true);
            }
            else
            {
                kit.Button(Row("OpenCabinet", y, 46), "Кабинет и инвентарь", OpenCabinet);
            }
            y += 54;
            y = DrawDecorationStatus(y);

            foreach (var item in game.Decorations.Items)
            {
                var card = DecorationCard(item, y, "ShopItem");
                bool owned = game.Decorations.Owns(item.Id);
                string cost = owned ? $"{item.Price} монет · Куплено" : $"{item.Price} монет";
                Write(Slot(card, "State", 38, 24, 83, 8), cost, 14, false, kit.Muted);
                if (!owned)
                {
                    int missing = item.Price - game.Wallet.Balance;
                    if (missing > 0)
                    {
                        kit.Button(Slot(card, "Earn_" + item.Id, 71, 43, 83, 8),
                            $"Не хватает {missing} монет\nИграть бесплатно", () => Navigate(ScreenView.Puzzles), false, 14);
                    }
                    else
                    {
                        kit.Button(Slot(card, "Buy_" + item.Id, 71, 43, 83, 8),
                            "Купить", () => BuyDecoration(item), true);
                    }
                }
                y += 132;
            }
            return y + 4;
        }

        private RectTransform DecorationCard(DecorationItem item, float y, string name)
        {
            var card = Row(name + "_" + item.Id, y, 124);
            kit.Box(card, Color.white, true);
            var icon = At(card, "ItemArt", 10, 26, 63, 68);
            kit.Box(icon, HeroFill);
            Pic(Slot(icon, "Sprite", 3, 62, 3, 3), item.Icon, Color.white);
            Write(Slot(card, "ItemName", 8, 28, 83, 8), item.Title, 17, true, kit.Ink);
            return card;
        }

        private float DrawCabinet()
        {
            Label("Кабинет детектива", 160, 36, 20, true);
            var scene = Row("CabinetDisplay", 203, 206);
            kit.Box(scene, HeroFill, true);
            DrawShelf(scene, 78);
            DrawShelf(scene, 173);

            bool hasItems = false;
            bool hasDisplay = false;
            foreach (var item in game.Decorations.Items)
            {
                hasItems |= game.Decorations.Owns(item.Id);
                if (!game.Decorations.IsInstalled(item.Id))
                {
                    continue;
                }
                hasDisplay = true;
                var sprite = CityUiKit.Rect("Installed_" + item.Id, scene);
                sprite.anchorMin = sprite.anchorMax = item.CabinetPosition;
                sprite.sizeDelta = new Vector2(82, 75);
                Pic(sprite, item.Icon, Color.white);
            }
            if (!hasDisplay)
            {
                kit.Text(scene, "Пока здесь пусто", 16, false, kit.Muted);
            }

            float y = 421;
            Label("Инвентарь", y, 38, 20, true);
            y += 44;
            y = DrawDecorationStatus(y);
            if (!hasItems)
            {
                Label("Приобретённые предметы появятся здесь", y, 36, 15);
                kit.Button(Row("GoToShop", y + 45, 48), "В каталог магазина", OpenShop, true);
                return y + 108;
            }
            if (game.Decorations.NeedsPlacementTip)
            {
                y = DrawLupikTip(y, "Нажми «Установить», чтобы предмет появился на полке.");
            }

            foreach (var item in game.Decorations.Items)
            {
                if (!game.Decorations.Owns(item.Id))
                {
                    continue;
                }
                bool installed = game.Decorations.IsInstalled(item.Id);
                var card = DecorationCard(item, y, "InventoryItem");
                Write(Slot(card, "State", 38, 24, 83, 8),
                    installed ? "В кабинете" : "В инвентаре", 14, false, kit.Muted);
                kit.Button(Slot(card, "Place_" + item.Id, 71, 43, 83, 8),
                    installed ? "Убрать в инвентарь" : "Установить",
                    () => SetDecoration(item, !installed), !installed);
                y += 132;
            }
            return y + 4;
        }

        private void DrawShelf(RectTransform cabinet, float y)
        {
            var shelf = Slot(cabinet, "Shelf", y, 8, 14, 14);
            kit.Box(shelf, new Color32(156, 115, 76, 255));
        }

        private float DrawDecorationStatus(float y)
        {
            if (string.IsNullOrEmpty(status))
            {
                return y;
            }
            kit.Text(Row("DecorationStatus", y, 37), status, 14, true, kit.Ink, TextAlignmentOptions.Center);
            return y + 42;
        }

        private void BuyDecoration(DecorationItem item)
        {
            bool hadPlacementTip = game.Decorations.NeedsPlacementTip;
            var result = game.Decorations.Buy(item.Id);
            if (result == DecorationResult.Saved)
            {
                BureauAudio.Play(BureauCue.Purchase);
            }
            if (result == DecorationResult.Saved && !hadPlacementTip && game.Decorations.NeedsPlacementTip)
            {
                page.anchoredPosition = Vector2.zero;
            }
            status = result switch
            {
                DecorationResult.Saved => item.Title + " в инвентаре",
                DecorationResult.AlreadyOwned => "Предмет уже куплен",
                DecorationResult.InsufficientFunds => $"Не хватает {item.Price - game.Wallet.Balance} монет",
                DecorationResult.SaveFailed => "Покупку не удалось сохранить. Попробуй ещё раз",
                _ => "Предмет недоступен"
            };
            RenderPage();
        }

        private void SetDecoration(DecorationItem item, bool installed)
        {
            var result = game.Decorations.SetInstalled(item.Id, installed);
            if (result == DecorationResult.Saved)
            {
                BureauAudio.Play(BureauCue.Place);
            }
            status = result switch
            {
                DecorationResult.Saved => installed ? "Предмет установлен" : "Предмет возвращён в инвентарь",
                DecorationResult.SaveFailed => "Не удалось сохранить кабинет. Попробуй ещё раз",
                _ => "Не удалось переместить предмет"
            };
            RenderPage();
        }
    }
}
