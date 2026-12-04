using TMPro;
using DeloUlybki.UI.Components;
using Ulybograd.Features.City;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.City
{
    public sealed partial class UIManager
    {
        private void OpenShop() => OpenBuilding(CityLocation.Shop, BuildingTab.Decorations);
        private void OpenCabinet() => OpenBuilding(CityLocation.Bureau, BuildingTab.Decorations);

        private float DrawShop()
        {
            float y = 160;
            Label("Украшения кабинета", y, 30, 19, true);
            Label("Виртуальные предметы за игровые монеты", y + 30, 22, 13);
            y += 58;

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

        private float DrawBureauBuilding(CityLocationInfo info)
        {
            bool cabinet = buildingTab == BuildingTab.Decorations;
            var heading = Panel(page, "BureauHeader", 4, cabinet ? 40 : 75, CatalogMint, false);
            if (cabinet)
            {
                IconAt(heading, "map_bureau", CatalogDarkGreen, 11, 7, 27);
                Say(heading, 0, 40, "Бюро", 24, true, CatalogInk, left: 47, right: 90);
                kit.Button(AtRight(heading, "MapBack", 5, 3, 76, 34), "К карте", () => Navigate(ScreenView.Map), false, 13);
            }
            else
            {
                IconAt(heading, "map_bureau", CatalogDarkGreen, 12, 16, 38);
                Say(heading, 7, 36, "Бюро", 29, true, CatalogInk, left: 62, right: 99);
                Say(heading, 43, 20, "Детективное агентство", 12, false, CatalogMuted, left: 62, right: 89);
                kit.Button(AtRight(heading, "MapBack", 9, 19, 78, 36), "К карте", () => Navigate(ScreenView.Map), false, 13);
            }

            var tabs = Panel(page, "BuildingTabs", cabinet ? 50 : 89, cabinet ? 38 : 45, CatalogCard, true);
            Tab(tabs, "Задания", 0f, buildingTab == BuildingTab.Quests, () => SelectBuildingTab(BuildingTab.Quests), 1f / 3f);
            Tab(tabs, "Бонусы", 1f / 3f, buildingTab == BuildingTab.Bonuses, () => SelectBuildingTab(BuildingTab.Bonuses), 1f / 3f);
            Tab(tabs, "Кабинет", 2f / 3f, buildingTab == BuildingTab.Decorations, () => SelectBuildingTab(BuildingTab.Decorations), 1f / 3f);
            if (buildingTab == BuildingTab.Decorations)
            {
                return DrawCabinet();
            }

            if (buildingTab == BuildingTab.Bonuses)
            {
                var promo = Panel(page, "BureauOffer", 146, 126, CatalogMint, false);
                Pic(AtRight(promo, "Gift", 8, 11, 62, 55), CityIcons.Art("bonus-gift"), Color.white);
                Say(promo, 9, 25, "Предложение Бюро", 13, true, CatalogDarkGreen, left: 12, right: 70);
                Say(promo, 34, 30, "50 тестовых бонусов Спасибо", 19, true, CatalogInk, left: 12, right: 66);
                kit.Button(Slot(promo, "BureauSmileOffer", 76, 40, 12, 12), "Условия предложения", OpenSmilePayOffer, true, 14);
                bool gift = quests.CanClaimGift;
                bool opened = quests.IsChestClaimed(location);
                bool chest = !opened && quests.IsDone(location);
                DrawBureauBonus(284, "DailyGift", "Ежедневный бонус", $"{QuestSystem.GiftCoins} монет",
                    gift ? "Забрать" : "Получено", gift, () => ShowOutcome(quests.ClaimGift()));
                DrawBureauBonus(374, "Chest", "Сундук Бюро", $"{QuestSystem.ChestCoins} монет за задание",
                    opened ? "Открыт" : chest ? "Открыть" : "Закрыт", chest, () => ShowOutcome(quests.ClaimChest(location)));
                return DrawBureauStatus(469);
            }

            var quest = Panel(page, "BureauQuest", 146, 201, CatalogCard, true);
            var picture = AtRight(quest, "DeskPreview", 12, 11, 83, 111).gameObject.AddComponent<UnityEngine.UI.RawImage>();
            picture.texture = Resources.Load<Texture2D>("DeloMiniGames/desk");
            picture.raycastTarget = false;
            Say(quest, 11, 20, "БЮРО НАХОДОК", 11, true, CatalogDarkGreen, left: 13, right: 100);
            Say(quest, 39, 55, info.Quest, 21, true, CatalogInk, left: 13, right: 100);
            bool done = quests.IsDone(location);
            bool retry = unsavedResult != null;
            Say(quest, 98, 36, done ? "Задание выполнено" : $"{QuestSystem.QuestCoins} монет + {QuestSystem.QuestXp} XP · 1 энергия",
                12, true, CatalogDarkGreen, left: 13, right: 100);
            var play = kit.Button(Slot(quest, "Launch", 145, 44, 12, 12),
                retry ? "Повторить сохранение" : done ? "Играть снова" : "Играть", retry ? RetryResult : LaunchMiniGame, true, 17);
            play.interactable = retry || done || quests.Energy > 0;
            float y = 359;
            var archive = Panel(page, "BureauArchive", y, 90, CatalogMint, false);
            Pic(At(archive, "Lupik", 9, 9, 67, 67), CityIcons.Art(LupikArt(LupikMood.Confident)), Color.white);
            Say(archive, 9, 31, "Архив улик", 19, true, CatalogDarkGreen, left: 81, right: 25);
            Say(archive, 41, 37, "Бесплатная головоломка · найди шесть пар", 13, false, CatalogInk, left: 81, right: 23);
            Pic(AtRight(archive, "Arrow", 9, 30, 12, 18), CityIcons.Get("icon_chevron"), CatalogDarkGreen);
            Tappable(archive, archive.GetComponent<UnityEngine.UI.Image>(), game.OpenArchive);
            y += 103;
            if (!play.interactable)
            {
                y = DrawLupikTip(y, "Энергию пополнит первая демооплата дня. В бесплатные головоломки можно играть без энергии.", LupikMood.Thinking);
                kit.Button(Row("FreePuzzlesFromBureau", y, 42), "Бесплатные головоломки", () => Navigate(ScreenView.Puzzles));
                y += 52;
            }
            return DrawBureauStatus(y);
        }

        private void DrawBureauBonus(float y, string id, string title, string detail, string action, bool enabled, System.Action click)
        {
            var card = Panel(page, id + "Card", y, 78, CatalogCard, true);
            Say(card, 8, 27, title, 17, true, CatalogInk, left: 12, right: 114);
            Say(card, 39, 23, detail, 13, false, CatalogMuted, left: 12, right: 114);
            kit.Button(AtRight(card, id, 9, 19, 100, 40), action, click, enabled, 13).interactable = enabled;
        }

        private float DrawBureauStatus(float y)
        {
            if (string.IsNullOrEmpty(status))
            {
                return y + 8;
            }
            var feedback = Panel(page, "BuildingReward", y, 44, CatalogMint, false);
            Say(feedback, 0, 44, status, 14, true, CatalogDarkGreen, left: 10, right: 10);
            return y + 53;
        }

        private float DrawCabinet()
        {
            var shortcuts = Row("CabinetShortcuts", 94, 38);
            CabinetShortcut(shortcuts, "CabinetShop", "Магазин", 0, OpenShop);
            CabinetShortcut(shortcuts, "CabinetInventory", "Инвентарь", 1, () => ScrollToCatalogItem("CabinetInventoryTitle"));
            CabinetShortcut(shortcuts, "CabinetArchive", "Архив улик", 2, game.OpenArchive);

            const float artTop = 140;
            const float sideInset = 12;
            var background = Resources.Load<Sprite>("Bureau/Decorations/cabinet-interior");
            float width = scroll.viewport.rect.width - 2 * sideInset;
            float imageHeight = background != null ? width * background.rect.height / background.rect.width : width;
            float visibleHeight = Mathf.Min(imageHeight, Mathf.Max(width * 1.16f, scroll.viewport.rect.height - artTop - 7));
            var frame = Slot(page, "CabinetDisplay", artTop, visibleHeight, sideInset, sideInset);
            frame.gameObject.AddComponent<RectMask2D>();

            if (background != null)
            {
                var scene = CityUiKit.Rect("CabinetIllustration", frame);
                scene.anchorMin = Vector2.zero;
                scene.anchorMax = Vector2.right;
                scene.pivot = new Vector2(.5f, 0);
                scene.sizeDelta = new Vector2(0, imageHeight);
                scene.anchoredPosition = Vector2.zero;
                Pic(scene, background, Color.white);

                foreach (var item in game.Decorations.Items)
                {
                    if (!game.Decorations.Owns(item.Id) || !game.Decorations.IsInstalled(item.Id) || item.Icon == null)
                    {
                        continue;
                    }
                    var sprite = CityUiKit.Rect("Installed_" + item.Id, scene);
                    var halfSize = item.CabinetSize * .5f;
                    sprite.anchorMin = item.CabinetPosition - halfSize;
                    sprite.anchorMax = item.CabinetPosition + halfSize;
                    sprite.offsetMin = sprite.offsetMax = Vector2.zero;
                    Pic(sprite, item.Icon, Color.white);
                }
            }

            float y = artTop + visibleHeight + 12;
            Write(Row("CabinetInventoryTitle", y, 38), "Инвентарь", 22, true, CatalogInk);
            y += 44;
            y = DrawDecorationStatus(y);
            if (game.Decorations.OwnedCount == 0)
            {
                var empty = Panel(page, "CabinetEmptyInventory", y, 94, CatalogMint, false);
                Say(empty, 7, 31, "Украшения из магазина появятся здесь", 15, true, CatalogInk, left: 12, right: 12);
                kit.Button(Slot(empty, "GoToShop", 43, 42, 10, 10), "В магазин", OpenShop, true);
                return y + 107;
            }
            if (game.Decorations.NeedsPlacementTip)
            {
                y = DrawLupikTip(y, "Нажми «Установить», чтобы предмет появился в кабинете.");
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

        private void CabinetShortcut(RectTransform row, string name, string title, int index, System.Action click)
        {
            var rect = CityUiKit.Rect(name, row);
            rect.anchorMin = new Vector2(index / 3f, 0);
            rect.anchorMax = new Vector2((index + 1) / 3f, 1);
            rect.offsetMin = new Vector2(index == 0 ? 0 : 3, 0);
            rect.offsetMax = new Vector2(index == 2 ? 0 : -3, 0);
            kit.Button(rect, title, click, false, 14);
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
