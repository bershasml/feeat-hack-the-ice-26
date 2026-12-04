using System;
using System.Globalization;
using DeloMiniGames;
using TMPro;
using Ulybograd.Core.Services;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.City
{
    public sealed partial class UIManager
    {
        private enum BonusTab { ForYou, Partners, Game }

        private static readonly Color CatalogPage = new Color32(251, 248, 238, 255);
        private static readonly Color CatalogCard = new Color32(255, 253, 246, 255);
        private static readonly Color CatalogInk = new Color32(24, 61, 49, 255);
        private static readonly Color CatalogMuted = new Color32(100, 119, 105, 255);
        private static readonly Color CatalogDarkGreen = new Color32(31, 89, 68, 255);
        private static readonly Color CatalogCase = new Color32(232, 239, 222, 255);
        private static readonly Color CatalogMint = new Color32(226, 242, 230, 255);
        private static readonly Color CatalogGreen = new Color32(32, 156, 75, 255);
        private static readonly Color CatalogHeroGreen = new Color32(33, 160, 56, 255);
        private static readonly Color CatalogGold = new Color32(255, 241, 209, 255);
        private static readonly Color CatalogAmber = new Color32(217, 179, 79, 255);
        private static readonly Color CatalogLevel = new Color32(110, 187, 71, 255);
        private static readonly Color CatalogPeach = new Color32(249, 233, 215, 255);
        private static readonly Color CatalogLavender = new Color32(236, 232, 248, 255);

        private string connectionMessage = "";
        private BonusTab bonusTab;
        private int partnerDetails = -1;

        private void OpenBonuses(BonusTab tab)
        {
            if (!CanNavigate)
            {
                return;
            }

            bonusTab = tab;
            partnerDetails = -1;
            page.anchoredPosition = Vector2.zero;
            Navigate(ScreenView.Benefit);
        }

        private void OpenSmilePayOffer()
        {
            OpenBonuses(BonusTab.ForYou);
            if (view == ScreenView.Benefit)
            {
                ScrollToCatalogItem("SmilePayOffer");
            }
        }

        private void ScrollToCatalogItem(string id)
        {
            if (page.Find(id) is RectTransform section)
            {
                Canvas.ForceUpdateCanvases();
                float range = Mathf.Max(0, page.rect.height - scroll.viewport.rect.height);
                page.anchoredPosition = Vector2.up * Mathf.Clamp(-section.offsetMax.y - 8, 0, range);
                scroll.StopMovement();
            }
        }

        private void DrawCatalogHeader(float y, bool homeHeader)
        {
            var row = Slot(page, "CatalogHeader", y, 46);
            Pic(At(row, "Logo", 0, 0, 120, 45), CityIcons.Art("catalog-logo"), Color.white);
            bool hasReward = quests.CanClaimGift || quests.CanClaimChallenge || quests.CanClaimCashback ||
                game.Rewards.CanClaimDemoReward() || game.Rewards.CanClaimInvestigationReward(CaseId);
            if (homeHeader)
            {
                var bell = AtRight(row, "Bell", 0, 0, 44, 44);
                var circle = CityUiKit.Image(bell, Color.white, CityIcons.Circle);
                Tappable(bell, circle, () => OpenBonuses(BonusTab.ForYou));
                IconCenter(bell, "hud_bell", Color.white, 22);
                if (hasReward)
                {
                    Disc(AtRight(bell, "Dot", 8, 7, 7, 7), CatalogGreen);
                }
            }
            else
            {
                CityUiKit.Image(Slot(row, "Divider", 45, 1, 0, 0), kit.Outline);
                if (hasReward)
                {
                    Disc(AtRight(row, "Dot", 3, 1, 7, 7), CatalogGreen);
                }
            }
        }

        private Button CatalogButton(RectTransform rect, string label, Action action, Color fill, int size)
        {
            bool primary = fill != Color.white;
            var button = kit.Button(rect, label, action, primary, size);
            button.image.color = fill;
            button.GetComponentInChildren<TMP_Text>().font = kit.Heading;
            return button;
        }

        private void CatalogGift(RectTransform rect)
        {
            kit.Box(rect, CatalogGold);
            Pic(Slot(rect, "GiftArt", 9, 39, 9, 9), CityIcons.Art("bonus-gift"), Color.white);
        }

        private float DrawBenefit()
        {
            DrawCatalogHeader(5, false);
            Say(page, 62, 36, "Бонусы", 28, true, CatalogInk);
            Say(page, 93, 32, "Награды за расследования и предложения партнёров", 12, false, CatalogMuted, right: 127);
            Pic(AtRight(page, "BonusGuide", 26, 51, 88, 79), CityIcons.Art("s3-bonus-guide"), Color.white);

            var tabs = Slot(page, "BonusTabs", 129, 34);
            BonusTabButton(tabs, BonusTab.ForYou, "Для тебя", 0, .256f);
            BonusTabButton(tabs, BonusTab.Partners, "Партнёры", .278f, .58f);
            BonusTabButton(tabs, BonusTab.Game, "Награды игры", .605f, 1f);

            if (bonusTab == BonusTab.Game)
            {
                return DrawGameBonusTab();
            }
            if (bonusTab == BonusTab.Partners)
            {
                Say(page, 176, 28, "Предложения партнёров", 17, true, CatalogInk);
                return DrawSmilePaySection(DrawPartnerCards(210) + 8);
            }

            var hero = Panel(page, "BonusHero", 178, 146, CatalogMint, false);
            Tappable(hero, hero.GetComponent<Image>(), OpenSmilePayOffer);
            SayAt(hero, 18, 13, 230, 18, "ПОДБОРКА ДЛЯ ТЕБЯ", 10, true, CatalogDarkGreen);
            Say(hero, 41, 53, "Больше поводов\nулыбнуться", 22, true, CatalogInk, left: 18, right: 116);
            Say(hero, 96, 34, "Смотри предложения и забирай игровые награды", 12, false, CatalogMuted, left: 18, right: 116);
            Pic(AtRight(hero, "Gift", 13, 22, 98, 103), CityIcons.Art("s3-gift"), Color.white);

            var balance = Panel(page, "BonusBalance", 336, 66, Color.white, true);
            Pic(At(balance, "Badge", 10, 7, 52, 52), CityIcons.Art("s3-badge-4"), Color.white);
            Say(balance, 4, 32, game.Rewards.DemoBonusBalance.ToString(), 25, true, CatalogInk, left: 74);
            Say(balance, 35, 24, "Тестовые бонусы Спасибо", 13, false, CatalogMuted, left: 74);
            Tappable(balance, balance.GetComponent<Image>(), OpenSmilePayOffer);
            Say(page, 415, 26, "Предложения партнёров", 17, true, CatalogInk);
            SeeAll(page, 22, 415, () => OpenBonuses(BonusTab.Partners), "AllPartners");
            float y = DrawPartnerCards(445);
            Say(page, y, 27, "Награды игры", 17, true, CatalogInk);
            SeeAll(page, 22, y, () => OpenBonuses(BonusTab.Game), "AllGameRewards");
            y = DrawGameRewardPreviews(y + 32);
            Say(page, y + 3, 24, "Демонстрационные предложения не предоставляют скидок и льгот.", 10, false, CatalogMuted);
            return DrawSmilePaySection(y + 33);
        }

        private void BonusTabButton(RectTransform row, BonusTab tab, string label, float min, float max)
        {
            var rect = CityUiKit.Rect("Bonuses_" + tab, row);
            CityUiKit.RowFraction(rect, min, max, 0);
            CatalogButton(rect, label, () => OpenBonuses(tab), bonusTab == tab ? CatalogDarkGreen : Color.white, 11);
        }

        private float DrawPartnerCards(float y)
        {
            y = DrawPartnerCard(y, 0, "Вкусный перерыв", "ЕДА И НАПИТКИ",
                "Пример предложения партнёра", "bonus-coffee", CatalogMint);
            return DrawPartnerCard(y, 1, "Покупки с выгодой", "ПОКУПКИ",
                "Пример предложения для покупок", "bonus-spark", CatalogPeach);
        }

        private float DrawPartnerCard(float y, int index, string title, string category, string description, string art, Color tint)
        {
            bool expanded = partnerDetails == index;
            var card = Panel(page, "Partner" + index, y, expanded ? 168 : 118, Color.white, true);
            var icon = At(card, "Artwork", 12, 12, 76, 92);
            kit.Box(icon, tint);
            Pic(At(icon, "Art", 25, 32, 26, 26), CityIcons.Art(art), Color.white);
            var chip = At(card, "DemoChip", 100, 14, 115, 18);
            kit.Box(chip, tint);
            SayAt(chip, 8, 0, 102, 18, "ДЕМО · ПРЕДЛОЖЕНИЕ", 8, true, CatalogDarkGreen).textWrappingMode = TextWrappingModes.NoWrap;
            SayAt(card, 100, 40, 220, 14, category, 9, true, CatalogMuted);
            Write(Slot(card, "PartnerTitle", 54, 22, 100, 10), title, 15, true, CatalogInk);
            Write(Slot(card, "PartnerDescription", 75, 18, 100, 10), description, 11, false, CatalogMuted);
            var details = At(card, "PartnerDetails" + index, 96, 92, 115, 26);
            Tappable(details, CityUiKit.Image(details, Color.clear), () =>
            {
                partnerDetails = expanded ? -1 : index;
                RenderPage();
            });
            SayAt(details, 4, 0, 108, 24, expanded ? "Свернуть" : "Подробнее  ›", 11, true, CatalogGreen);
            if (expanded)
            {
                Write(Slot(card, "DemoTerms", 119, 43, 12, 12),
                    "Карточка демонстрирует формат каталога. Предложение пока недоступно и не даёт скидку.",
                    12, false, CatalogMuted);
            }
            return y + (expanded ? 178 : 128);
        }

        private float DrawGameRewardPreviews(float y)
        {
            var config = game.Investigations.GetConfig(CaseId);
            var progress = game.Investigations.GetProgress(CaseId);
            var row = Slot(page, "GameRewardsPreview", y, 82);
            DrawRewardPreview(row, 0, "Награда за дело",
                progress?.rewardClaimed == true ? "Получено" : $"+{config.rewardCoins} монет\n+{config.rewardXp} XP",
                "bonus-gift", CatalogGold, () => FocusCaseAction("CaseReward"));
            DrawRewardPreview(row, 1, "Первая улика",
                progress?.collectedClues.Count > 0 ? "Улика найдена" : "За сюжетное\nзадание",
                "bonus-star", CatalogLavender, OpenCase);
            return y + 82;
        }

        private void DrawRewardPreview(RectTransform parent, int index, string title, string body, string art, Color fill, Action open)
        {
            var card = CityUiKit.Rect("GameReward" + index, parent);
            CityUiKit.RowFraction(card, index * .5f, (index + 1) * .5f, 3);
            Tappable(card, kit.Box(card, fill), open);
            Pic(At(card, "RewardArt", 12, 22, 32, 32), CityIcons.Art(art), Color.white);
            Write(Slot(card, "RewardTitle", 12, 20, 49, 7), title, 11, true, CatalogInk);
            Write(Slot(card, "RewardState", 33, 32, 49, 7), body, 10, false, CatalogMuted);
        }

        private float DrawGameBonusTab()
        {
            Say(page, 177, 27, "Награды игры", 17, true, CatalogInk);
            SeeAll(page, 22, 177, ShowAchievements, "AllAchievements");
            float y = DrawGameRewardPreviews(210);
            y = DrawChallengeCards(y + 17);
            var daily = Panel(page, "DailyGift", y + 6, 88, CatalogCard, true);
            SayAt(daily, 14, 8, 257, 20, "Ежедневный подарок в Бюро", 16, true, CatalogInk);
            SayAt(daily, 14, 33, 257, 19, quests.CanClaimGift ? $"+{QuestSystem.GiftCoins} монет" : "Сегодня уже получен", 12, false, CatalogMuted);
            kit.Button(AtRight(daily, "OpenDailyGift", 14, 48, 155, 32), "Открыть Бюро",
                () => OpenBuilding(CityLocation.Bureau, BuildingTab.Bonuses), false, 13);
            Say(page, y + 104, 28, $"Игровой кошелёк: {game.Wallet.Balance} монет", 14, true, CatalogInk);
            return y + 143;
        }

        private float DrawSmilePaySection(float y)
        {
            y = DrawOffer(y);
            if (game.IsSmilePayConnected && game.Investigations.GetProgress(CaseId) is { isCompleted: false })
            {
                y = DrawPaymentControls(y);
            }
            Say(page, y, 28, $"Тестовые бонусы Спасибо: {game.Rewards.DemoBonusBalance}", 14, true, CatalogInk);
            return y + 42;
        }

        private float DrawOffer(float y)
        {
            var reward = game.Rewards;
            var progress = game.Investigations.GetProgress(CaseId);
            int days = reward.GetDemoPaymentStreak();
            int required = RewardService.DemoRequiredDays;
            int window = RewardService.DemoDurationDays;
            int amount = RewardService.DemoRewardAmount;
            int clues = progress?.collectedClues.Count ?? 0;
            int requiredClues = game.Investigations.GetConfig(CaseId).requiredClueIds.Length;
            bool claimed = reward.DemoBonusBalance > 0;
            bool expired = days < required && progress != null &&
                DateTime.TryParseExact(progress.startedOn, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out DateTime start) && (game.Emulator.CurrentDate - start).Days >= window;

            float height = connectionMessage.Length > 0 ? 256 : 227;
            var card = Panel(page, "SmilePayOffer", y, height, CatalogMint, true);
            Say(card, 9, 18, "ОПЛАТА УЛЫБКОЙ · ДЕМО", 10, true, CatalogDarkGreen, left: 14, right: 14);
            Say(card, 26, 31, $"{amount} тестовых бонусов Спасибо", 19, true, CatalogInk, left: 14, right: 14);
            Say(card, 60, 52,
                $"Отмечай демооплату {required} дня подряд в первые {window} дней дела. Собери {requiredClues} {Plural(requiredClues, "улику", "улики", "улик")} и заверши расследование.",
                13, false, CatalogInk, left: 14, right: 14);
            Say(card, 112, 19, "Бонусы появятся здесь. Банковские операции эмулируются.", 11, false, CatalogMuted, left: 14, right: 14);
            Say(card, 135, 20, $"Лучшая серия {Math.Min(days, required)}/{required} · Улики {clues}/{requiredClues}", 13, true, CatalogDarkGreen,
                left: 14, right: 14);
            Bar(card, 158, 6, 14, 14, days / (float)required, CatalogGreen);
            if (claimed)
            {
                Say(card, 174, 40, "Бонусы получены", 16, true, CatalogDarkGreen, left: 14, right: 14);
            }
            else if (!game.IsSmilePayConnected)
            {
                CatalogButton(Slot(card, "ConnectSmilePay", 175, 40, 14, 14), "Подключить оплату улыбкой (демо)", () =>
                {
                    connectionMessage = game.ConnectSmilePay() ? "" : "Не удалось сохранить подключение. Попробуйте ещё раз";
                    Refresh();
                }, CatalogGreen, 13);
            }
            else if (reward.CanClaimDemoReward())
            {
                CatalogButton(Slot(card, "ClaimOffer", 175, 40, 14, 14), $"Забрать {amount} тестовых бонусов", () =>
                {
                    connectionMessage = reward.TryClaimDemoReward() ? "" : "Не удалось получить бонусы";
                    Refresh();
                }, CatalogGreen, 13);
            }
            else if (expired)
            {
                Say(card, 176, 38, "Срок акции по этому делу закончился", 13, true, CatalogMuted, left: 14, right: 14);
            }
            else if (progress != null && clues >= requiredClues && days < required)
            {
                Say(card, 176, 38, "Собери серию: отмечай демооплату каждый день", 13, true, CatalogDarkGreen, left: 14, right: 14);
            }
            else
            {
                string action = progress == null ? "Начать расследование" : clues < requiredClues ? "Собрать улики" : "Завершить расследование";
                CatalogButton(Slot(card, "OfferNext", 175, 40, 14, 14), action, OpenCase, Color.white, 13);
            }
            if (connectionMessage.Length > 0)
            {
                Say(card, 219, 30, connectionMessage, 11, true, CatalogInk, left: 14, right: 14);
            }
            return y + height + 12;
        }

        private float DrawFreePuzzles()
        {
            Heading("Бесплатные головоломки");
            Label("Играй без подключения оплаты улыбкой", 65, 44, 16);
            kit.Button(Row("FreeArchive", 126, 62), "Архив улик · Найди пару", game.OpenArchive, true, 17);
            Label("Шесть пар · 20 монет и 10 XP за победу при наличии энергии", 192, 50, 15);
            kit.Button(Row("FreeHidden", 264, 58), "Бюро находок", () => miniGames.PlayFree(MiniGameKind.HiddenObjects));
            kit.Button(Row("FreeMatch", 333, 58), "Три в ряд", () => miniGames.PlayFree(MiniGameKind.Match3));
            kit.Button(Row("FreeWord", 402, 58), "Шифр бюро", () => miniGames.PlayFree(MiniGameKind.Word));
            return 478;
        }
    }
}

