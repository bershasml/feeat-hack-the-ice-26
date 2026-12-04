using System;
using System.Globalization;
using DeloMiniGames;
using TMPro;
using Ulybograd.Core.Services;
using Ulybograd.Features.MiniGames.Memory;
using UnityEngine;

namespace DeloUlybki.City
{
    public sealed partial class UIManager
    {
        private enum IntroStep { Invite, Detective, Practice, Offer, Connected }

        private IntroStep introStep;
        private MemoryGame practice;
        private string connectionMessage = "";

        private void EndOnboarding(bool openCase)
        {
            if (!game.FinishOnboarding())
            {
                connectionMessage = "Не удалось сохранить обучение. Попробуйте ещё раз";
                Refresh();
                return;
            }
            if (!openCase)
            {
                SkipGuide();
            }
            connectionMessage = "";
            SetView(ScreenView.Home);
            if (openCase)
            {
                OpenCase();
            }
        }

        private void AdvanceIntro(IntroStep next)
        {
            introStep = next;
            page.anchoredPosition = Vector2.zero;
            RenderPage();
        }

        private float DrawOnboarding()
        {
            switch (introStep)
            {
                case IntroStep.Invite:
                    Heading("Бюро улыбок");
                    IntroArt("bureau-logo", 77);
                    Label("Улыбки исчезают. Городу нужен детектив!", 289, 76, 22, true);
                    kit.Button(Row("IntroNext", 384, 54), "Вступить в Бюро", () => AdvanceIntro(IntroStep.Detective), true);
                    return DrawSkip(456);
                case IntroStep.Detective:
                    Heading("Знакомься, Лупик");
                    IntroArt(LupikArt(LupikMood.Confident), 77);
                    Label("Ты — новый детектив Бюро. Начни с тренировки: найди одинаковые предметы в архиве.", 289, 76, 19);
                    kit.Button(Row("IntroNext", 384, 54), "Начать бесплатную игру", () =>
                    {
                        practice = new MemoryGame(2);
                        AdvanceIntro(IntroStep.Practice);
                    }, true);
                    return DrawSkip(456);
                case IntroStep.Practice:
                    return DrawPractice();
                case IntroStep.Offer:
                    Heading("Выгода от оплаты улыбкой");
                    return DrawSkip(DrawOffer(64, true));
                default:
                    Heading("Демоподключение готово");
                    IntroArt("blik", 77);
                    Label("Теперь можно отмечать дни с демооплатой. Начни расследование, чтобы получить тестовые бонусы.", 289, 84, 18);
                    kit.Button(Row("IntroCity", 392, 54), "В город и к расследованию", () => EndOnboarding(true), true);
                    return DrawSkip(462);
            }
        }

        private void IntroArt(string name, float y)
        {
            var row = Row("Illustration", y, 188);
            CityUiKit.SpriteIcon(row, CityIcons.Art(name), 8);
        }

        private float DrawSkip(float y)
        {
            kit.Button(Row("SkipIntro", y, 44), "Пропустить и войти в город", () => EndOnboarding(false));
            if (connectionMessage.Length > 0)
            {
                Label(connectionMessage, y + 48, 38, 14);
            }
            return y + 90;
        }

        private float DrawPractice()
        {
            Heading("Тренировка детектива");
            var feedback = Row("PracticeFeedback", 68, 56);
            Pic(At(feedback, "Lupik", 5, 1, 55, 54),
                CityIcons.Art(LupikArt(practice.IsWon ? LupikMood.Happy : LupikMood.Thinking)), Color.white);
            Write(Slot(feedback, "PracticeMessage", 0, 56, 68, 8),
                practice.IsWon ? "Отлично! Обе пары найдены." : "Открой две пары одинаковых предметов.",
                17, false, kit.Ink);
            for (int i = 0; i < practice.CardCount; i++)
            {
                int index = i;
                var row = Row("PracticeRow", 145 + (i / 2) * 122, 108);
                var card = CityUiKit.Rect("Practice" + i, row);
                float start = i % 2 * .5f;
                CityUiKit.RowFraction(card, start, start + .5f, 6);
                bool open = practice.IsOpen(i);
                kit.Button(card, "", () =>
                {
                    if (practice.TryOpen(index))
                    {
                        RenderPage();
                    }
                }, !open).interactable = !open && !practice.IsWaiting && !practice.IsWon;
                string art = open ? (practice.GetCard(i) == 0 ? "case_folder" : "frost") : "welcome-mark";
                CityUiKit.SpriteIcon(card, CityIcons.Art(art), 18);
            }
            if (practice.IsWaiting)
            {
                kit.Button(Row("PracticeAgain", 396, 48), "Закрыть карточки", () =>
                {
                    practice.CloseUnmatched();
                    RenderPage();
                });
            }
            if (practice.IsWon)
            {
                kit.Button(Row("IntroNext", 396, 48), "Узнать о бонусах", () => AdvanceIntro(IntroStep.Offer), true);
            }
            return DrawSkip(458);
        }

        private float DrawBenefit()
        {
            Heading("Выгода");
            float y = DrawOffer(63, false);
            if (game.IsSmilePayConnected && game.Investigations.GetProgress(CaseId) is { isCompleted: false })
            {
                y = DrawPaymentControls(y);
            }
            Label($"Тестовые бонусы Спасибо: {game.Rewards.DemoBonusBalance}", y, 42, 17, true);
            Label($"Игровой кошелёк: {game.Wallet.Balance} монет", y + 44, 35, 15);
            kit.Button(Row("WeeklyOffer", y + 88, 44), "Игровые награды за демооплаты", () => Navigate(ScreenView.Challenges));
            return y + 147;
        }

        private float DrawOffer(float y, bool onboarding)
        {
            var reward = game.Rewards;
            var progress = game.Investigations.GetProgress(CaseId);
            int days = reward.GetDemoPaymentProgress();
            int required = RewardService.DemoRequiredDays;
            int window = RewardService.DemoDurationDays;
            int amount = RewardService.DemoRewardAmount;
            int clues = progress?.collectedClues.Count ?? 0;
            bool claimed = reward.DemoBonusBalance > 0;
            bool expired = days < required && progress != null &&
                DateTime.TryParseExact(progress.startedOn, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out DateTime start) && (game.Emulator.CurrentDate - start).Days >= window;
            var card = Row("SmilePayOffer", y, 192);
            kit.Box(card, DeloUlybki.UI.Components.BureauStyle.Mint, true);
            LabelIn(card, $"{amount} тестовых бонусов Спасибо", 8, 43, 22, true, kit.Ink, TextAlignmentOptions.Left);
            LabelIn(card, $"Отметь {required} разных дня с оплатой улыбкой за первые {window} дней дела. Собери три улики и заверши расследование.",
                53, 65, 16, false, kit.Ink, TextAlignmentOptions.Left);
            LabelIn(card, "После получения бонусы появятся здесь, в разделе «Выгода».",
                121, 46, 14, false, kit.Ink, TextAlignmentOptions.Left);
            y += 193;
            Label(game.IsSmilePayConnected ? "Демо подключено · операции эмулируются" : "Демо · банковские операции эмулируются",
                y, 31, 13, true);
            y += 36;
            Label($"Дни оплаты в срок {days}/{required} · Улики {clues}/3", y, 33, 15, true);
            y += 38;

            if (claimed)
            {
                var feedback = Row("BonusFeedback", y, 50);
                Pic(At(feedback, "Lupik", 5, 1, 50, 48), CityIcons.Art(LupikArt(LupikMood.Happy)), Color.white);
                Write(Slot(feedback, "BonusMessage", 0, 50, 64, 8), "Бонусы получены", 17, true, kit.Ink);
            }
            else if (!game.IsSmilePayConnected)
            {
                Label("Демоподключение без биометрии и обращения в банк", y, 37, 14);
                y += 41;
                kit.Button(Row("ConnectSmilePay", y, 50), "Подключить оплату улыбкой (демо)", () =>
                {
                    if (!game.ConnectSmilePay())
                    {
                        connectionMessage = "Не удалось сохранить подключение. Попробуйте ещё раз";
                        Refresh();
                        return;
                    }
                    connectionMessage = "";
                    if (onboarding)
                    {
                        AdvanceIntro(IntroStep.Connected);
                    }
                    else
                    {
                        Refresh();
                    }
                }, true);
                y += 8;
            }
            else if (onboarding)
            {
                kit.Button(Row("IntroCity", y, 50), "В город и к расследованию", () => EndOnboarding(true), true);
                y += 8;
            }
            else if (reward.CanClaimDemoReward())
            {
                kit.Button(Row("ClaimOffer", y, 50), $"Забрать {amount} тестовых бонусов", () =>
                {
                    connectionMessage = reward.TryClaimDemoReward() ? "" : "Не удалось получить бонусы";
                    Refresh();
                }, true);
                y += 8;
            }
            else if (expired || progress?.isCompleted == true)
            {
                Label("Срок акции по этому делу закончился", y, 43, 16, true);
            }
            else
            {
                string action = progress == null ? "Начать расследование"
                    : clues < 3 ? "Собрать улики"
                    : days < required ? "Отметить день оплаты ниже" : "Завершить расследование";
                if (progress != null && clues == 3 && days < required)
                {
                    Label(action, y, 43, 16, true);
                }
                else
                {
                    kit.Button(Row("OfferNext", y, 48), action, OpenCase, true);
                }
            }

            if (!onboarding && connectionMessage.Length > 0)
            {
                Label(connectionMessage, y + 55, 39, 14);
                y += 44;
            }
            return y + 57;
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
