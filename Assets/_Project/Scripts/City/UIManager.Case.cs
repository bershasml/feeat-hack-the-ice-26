using System;
using Smiles.Mobile;
using TMPro;
using Ulybograd.Features.Case;
using Ulybograd.Features.MiniGames;
using UnityEngine;

namespace DeloUlybki.City
{
    internal static class CaseOfferCopy
    {
        public const string Terms = "Две покупки с оплатой улыбкой в разные недели и две короткие миссии.";
        public const string Redeem = "Бонусы появятся в «Выгоде» после второй миссии и действуют 30 дней. Чтобы использовать их, покажите тестовый купон на кассе кафе.";
    }

    public sealed partial class UIManager
    {
        private BureauCaseService firstCase;
        private CaseMiniGamesPanel caseGame;
        private Func<BureauDestination> takePendingDestination;
        private Func<CaseResult> retryCaseResult;
        private CaseStage? deepLinkedMission;
        private ScreenView tutorialReturn;
        private int tutorialStep;
        private bool couponVisible;
        private bool roomDialogueHidden;
        private string caseStatus = "";

        private float DrawHome()
        {
            Sprite logo = CityIcons.Art("logo");
            if (logo != null) Pic(At(page, "Logo", 20, 2, 146, 42), logo, Color.white);
            else Say(page, 4, 40, "Бюро улыбок", 26, true, kit.Ink);
            kit.Button(AtRight(page, "Help", 20, 9, 103, 36), "Как играть", OpenTutorial, !firstCase.TutorialSeen, 13);

            Say(page, 52, 26, firstCase.Stage == CaseStage.Invitation ? "Приглашение на кассе" : "Дело о пропавших улыбках",
                22, true, kit.Ink);
            float y = DrawCaseCard(89);

            var stats = Panel(page, "Stats", y, 48, Color.white, true);
            int streak = firstCase.PaymentStreak;
            Stat(stats, 0, "stat_flame", Color.white, streak + " " + Plural(streak, "неделя", "недели", "недель"));
            Stat(stats, 1, "stat_star", Color.white, game.XP + " XP");
            Stat(stats, 2, "stat_clue", Color.white, firstCase.MissionsCompleted + " / 2 улик");
            y += 66;
            Say(page, y, 26, "Твоё бюро", 19, true, kit.Ink);
            var tiles = Slot(page, "Actions", y + 34, 83);
            Tile(tiles, 0, "Карта", "nav_map", Pastels[3], kit.Accent, () => Navigate(ScreenView.Map));
            Tile(tiles, 1, "Мини-игры", "nav_cases", Pastels[1], kit.Accent, () => Navigate(ScreenView.Puzzles));
            Tile(tiles, 2, "Выгода", "icon_gift", Pastels[2], Gold, () => Navigate(ScreenView.Benefit));
            Tile(tiles, 3, "Бюро", "map_bureau", Pastels[4], kit.Accent, () => OpenBuilding(CityLocation.Bureau));
            return y + 132;
        }

        private float DrawCaseCard(float y)
        {
            bool explainOffer = firstCase.Stage <= CaseStage.Connect;
            float cardHeight = explainOffer ? 287 : 224;
            var card = Panel(page, "FirstCase", y, cardHeight, HeroFill, false);
            Say(card, 10, 38, $"{BureauCaseService.BonusAmount} тестовых бонусов", 24, true, kit.Ink);
            Say(card, 47, 26, CaseMessage(), 15, true, kit.Ink);
            float progressY = 76;
            if (explainOffer)
            {
                Say(card, 75, 43, CaseOfferCopy.Terms, 15, false, kit.Ink);
                Say(card, 119, 65, CaseOfferCopy.Redeem, 13, false, BodyText);
                progressY = 184;
            }
            else
            {
                Say(card, 75, 44, CaseDetail(), 14, false, BodyText);
                progressY = 120;
            }

            Say(card, progressY, 20, $"{firstCase.MissionsCompleted} из 2 миссий", 13, true, kit.Accent);
            Bar(card, progressY + 25, 8, 20, 20, firstCase.MissionsCompleted / 2f, kit.Accent);
            kit.Button(Slot(card, "NextStep", progressY + 42, 48), retryCaseResult == null ? CaseActionText() : "Повторить сохранение",
                retryCaseResult == null ? AdvanceCase : RetryCaseResult, true, 16);
            return DrawCaseStatus(y + cardHeight + 14, false);
        }

        private string CaseMessage()
        {
            switch (firstCase.Stage)
            {
                case CaseStage.Invitation: return "За первое дело";
                case CaseStage.Intro: return "Детектив ждёт в кафе";
                case CaseStage.Connect: return "Вступительное задание пройдено";
                case CaseStage.FirstPayment: return "Оплата улыбкой подключена";
                case CaseStage.FirstMission: return "Первая оплата зачтена";
                case CaseStage.ReturnToCase: return "Первая улика на доске";
                case CaseStage.SecondPayment: return "Ждём вторую оплату";
                case CaseStage.SecondMission: return "Вторая оплата зачтена";
                case CaseStage.RewardReady: return "Дело раскрыто";
                default: return "Дело закрыто";
            }
        }

        private string CaseDetail()
        {
            switch (firstCase.Stage)
            {
                case CaseStage.FirstPayment: return "Оплатите первую обычную покупку улыбкой. Она откроет первую улику.";
                case CaseStage.FirstMission: return "Бариста подскажет, что искать среди находок.";
                case CaseStage.ReturnToCase: return "Вернитесь к делу. Следующая оплата в другую неделю откроет финальную улику.";
                case CaseStage.SecondPayment:
                    return $"Демо проведёт покупку {firstCase.DemoPaymentDate:dd.MM.yyyy}. Для дела нужна другая календарная неделя.";
                case CaseStage.SecondMission: return "Разгадайте слово на доске объявлений экопарка.";
                case CaseStage.RewardReady: return "Заберите бонусы. Купон сохранится в разделе «Выгода».";
                default: return firstCase.BonusBalance > 0 ? "Тестовый купон доступен в разделе «Выгода»." : "Срок действия тестового купона истёк.";
            }
        }

        private string CaseActionText()
        {
            switch (firstCase.Stage)
            {
                case CaseStage.Invitation: return "Принять приглашение";
                case CaseStage.Intro: return "Осмотреть кафе";
                case CaseStage.Connect: return "Подключить оплату улыбкой";
                case CaseStage.FirstPayment: return "Провести первую тестовую оплату";
                case CaseStage.FirstMission: return "Открыть миссию в кафе";
                case CaseStage.ReturnToCase: return "Вернуться к делу";
                case CaseStage.SecondPayment: return "Провести вторую тестовую оплату";
                case CaseStage.SecondMission: return "Открыть миссию в экопарке";
                default: return "Открыть «Выгоду»";
            }
        }

        private void AdvanceCase()
        {
            if (!CanNavigate) return;
            caseStatus = "";
            switch (firstCase.Stage)
            {
                case CaseStage.Invitation:
                    if (ApplyCaseResult(firstCase.AcceptInvitation())) OpenBuilding(CityLocation.Cafe);
                    break;
                case CaseStage.Intro:
                case CaseStage.FirstMission:
                    OpenBuilding(CityLocation.Cafe);
                    break;
                case CaseStage.Connect:
                    if (ApplyCaseResult(firstCase.ConnectSmilePayment()))
                    {
                        BureauMobile.RequestNotificationPermission();
                        Navigate(ScreenView.Tasks);
                    }
                    break;
                case CaseStage.FirstPayment:
                case CaseStage.SecondPayment:
                    if (ApplyCaseResult(firstCase.SimulateNextPayment())) Navigate(ScreenView.Tasks);
                    break;
                case CaseStage.ReturnToCase:
                    if (ApplyCaseResult(firstCase.ResumeCase())) Navigate(ScreenView.Tasks);
                    break;
                case CaseStage.SecondMission:
                    OpenBuilding(CityLocation.EcoPark);
                    break;
                default:
                    Navigate(ScreenView.Benefit);
                    break;
            }
        }

        private float DrawBenefit()
        {
            Heading("Выгода");
            bool ready = firstCase.Stage == CaseStage.RewardReady;
            bool claimed = firstCase.Stage == CaseStage.Completed;
            bool active = firstCase.BonusBalance > 0;
            var card = Panel(page, "Bonus", 66, 264, HeroFill, false);
            Say(card, 12, 40, $"{(claimed ? firstCase.BonusBalance : BureauCaseService.BonusAmount)} тестовых бонусов", 25, true, kit.Ink);
            Say(card, 58, 24, ready ? "Можно забрать" : active ? "Начислено" : claimed ? "Срок действия истёк" : "За дело о пропавших улыбках",
                15, true, kit.Ink);
            string detail = active
                ? $"Действует до {firstCase.BonusExpiresOn:dd.MM.yyyy}. Покажите тестовый купон на кассе кафе в демо."
                : claimed ? $"Купон действовал до {firstCase.BonusExpiresOn:dd.MM.yyyy}."
                : CaseOfferCopy.Terms + " " + CaseOfferCopy.Redeem;
            Say(card, 84, 94, detail, 15, false, BodyText);
            if (ready)
                kit.Button(Slot(card, "Claim", 190, 52), "Забрать тестовый бонус", () => ApplyCaseResult(firstCase.ClaimBonus()), true);
            else if (active)
                kit.Button(Slot(card, "Coupon", 190, 52), couponVisible ? "Скрыть тестовый купон" : "Показать тестовый купон",
                    () => { couponVisible = !couponVisible; RenderPage(); }, true);
            else
                kit.Button(Slot(card, "Case", 190, 52), "К делу", () => Navigate(ScreenView.Tasks), true);

            float y = 345;
            if (couponVisible && active)
            {
                var coupon = Panel(page, "TestCoupon", y, 104, Color.white, true);
                Say(coupon, 10, 26, "Тестовый купон кафе", 16, true, kit.Ink);
                Say(coupon, 41, 40, "УЛЫБКА 50", 25, true, kit.Accent);
                y += 118;
            }
            return DrawCaseStatus(y);
        }

        private float DrawPuzzles()
        {
            Heading("Бесплатные мини-игры");
            Say(page, 60, 52, $"За первую победу в каждой головоломке за день — {BureauCaseService.FreeGameCoins} монет. Монеты можно потратить в магазине.",
                15, false, BodyText);
            kit.Button(Row("Search", 128, 54), "Найди на картинке", () => StartFreePuzzle(CaseMiniGame.HiddenObjects), true);
            kit.Button(Row("Words", 194, 54), "Вордл", () => StartFreePuzzle(CaseMiniGame.Word));
            kit.Button(Row("Match", 260, 54), "Витрина", () => StartFreePuzzle(CaseMiniGame.Match3));
            kit.Button(Row("Shop", 334, 52), "В магазин", () => OpenBuilding(CityLocation.Shop));
            return DrawCaseStatus(400);
        }

        private void OpenTutorial()
        {
            if (!CanNavigate) return;
            tutorialReturn = view;
            tutorialStep = 0;
            Navigate(ScreenView.Tutorial);
        }

        private float DrawTutorial()
        {
            Heading("Как играть");
            var card = Panel(page, "Lesson", 67, 340, HeroFill, false);
            Sprite character = CityIcons.Art(tutorialStep == 1 ? "mascot_frost" : "mascot_lumi");
            if (character != null) Pic(At(card, "Guide", 18, 17, 87, 111), character, Color.white);
            string title;
            string text;
            switch (tutorialStep)
            {
                case 0:
                    title = "Осмотрите кафе";
                    text = "Примите приглашение и найдите предметы на картинке. Список под картинкой подскажет, что искать.";
                    break;
                case 1:
                    title = "Раскройте дело";
                    text = CaseOfferCopy.Terms + " В демо кнопку оплаты можно нажать прямо в игре.";
                    break;
                default:
                    title = "Обустройте бюро";
                    text = "Играйте бесплатно, зарабатывайте монеты и покупайте предметы в магазине. Применённый предмет появится в бюро.";
                    break;
            }
            Say(card, 136, 44, title, 23, true, kit.Ink);
            Say(card, 184, 80, text, 16, false, kit.Ink);
            kit.Button(Slot(card, "Next", 276, 48), tutorialStep == 2 ? "Понятно" : "Дальше", () =>
            {
                if (tutorialStep == 2) FinishTutorial();
                else { tutorialStep++; RenderPage(); }
            }, true);
            kit.Button(Row("Skip", 424, 47), "Пропустить", FinishTutorial);
            return DrawCaseStatus(486);
        }

        private void FinishTutorial()
        {
            if (firstCase.TutorialSeen || ApplyCaseResult(firstCase.FinishTutorial())) Navigate(tutorialReturn);
        }

        private void StartFreePuzzle(CaseMiniGame kind) => StartCasePuzzle(kind, null, firstCase.CompleteFreeGame);

        private void StartStoryPuzzle()
        {
            switch (firstCase.Stage)
            {
                case CaseStage.Intro:
                    StartCasePuzzle(CaseMiniGame.HiddenObjects, "hidden_1", _ => firstCase.CompleteIntro(), ScreenView.Tasks);
                    break;
                case CaseStage.FirstMission:
                    StartCasePuzzle(CaseMiniGame.HiddenObjects, "hidden_2", _ => firstCase.CompleteMission(1), ScreenView.Tasks);
                    break;
                case CaseStage.SecondMission:
                    StartCasePuzzle(CaseMiniGame.Word, "word_7", _ => firstCase.CompleteMission(2), ScreenView.Benefit);
                    break;
            }
        }

        private void StartCasePuzzle(CaseMiniGame kind, string puzzleId, Func<string, CaseResult> saveWin,
            ScreenView? afterWin = null)
        {
            if (!CanNavigate) return;
            if (retryCaseResult != null) { RetryCaseResult(); return; }
            caseStatus = "";
            bool saved = false;
            caseGame = CaseMiniGamesPanel.Show(root, kit.Regular, kind, id =>
            {
                Func<CaseResult> commit = () => saveWin(id);
                CaseResult result = commit();
                saved = result == CaseResult.Saved;
                retryCaseResult = result == CaseResult.SaveFailed ? commit : null;
                string message = afterWin.HasValue ? "" : $"+{(puzzleId == null ? BureauCaseService.FreeGameCoins : BureauCaseService.ParkChallengeCoins)} монет";
                ApplyCaseResult(result, message);
            }, () =>
            {
                caseGame = null;
                if (saved && afterWin.HasValue) Navigate(afterWin.Value);
                else Refresh();
            }, puzzleId, buttonSprite: kit.Card);
            RefreshMapInput();
        }

        private void RetryCaseResult()
        {
            if (retryCaseResult == null) return;
            CaseResult result = retryCaseResult();
            if (result != CaseResult.SaveFailed) retryCaseResult = null;
            ApplyCaseResult(result);
        }

        private bool ApplyCaseResult(CaseResult result, string savedMessage = "")
        {
            switch (result)
            {
                case CaseResult.Saved: caseStatus = savedMessage; break;
                case CaseResult.SaveFailed: caseStatus = "Не удалось сохранить. Попробуйте ещё раз."; break;
                case CaseResult.AlreadyCompleted: caseStatus = "Награда за эту головоломку уже получена."; break;
                case CaseResult.SameWeek: caseStatus = "Для второй покупки нужна следующая неделя."; break;
                case CaseResult.AlreadyOwned: caseStatus = "Предмет уже в инвентаре."; break;
                case CaseResult.InsufficientCoins: caseStatus = "Не хватает монет."; break;
                default: caseStatus = "Это действие пока недоступно."; break;
            }
            Refresh();
            return result == CaseResult.Saved;
        }

        private float DrawCaseStatus(float y, bool showRetry = true)
        {
            if (!string.IsNullOrEmpty(caseStatus))
            {
                Say(page, y, 38, caseStatus, 14, true, kit.Ink);
                y += 42;
            }
            if (showRetry && retryCaseResult != null)
            {
                kit.Button(Row("Retry", y, 48), "Повторить сохранение", RetryCaseResult, true);
                y += 58;
            }
            return y;
        }

        private void CheckMobileDestination()
        {
            if (!CanNavigate) return;
            if (deepLinkedMission.HasValue)
            {
                CaseStage mission = deepLinkedMission.Value;
                deepLinkedMission = null;
                if (view == ScreenView.Building && firstCase.Stage == mission)
                    StartStoryPuzzle();
                return;
            }
            BureauDestination destination = takePendingDestination?.Invoke() ?? BureauDestination.None;
            if (destination == BureauDestination.None && !BureauMobile.TryTakeDestination(out destination)) return;
            caseStatus = "";
            switch (destination)
            {
                case BureauDestination.MissionOne:
                    if (firstCase.Stage == CaseStage.FirstMission)
                    {
                        deepLinkedMission = CaseStage.FirstMission;
                        OpenBuilding(CityLocation.Cafe);
                    }
                    else Navigate(ScreenView.Tasks);
                    break;
                case BureauDestination.MissionTwo:
                    if (firstCase.Stage == CaseStage.SecondMission)
                    {
                        deepLinkedMission = CaseStage.SecondMission;
                        OpenBuilding(CityLocation.EcoPark);
                    }
                    else Navigate(ScreenView.Tasks);
                    break;
                case BureauDestination.Benefit: Navigate(ScreenView.Benefit); break;
                case BureauDestination.Collection: Navigate(ScreenView.Collection); break;
                case BureauDestination.FreePuzzle: Navigate(ScreenView.Puzzles); break;
                default: Navigate(ScreenView.Tasks); break;
            }
        }

        private void PinCaseWidget()
        {
            if (BureauMobile.RequestPinWidget()) return;
            caseStatus = "Откройте список виджетов на главном экране Android и выберите «Бюро улыбок».";
            RenderPage();
        }
    }
}
