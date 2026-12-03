using System;
using DeloMiniGames;
using DeloUlybki.City;
using Ulybograd.Core.Data;
using Ulybograd.Core.Services;
using UnityEditor;
using UnityEngine;

namespace DeloUlybki.Editor
{
    public static class PaymentProgressChecks
    {
        [MenuItem("Tools/Дело улыбки/Проверить платёжный прогресс")]
        public static void Run()
        {
            DateTime monday = new DateTime(2026, 1, 5);
            DateTime day = monday;
            var player = new PlayerData();
            player.cityProgress.streak = 7;
            player.cityProgress.achievements.Add("first_payment");
            var quests = new QuestSystem(player, _ => true, () => day);
            var payments = new PaymentService(player, _ => { });
            payments.OnPaymentRegistered += _ => quests.RefreshPayments();

            Check(quests.Streak == 0 && !player.cityProgress.achievements.Contains("first_payment"),
                "Старые победы ошибочно засчитаны как оплаты");
            var attempt = quests.Begin(CityLocation.Cafe);
            var result = new MiniGameResult(attempt.Game, attempt.TaskId, "match_cafe");
            Check(quests.Complete(attempt, result) == QuestOutcome.Saved, "Не засчитана победа");
            Check(quests.Complete(attempt, result) == QuestOutcome.AlreadyDone, "Повторная награда за игру");
            Check(quests.WeeklyChallengeProgress == 0 && !quests.CanClaimCashback, "Победа увеличила платёжный прогресс");

            for (int i = 0; i < QuestSystem.ChallengeTarget; i++)
            {
                day = monday.AddDays(i);
                Check(payments.TryRegisterPayment(day) && !payments.TryRegisterPayment(day), "Нарушена уникальность дня");
                Check(quests.WeeklyChallengeProgress == i + 1 && quests.Streak == i + 1, "Неверный счётчик оплат");
                Check(quests.CanClaimChallenge == (i + 1 == QuestSystem.ChallengeTarget), "Неверное условие недельной цели");
            }

            Check(quests.ClaimCashback() == QuestOutcome.Saved && quests.ClaimCashback() == QuestOutcome.AlreadyDone,
                "Повторный кэшбэк");
            Check(quests.ClaimChallenge() == QuestOutcome.Saved && quests.ClaimChallenge() == QuestOutcome.AlreadyDone,
                "Повторная награда за неделю");
            day = monday.AddDays(7);
            quests.RefreshPayments();
            Check(quests.Streak == 0 && quests.BestStreak == 5 && quests.WeeklyChallengeProgress == 0 &&
                !quests.CanClaimCashback, "Неверный переход на следующую неделю");
            Check(payments.TryRegisterPayment(day) && quests.Streak == 1, "Не началась новая серия");
            Debug.Log("Проверка платёжных дней, серии и недельной цели пройдена");
        }

        private static void Check(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
