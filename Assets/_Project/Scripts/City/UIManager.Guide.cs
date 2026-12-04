using System;
using TMPro;
using Ulybograd.Core.Data;
using Ulybograd.Core.Services;
using UnityEngine;

namespace DeloUlybki.City
{
    public sealed partial class UIManager
    {
        private enum LupikMood { Thinking, Surprised, Confident, Happy }

        private static string LupikArt(LupikMood mood) => "lupik-" + mood.ToString().ToLowerInvariant();

        public const string GuideSkippedKey = "delo_ulybki.city_guide_skipped";
        private bool GuideEnabled => PlayerPrefs.GetInt(GuideSkippedKey, 0) == 0;

        private void SkipGuide()
        {
            PlayerPrefs.SetInt(GuideSkippedKey, 1);
            PlayerPrefs.Save();
        }

        private CityLocationInfo NextClue(InvestigationData progress)
        {
            foreach (var info in CityLocations.All)
            {
                if (info.ClueId != null && !progress.collectedClues.Contains(info.ClueId))
                {
                    return info;
                }
            }
            return null;
        }

        private (string Label, string Hint, Action Open) GetHomeAction(InvestigationData progress)
        {
            if (progress == null)
            {
                return (game.Dialogue.IsActive ? "Продолжить разговор" : "Начать расследование",
                    "Поговори с управляющим, чтобы открыть дело.", OpenCase);
            }
            if (progress.isCompleted)
            {
                if (game.Rewards.CanClaimInvestigationReward(CaseId))
                {
                    return ("Забрать награду за дело", "Дело раскрыто. Монеты и XP ждут тебя!", () => FocusCaseAction("CaseReward"));
                }
                if (game.Rewards.CanClaimDemoReward())
                {
                    return ("Забрать тестовые бонусы", "Тестовые бонусы уже доступны в разделе «Бонусы».", OpenSmilePayOffer);
                }
                if (game.Rewards.GetDemoPaymentStreak() < RewardService.DemoRequiredDays &&
                    game.Rewards.DemoBonusBalance == 0 &&
                    DateTime.TryParseExact(progress.startedOn, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.None, out DateTime start) &&
                    (game.Emulator.CurrentDate - start).Days < RewardService.DemoDurationDays)
                {
                    return ("Продолжить серию оплат", "Для бонусов нужны три демооплаты подряд в срок акции.", OpenSmilePayOffer);
                }
                return ("Открыть головоломки", "", () => Navigate(ScreenView.Puzzles));
            }
            if (game.Investigations.CanComplete())
            {
                return ("Завершить расследование", "Все условия выполнены. Закрой дело и забери награду.", () => FocusCaseAction("FinishCase"));
            }

            var clue = NextClue(progress);
            bool firstPayment = progress.collectedClues.Count == 1 &&
                game.Payments.TotalPaymentDays == 0 && game.IsSmilePayConnected;
            if (clue != null && !firstPayment)
            {
                return ($"За уликой · {clue.Name}", progress.collectedClues.Count == 0
                    ? "Первая улика в кафе. Зайди туда и пройди задание."
                    : "Следующая улика ждёт в новой локации.",
                    () => OpenBuilding(clue.Id));
            }
            if (!game.IsSmilePayConnected)
            {
                return ("Посмотреть условия демооплаты",
                    "Для дела нужны дни с оплатой. В игры можно играть без подключения.",
                    OpenSmilePayOffer);
            }
            return (game.Emulator.HasPaidCurrentDay() ? "К следующему платёжному дню" : "К оплате улыбкой",
                "Первая демооплата дня пополняет энергию. Для бонусов нужны три дня подряд.",
                () => FocusCaseAction("PaymentDemo"));
        }

        private void FocusCaseAction(string name)
        {
            OpenCase();
            var row = page.Find(name) as RectTransform;
            if (row != null)
            {
                float max = Mathf.Max(0, page.rect.height - scroll.viewport.rect.height);
                page.anchoredPosition = new Vector2(0, Mathf.Clamp(-row.offsetMax.y - 112, 0, max));
            }
        }

        private float DrawLupikTip(float y, string message, LupikMood mood = LupikMood.Confident)
        {
            if (!GuideEnabled)
            {
                return y;
            }
            var card = Row("LupikTip", y, 94);
            kit.Box(card, HeroFill, false);
            Pic(At(card, "Lupik", 7, 15, 52, 64), CityIcons.Art(LupikArt(mood)), Color.white);
            kit.Text(Slot(card, "LupikName", 8, 20, 64, 8), "Лупик", 13, true, kit.Ink, TextAlignmentOptions.Left);
            kit.Text(Slot(card, "LupikMessage", 28, 62, 64, 8), message, 14, false, kit.Ink, TextAlignmentOptions.Left);
            return y + 101;
        }

        private void DismissGuide()
        {
            SkipGuide();
            Refresh();
        }
    }
}
