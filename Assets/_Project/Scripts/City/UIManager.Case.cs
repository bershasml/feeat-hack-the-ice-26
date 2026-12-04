using System;
using DeloMiniGames;
using TMPro;
using Ulybograd.Core.Data;
using Ulybograd.Core.Services;
using UnityEngine;

namespace DeloUlybki.City
{
    public sealed partial class UIManager
    {
        private const string CaseId = RewardService.DemoInvestigationId;
        private string caseMessage = "";
        private bool caseDetails;
        private int caseFilter;
        private RectTransform caseCelebration;

        private void OpenCaseList()
        {
            if (!CanNavigate)
            {
                return;
            }
            caseDetails = false;
            page.anchoredPosition = Vector2.zero;
            Navigate(ScreenView.Tasks);
        }

        private void OpenCase()
        {
            if (!CanNavigate)
            {
                return;
            }
            if (game.Investigations.GetProgress(CaseId) == null && !game.Dialogue.IsActive)
            {
                game.Dialogue.TryStart(game.InvestigationIntro);
            }
            caseMessage = "";
            caseDetails = true;
            page.anchoredPosition = Vector2.zero;
            Navigate(ScreenView.Tasks);
        }

        private float DrawCaseDirectory()
        {
            DrawCatalogHeader(3, false);
            var hero = Panel(page, "CasesHero", 56, 120, CatalogMint, false);
            FillCardArtwork(hero, "final-case-paper");
            Pic(AtRight(hero, "Lupik", 12, 6, 109, 109), CityIcons.Art(LupikArt(LupikMood.Confident)), Color.white);
            Say(hero, 12, 41, "Дела", 34, true, CatalogInk, left: 15, right: 117);
            Say(hero, 59, 49, "Собирай улики и раскрывай тайны города.", 15, false, CatalogInk, left: 15, right: 126);
            var filters = Panel(page, "CaseFilters", 188, 46, CatalogCard, true);
            string[] names = { "Все дела", "Активные", "Завершённые" };
            for (int i = 0; i < names.Length; i++)
            {
                int filter = i;
                var tab = CityUiKit.Rect("CaseFilter" + i, filters);
                CityUiKit.RowFraction(tab, i / 3f, (i + 1) / 3f, 4);
                CatalogButton(tab, names[i], () =>
                {
                    caseFilter = filter;
                    RenderPage();
                }, caseFilter == i ? CatalogGreen : CatalogCase, 12);
                if (caseFilter != i)
                {
                    tab.GetComponentInChildren<TMP_Text>().color = CatalogInk;
                }
            }

            var progress = game.Investigations.GetProgress(CaseId);
            bool completed = progress?.isCompleted == true;
            bool active = !completed && (progress != null || game.Dialogue.IsActive);
            if (caseFilter == 1 && !active || caseFilter == 2 && !completed)
            {
                var empty = Panel(page, "EmptyCases", 247, 100, CatalogCard, true);
                Say(empty, 15, 28, caseFilter == 1 ? "Пока нет активных дел" : "Пока нет раскрытых дел", 18, true, CatalogInk);
                Say(empty, 49, 32, "Открой «Все дела», чтобы посмотреть расследование.", 13, false, CatalogMuted);
                return DrawCityTaskCards(364);
            }

            var config = game.Investigations.GetConfig(CaseId);
            int clues = progress?.collectedClues.Count ?? 0;
            int days = Mathf.Min(progress?.paymentDays.Count ?? 0, config.requiredPaymentDays);
            int target = config.requiredClueIds.Length + config.requiredPaymentDays;
            var card = Panel(page, "CaseCard", 246, 162, CatalogCard, true);
            var artwork = At(card, "CaseArt", 10, 11, 92, 140);
            kit.Box(artwork, CatalogGold);
            Pic(At(artwork, "Folder", 11, 34, 70, 70), CityIcons.Art("case_folder"), Color.white);
            var chip = At(card, "CaseStatus", 112, 10, 104, 22);
            kit.Box(chip, active || completed ? CatalogMint : CatalogGold);
            Write(chip, completed ? "Раскрыто" : active ? "Активно" : "Новое дело", 11, true, CatalogDarkGreen, TextAlignmentOptions.Center);
            Say(card, 37, 45, config.title, 19, true, CatalogInk, left: 112, right: 22);
            Say(card, 83, 39, config.description.Trim(), 12, false, CatalogMuted, left: 112, right: 20);
            Say(card, 123, 24, $"{clues + days}/{target}", 13, true, CatalogDarkGreen, left: 112, right: 20);
            var track = Slot(card, "CaseProgress", 138, 5, 152, 26);
            kit.Box(track, CatalogCase);
            var fill = CityUiKit.Rect("Fill", track);
            CityUiKit.Stretch(fill);
            fill.anchorMax = new Vector2((clues + days) / (float)target, 1);
            kit.Box(fill, CatalogGreen);
            Pic(AtRight(card, "Arrow", 8, 52, 12, 16), CityIcons.Get("icon_chevron"), CatalogDarkGreen);
            Tappable(card, card.GetComponent<UnityEngine.UI.Image>(), OpenCase);
            return DrawCityTaskCards(425);
        }

        private float DrawCityTaskCards(float y)
        {
            Say(page, y, 34, "Задания города", 23, true, CatalogInk);
            y += 40;
            foreach (var info in CityLocations.All)
            {
                bool done = quests.IsDone(info.Id);
                var row = Panel(page, info.Id.ToString(), y, 75, CatalogCard, true);
                var marker = At(row, "Marker", 10, 12, 49, 49);
                kit.Box(marker, Pastels[(int)info.Id]);
                IconCenter(marker, LocationIcon(info.Id), CatalogDarkGreen, 29);
                Say(row, 5, 19, info.Name, 11, true, CatalogMuted, left: 70, right: 20);
                Say(row, 24, 26, info.Quest, 16, true, CatalogInk, left: 70, right: 28);
                Say(row, 51, 17, $"{(done ? "Выполнено · " : "")}{QuestSystem.QuestCoins} монет + {QuestSystem.QuestXp} XP",
                    12, true, CatalogDarkGreen, left: 70, right: 20);
                Pic(AtRight(row, "Arrow", 10, 27, 13, 17), CityIcons.Get("icon_chevron"), CatalogMuted);
                Tappable(row, row.GetComponent<UnityEngine.UI.Image>(), () => OpenBuilding(info.Id));
                y += 84;
            }
            return y + 8;
        }

        private static string LocationIcon(CityLocation location)
        {
            return location switch
            {
                CityLocation.Bureau => "map_bureau",
                CityLocation.Cafe => "map_cafe",
                CityLocation.Shop => "map_shop",
                CityLocation.Academy => "map_academy",
                _ => "map_ecopark"
            };
        }

        private float DrawCase(float y)
        {
            var config = game.Investigations.GetConfig(CaseId);
            var progress = game.Investigations.GetProgress(CaseId);
            kit.Button(At(page, "BackToCases", 20, 2, 100, 36), "Все дела", OpenCaseList, false, 13);
            var header = Panel(page, "CaseHeader", y, 113, CatalogMint, false);
            Say(header, 8, 22, progress?.isCompleted == true ? "ДЕЛО РАСКРЫТО" : "РАССЛЕДОВАНИЕ", 11, true, CatalogDarkGreen, left: 14, right: 79);
            Say(header, 32, 44, config.title, 23, true, CatalogInk, left: 14, right: 76);
            Say(header, 78, 29, config.description.Trim(), 12, false, CatalogMuted, left: 14, right: 16);
            Pic(AtRight(header, "Lupik", 7, 10, 70, 69), CityIcons.Art(LupikArt(progress?.isCompleted == true ? LupikMood.Happy : LupikMood.Thinking)), Color.white);
            y += 121;

            if (game.Dialogue.IsActive)
            {
                var line = game.Dialogue.CurrentLine;
                var card = Panel(page, "IntroLine", y, 109, CatalogCard, true);
                Say(card, 8, 23, line.speaker, 16, true, CatalogInk, left: 13, right: 80);
                Say(card, 34, 66, line.text, 15, false, CatalogInk, left: 13, right: 77);
                var portrait = line.portrait != null ? line.portrait : CityIcons.Art(line.speaker == "Детектив"
                    ? LupikArt(LupikMood.Thinking) : "case_folder");
                Pic(AtRight(card, "Portrait", 5, 18, 71, 73), portrait, Color.white);
                bool last = game.Dialogue.CurrentIndex + 1 == game.Dialogue.TotalLines;
                kit.Button(Row("NextLine", y + 117, 45), last ? "Открыть дело" : "Дальше", () =>
                {
                    game.Dialogue.Next();
                    if (last && game.Investigations.GetProgress(CaseId) == null)
                    {
                        caseMessage = "Не удалось открыть дело. Попробуй ещё раз";
                    }
                    page.anchoredPosition = Vector2.zero;
                    Refresh();
                }, true);
                return DrawCaseMessage(y + 170);
            }

            if (progress == null)
            {
                kit.Button(Row("StartCase", y, 46), "Поговорить с управляющим", OpenCase, true);
                return DrawCaseMessage(y + 54);
            }

            bool canClaim = game.Rewards.CanClaimInvestigationReward(CaseId);
            bool bank = game.Rewards.CanClaimDemoReward();
            bool received = game.Rewards.DemoBonusBalance > 0;
            int streak = Mathf.Min(game.Rewards.GetDemoPaymentStreak(), RewardService.DemoRequiredDays);
            var next = NextClue(progress);
            string primaryId;
            string primaryLabel;
            Action primary;
            if (game.Investigations.CanComplete())
            {
                primaryId = "FinishCase";
                primaryLabel = "Завершить расследование";
                primary = () =>
                {
                    if (game.Investigations.TryComplete())
                    {
                        caseMessage = "";
                        page.anchoredPosition = Vector2.zero;
                        Refresh();
                        ShowCaseCelebration(config.rewardCoins, config.rewardXp, game.Rewards.CanClaimDemoReward());
                    }
                    else
                    {
                        caseMessage = "Не удалось закрыть дело";
                        Refresh();
                    }
                };
            }
            else if (canClaim)
            {
                primaryId = "CaseReward";
                primaryLabel = $"Забрать {config.rewardCoins} монет и {config.rewardXp} XP";
                primary = ClaimCaseReward;
            }
            else if (bank)
            {
                primaryId = "DemoReward";
                primaryLabel = $"Забрать {RewardService.DemoRewardAmount} бонусов Спасибо (демо)";
                primary = ClaimDemoReward;
            }
            else if (!progress.isCompleted && next != null)
            {
                primaryId = "NextClue";
                primaryLabel = $"За следующей уликой · {next.Name}";
                primary = () => OpenBuilding(next.Id);
            }
            else if (progress.isCompleted && (received || streak >= RewardService.DemoRequiredDays ||
                     (DateTime.TryParseExact(progress.startedOn, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                         System.Globalization.DateTimeStyles.None, out DateTime start) &&
                      (game.Emulator.CurrentDate - start).Days >= RewardService.DemoDurationDays)))
            {
                primaryId = "CaseReturn";
                primaryLabel = "К списку дел";
                primary = OpenCaseList;
            }
            else
            {
                primaryId = "ReviewOffer";
                primaryLabel = game.IsSmilePayConnected ? "К демооплате" : "Условия и демоподключение";
                primary = game.IsSmilePayConnected ? () => ScrollToCatalogItem("PaymentDemo") : OpenSmilePayOffer;
            }
            kit.Button(Row(primaryId, y, 46), primaryLabel, primary, true, 15);
            y = DrawCaseMessage(y + 54);

            var clues = Panel(page, "CaseClues", y, 147, CatalogCard, true);
            Say(clues, 7, 25, $"Улики · {progress.collectedClues.Count}/{config.requiredClueIds.Length}", 17, true, CatalogInk, left: 13);
            int clueY = 34;
            foreach (var info in CityLocations.All)
            {
                if (info.ClueId == null)
                {
                    continue;
                }
                bool found = progress.collectedClues.Contains(info.ClueId);
                string title = info.Game switch
                {
                    MiniGameKind.Match3 => "Чек из кафе",
                    MiniGameKind.Word => "Зашифрованное письмо",
                    _ => "Отметка Академии"
                };
                var row = Slot(clues, info.ClueId, clueY, 35, 10, 10);
                var highlight = kit.Box(row, found ? CatalogMint : CatalogCase);
                IconAt(row, LocationIcon(info.Id), CatalogDarkGreen, 7, 7, 21);
                Say(row, 0, 35, title, 13, true, CatalogInk, left: 34, right: 86);
                Say(row, 0, 35, found ? "Найдено" : info.Name + " ›", 11, true, CatalogDarkGreen, TextAlignmentOptions.MidlineRight, 120, 8);
                Tappable(row, highlight, () => OpenBuilding(info.Id));
                clueY += 36;
            }
            y += 156;

            var payments = Panel(page, "CasePaymentCount", y, 66, CatalogCard, true);
            Say(payments, 6, 27, $"Дни оплаты по делу · {progress.paymentDays.Count}/{config.requiredPaymentDays}", 16, true, CatalogInk, left: 13);
            Say(payments, 34, 22, "Одна демооплата за виртуальный день.", 12, false, CatalogMuted, left: 13);
            y += 74;
            var promo = Panel(page, "CasePaymentStreak", y, 75, CatalogMint, false);
            Say(promo, 6, 25, $"Лучшая серия · {streak}/{RewardService.DemoRequiredDays} подряд", 16, true, CatalogDarkGreen, left: 13);
            Say(promo, 33, 34, $"Для тестовых бонусов серия должна попасть в первые {RewardService.DemoDurationDays} дней дела.", 12, false, CatalogInk, left: 13, right: 13);
            y += 83;
            var rewards = Panel(page, "CaseRewards", y, 111, CatalogCard, true);
            Say(rewards, 6, 25, "Награды", 17, true, CatalogInk, left: 13);
            DrawCaseRewardTile(rewards, 36, $"{config.rewardCoins} монет · {config.rewardXp} XP",
                progress.rewardClaimed ? "Получено" : canClaim ? "Доступно" : "После раскрытия", CatalogGold);
            DrawCaseRewardTile(rewards, 72, $"{RewardService.DemoRewardAmount} Спасибо · демо",
                received ? "Получено" : bank ? "Доступно" : "Дело и серия", CatalogMint);
            y += 120;
            if (bank && canClaim)
            {
                kit.Button(Row("DemoReward", y, 40), "Забрать тестовые бонусы Спасибо", ClaimDemoReward, false, 14);
                y += 48;
            }
            if (game.IsSmilePayConnected)
            {
                y = DrawPaymentControls(y, secondary: true);
            }
            else if (primaryId != "ReviewOffer")
            {
                kit.Button(Row("ReviewOffer", y, 41), "Условия и демоподключение", OpenSmilePayOffer, false, 14);
                y += 49;
            }
            return y + 8;
        }

        private void DrawCaseRewardTile(RectTransform parent, float y, string amount, string state, Color fill)
        {
            var row = Slot(parent, "Reward", y, 30, 10, 10);
            kit.Box(row, fill);
            Say(row, 0, 30, amount, 13, true, CatalogInk, left: 8, right: 99);
            Say(row, 0, 30, state, 11, true, CatalogDarkGreen, TextAlignmentOptions.MidlineRight, 140, 8);
        }

        private float DrawCaseMessage(float y)
        {
            if (string.IsNullOrEmpty(caseMessage))
            {
                return y;
            }
            var note = Panel(page, "CaseFeedback", y, 38, CatalogMint, false);
            Say(note, 0, 38, caseMessage, 13, true, CatalogDarkGreen, left: 10, right: 10);
            return y + 46;
        }

        private void ClaimCaseReward()
        {
            caseMessage = game.Rewards.TryClaimInvestigationReward(CaseId) ? "Игровая награда получена" : "Не удалось получить награду";
            Refresh();
        }

        private void ClaimDemoReward()
        {
            caseMessage = game.Rewards.TryClaimDemoReward() ? "Демобонусы получены" : "Не удалось получить бонусы";
            Refresh();
        }

        private void ShowCaseCelebration(int coins, int xp, bool bonusReady)
        {
            CloseCaseCelebration();
            caseCelebration = CityUiKit.Rect("CaseCelebration", root);
            CityUiKit.Stretch(caseCelebration);
            CityUiKit.Image(caseCelebration, new Color(.07f, .24f, .18f, .68f), raycast: true);
            var card = CityUiKit.Rect("CelebrationCard", caseCelebration);
            card.anchorMin = new Vector2(.06f, .5f);
            card.anchorMax = new Vector2(.94f, .5f);
            card.sizeDelta = new Vector2(0, 356);
            kit.Box(card, CatalogCard);
            FillCardArtwork(card, "final-reward-paper");
            Pic(Slot(card, "Lupik", 12, 104, 74, 74), CityIcons.Art(LupikArt(LupikMood.Happy)), Color.white);
            Say(card, 116, 42, "Дело раскрыто!", 28, true, CatalogDarkGreen, TextAlignmentOptions.Center, 10, 10);
            Say(card, 162, 47, "Улыбки вернулись в город. Лупик благодарит за помощь!", 15, false, CatalogInk, TextAlignmentOptions.Center, 16, 16);
            var tiles = Slot(card, "Rewards", 218, 52, 15, 15);
            CelebrationTile(tiles, 0, .5f, $"{coins} монет", CatalogMint);
            CelebrationTile(tiles, .5f, 1, $"{xp} XP", CatalogGold);
            Say(card, 273, 23, bonusReady ? "50 тестовых бонусов Спасибо тоже доступны." : "Забери награду в карточке дела.",
                12, false, CatalogMuted, TextAlignmentOptions.Center, 12, 12);
            kit.Button(Slot(card, "Continue", 301, 43, 15, 15), "Продолжить", CloseCaseCelebration, true, 17);
        }

        private void CelebrationTile(RectTransform parent, float start, float end, string amount, Color fill)
        {
            var tile = CityUiKit.Rect("Prize", parent);
            CityUiKit.RowFraction(tile, start, end, 4);
            kit.Box(tile, fill);
            Say(tile, 0, 52, amount, 17, true, CatalogDarkGreen, TextAlignmentOptions.Center, 4, 4);
        }

        private void CloseCaseCelebration()
        {
            if (caseCelebration != null)
            {
                caseCelebration.gameObject.SetActive(false);
                Destroy(caseCelebration.gameObject);
                caseCelebration = null;
            }
        }


        private void FillCardArtwork(RectTransform card, string art)
        {
            var picture = CityUiKit.Rect("Artwork", card);
            CityUiKit.Stretch(picture);
            CityUiKit.Image(picture, Color.white, CityIcons.Art(art));
            card.gameObject.AddComponent<UnityEngine.UI.Mask>();
        }

        private float DrawPaymentControls(float y, bool secondary = false)
        {
            var progress = game.Investigations.GetProgress(CaseId);
            if (progress != null && !progress.isCompleted && progress.paymentDays.Count == 0 && progress.collectedClues.Count > 0)
            {
                y = DrawLupikTip(y, "Первая демооплата дня пополнит энергию. Для бонуса отмечай оплату три дня подряд.");
            }
            var payment = Row("PaymentDemo", y, 112);
            kit.Box(payment, Color.white, true);
            LabelIn(payment, $"Демо · {game.Emulator.CurrentDate:dd.MM.yyyy}", 4, 23, 15, true, kit.Accent, TextAlignmentOptions.Left);
            LabelIn(payment, "Демо · первая оплата дня пополняет энергию", 27, 20, 13, false, kit.Ink, TextAlignmentOptions.Left);
            var actions = CityUiKit.Rect("Actions", payment);
            CityUiKit.TopRow(actions, 52, 48, 6, 6);
            var pay = CityUiKit.Rect("Pay", actions);
            CityUiKit.RowFraction(pay, 0, .54f);
            bool paid = game.Emulator.HasPaidCurrentDay();
            kit.Button(pay, paid ? "Оплата учтена" : "Оплата улыбкой", () =>
            {
                caseMessage = game.Emulator.TryPay() ? "Демооплата учтена · энергия пополнена" : "Оплата не зарегистрирована";
                Refresh();
            }, !paid && !secondary, 14).interactable = !paid;
            var tomorrow = CityUiKit.Rect("NextDay", actions);
            CityUiKit.RowFraction(tomorrow, .54f, 1);
            kit.Button(tomorrow, "Следующий день", () =>
            {
                caseMessage = game.Emulator.NextDay() ? "" : "Не удалось сохранить дату";
                Refresh();
            }, paid && !secondary, 14);
            if (view == ScreenView.Benefit && caseMessage.Length > 0)
            {
                Label(caseMessage, y + 108, 30, 14);
                return y + 142;
            }
            return y + 120;
        }
    }
}
