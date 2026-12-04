using DeloMiniGames;
using TMPro;
using Ulybograd.Core.Services;
using UnityEngine;

namespace DeloUlybki.City
{
    public sealed partial class UIManager
    {
        private const string CaseId = RewardService.DemoInvestigationId;
        private string caseMessage = "";

        private void OpenCase()
        {
            if (game.Investigations.GetProgress(CaseId) == null && !game.Dialogue.IsActive)
            {
                game.Dialogue.TryStart(game.InvestigationIntro);
            }
            caseMessage = "";
            Navigate(ScreenView.Tasks);
        }

        private float DrawCase(float y)
        {
            var config = game.Investigations.GetConfig(CaseId);
            var progress = game.Investigations.GetProgress(CaseId);
            Label(config.title, y, 42, 22, true);
            y += 44;
            Label(config.description.Trim(), y, 44);
            y += 48;
            if (game.Dialogue.IsActive)
            {
                var line = game.Dialogue.CurrentLine;
                var card = Row("IntroLine", y, 104);
                kit.Box(card, Color.white, true);
                Sprite portrait = line.portrait;
                if (portrait == null && line.speaker == "Детектив")
                {
                    portrait = CityIcons.Art(LupikArt(game.Dialogue.CurrentIndex + 1 == game.Dialogue.TotalLines
                        ? LupikMood.Confident : LupikMood.Thinking));
                }
                if (portrait != null)
                {
                    Pic(AtRight(card, "Portrait", 8, 18, 76, 76), portrait, Color.white);
                    Write(At(card, "Speaker", 12, 8, 240, 24), line.speaker, 16, true, kit.Ink);
                    Write(At(card, "Line", 12, 34, 238, 64), line.text, 15, false, kit.Ink);
                }
                else
                {
                    LabelIn(card, line.speaker, 8, 24, 16, true, kit.Ink, TextAlignmentOptions.Left);
                    LabelIn(card, line.text, 34, 64, 15, false, kit.Ink, TextAlignmentOptions.Left);
                }
                y += 112;
                bool last = game.Dialogue.CurrentIndex + 1 == game.Dialogue.TotalLines;
                kit.Button(Row("NextLine", y, 44), last ? "Открыть дело" : "Дальше", () =>
                {
                    game.Dialogue.Next();
                    if (last && game.Investigations.GetProgress(CaseId) == null)
                    {
                        caseMessage = "Не удалось открыть дело. Попробуйте ещё раз";
                    }
                    Refresh();
                }, true);
                y += 52;
            }
            else if (progress == null)
            {
                kit.Button(Row("StartCase", y, 46), "Поговорить с управляющим", OpenCase, true);
                y += 54;
            }
            else
            {
                Label(progress.isCompleted ? "Дело раскрыто" : $"Собрано улик: {progress.collectedClues.Count} из 3",
                    y, 34, 17, true);
                y += 38;
                var firstMissing = progress.isCompleted ? null : NextClue(progress);
                if (firstMissing != null && progress.collectedClues.Count == 0)
                {
                    y = DrawLupikTip(y, "Зайди в кафе и выиграй в «Витрине», чтобы получить первую улику.", LupikMood.Thinking);
                }
                foreach (var info in CityLocations.All)
                {
                    if (info.ClueId == null)
                    {
                        continue;
                    }
                    bool found = progress.collectedClues.Contains(info.ClueId);
                    string title = info.Game == MiniGameKind.Match3 ? "Чек из кафе"
                        : info.Game == MiniGameKind.Word ? "Зашифрованное письмо" : "Отметка Академии";
                    kit.Button(Row(info.ClueId, y, 46), found ? title + " · Найдено" : title + " · " + info.Name,
                        () => OpenBuilding(info.Id), GuideEnabled && !found && firstMissing == info, 15);
                    y += 52;
                }
                Label($"Дней с оплатой по делу: {progress.paymentDays.Count} из {config.requiredPaymentDays}", y, 32, 16, true);
                y += 36;
            }

            if (!game.IsSmilePayConnected)
            {
                kit.Button(Row("ReviewOffer", y, 46), "Условия и демоподключение", () => Navigate(ScreenView.Benefit), true);
                y += 54;
            }
            else
            {
                y = DrawPaymentControls(y);
            }

            if (progress != null)
            {
                if (!progress.isCompleted)
                {
                    bool ready = game.Investigations.CanComplete();
                    kit.Button(Row("FinishCase", y, 44), "Завершить расследование", () =>
                    {
                        caseMessage = game.Investigations.TryComplete() ? "Дело раскрыто!" : "Не удалось закрыть дело";
                        Refresh();
                    }, ready).interactable = ready;
                    y += 50;
                }
                bool canClaim = game.Rewards.CanClaimInvestigationReward(CaseId);
                kit.Button(Row("CaseReward", y, 44), progress.rewardClaimed ? "Награда за дело получена"
                    : $"Забрать {config.rewardCoins} монет и {config.rewardXp} XP", () =>
                {
                    caseMessage = game.Rewards.TryClaimInvestigationReward(CaseId) ? "Игровая награда получена" : "Не удалось получить награду";
                    Refresh();
                }, canClaim).interactable = canClaim;
                y += 50;
                int days = game.Rewards.GetDemoPaymentStreak();
                bool bonusReceived = game.Rewards.DemoBonusBalance > 0;
                Label(bonusReceived ? "Демобонусы уже получены" :
                    $"Лучшая серия: {Mathf.Min(days, RewardService.DemoRequiredDays)}/{RewardService.DemoRequiredDays} подряд за первые {RewardService.DemoDurationDays} дней дела. Бонус — после раскрытия.", y, 52, 14);
                y += 54;
                bool bank = game.Rewards.CanClaimDemoReward();
                kit.Button(Row("DemoReward", y, 44), game.Rewards.DemoBonusBalance > 0
                    ? "Получено 50 бонусов Спасибо (демо)" : "Забрать 50 бонусов Спасибо (демо)", () =>
                {
                    caseMessage = game.Rewards.TryClaimDemoReward() ? "Демобонусы получены" : "Не удалось получить бонусы";
                    Refresh();
                }, bank, 14).interactable = bank;
                y += 52;
            }
            if (caseMessage.Length > 0)
            {
                if (caseMessage == "Дело раскрыто!" || caseMessage == "Игровая награда получена" ||
                    caseMessage == "Демобонусы получены")
                {
                    var feedback = Row("CaseFeedback", y, 56);
                    Pic(At(feedback, "Lupik", 5, 1, 55, 54), CityIcons.Art(LupikArt(LupikMood.Happy)), Color.white);
                    Write(Slot(feedback, "CaseMessage", 0, 56, 68, 8), caseMessage, 15, true, kit.Ink);
                    y += 62;
                }
                else
                {
                    Label(caseMessage, y, 32, 14, true);
                    y += 36;
                }
            }
            return y + 8;
        }

        private float DrawPaymentControls(float y)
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
            }, !paid, 14).interactable = !paid;
            var tomorrow = CityUiKit.Rect("NextDay", actions);
            CityUiKit.RowFraction(tomorrow, .54f, 1);
            kit.Button(tomorrow, "Следующий день", () =>
            {
                caseMessage = game.Emulator.NextDay() ? "" : "Не удалось сохранить дату";
                Refresh();
            }, paid, 14);
            if (view == ScreenView.Benefit && caseMessage.Length > 0)
            {
                Label(caseMessage, y + 108, 30, 14);
                return y + 142;
            }
            return y + 120;
        }
    }
}
