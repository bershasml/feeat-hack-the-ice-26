using UnityEngine;

namespace DeloMiniGames
{
    public sealed partial class MiniGamesPanel
    {
        private sealed class Question
        {
            public readonly string Prompt;
            public readonly string[] Answers;
            public readonly int Correct;
            public readonly string Explanation;

            public Question(string prompt, int correct, string explanation, params string[] answers)
            {
                Prompt = prompt;
                Answers = answers;
                Correct = correct;
                Explanation = explanation;
            }
        }

        private static readonly Question[] Questions =
        {
            new Question("Вам звонят из «банка» и просят код из СМС. Что сделать?", 1,
                "Код подтверждает действие от вашего имени. Завершите звонок и свяжитесь с банком через его приложение.",
                "Назвать только первые цифры", "Завершить звонок", "Продиктовать весь код"),
            new Question("На терминале сумма выше цены покупки. Ваш следующий шаг?", 0,
                "Проверьте сумму до подтверждения. Попросите кассира исправить её.",
                "Попросить проверить сумму", "Подтвердить оплату", "Ввести ПИН дважды"),
            new Question("В сообщении обещают бонус за переход по ссылке. Где проверить предложение?", 2,
                "Откройте приложение банка самостоятельно. Надпись на ссылке и логотип можно подделать.",
                "На странице из сообщения", "В ответе отправителя", "В официальном приложении"),
            new Question("Знакомый срочно просит перевод в чате. Как проверить просьбу?", 1,
                "Позвоните знакомому по сохранённому номеру. Сообщение мог отправить тот, кто получил доступ к аккаунту.",
                "Сверить фото профиля", "Позвонить по знакомому номеру", "Сразу перевести часть суммы"),
            new Question("Вы заметили незнакомое списание. Как поступить?", 2,
                "Сразу сообщите о списании банку через официальный канал. Так банк сможет помочь защитить счёт.",
                "Подождать следующей выписки", "Опубликовать данные карты", "Связаться с банком через приложение")
        };

        private int questionIndex;
        private int quizScore;
        private int chosenAnswer;

        private void ResetQuiz()
        {
            questionIndex = 0;
            quizScore = 0;
            chosenAnswer = -1;
        }

        private void DrawQuiz()
        {
            Label(root, "Академия финансовой грамотности", .06f, .10f, .88f, .08f, 42);
            if (questionIndex == Questions.Length)
            {
                bool passed = quizScore >= 4;
                Label(root, passed ? "Проверка пройдена" : "Попробуйте ещё раз", .06f, .30f, .88f, .08f, 42);
                Label(root, $"Верных ответов: {quizScore} из {Questions.Length}", .06f, .40f, .88f, .08f);
                ButtonAt(passed ? "Вернуться в город" : "Пройти ещё раз", .10f, .65f, .80f, .09f, () =>
                {
                    if (passed)
                    {
                        RequestClose();
                        return;
                    }
                    ResetQuiz();
                    Draw();
                });
                return;
            }

            int current = questionIndex;
            Question question = Questions[current];
            Label(root, $"Вопрос {current + 1} из {Questions.Length} · Для зачёта нужно 4 верных ответа",
                .07f, .20f, .86f, .055f, 27);
            Label(root, question.Prompt, .07f, .27f, .86f, .12f, 39);
            for (int i = 0; i < question.Answers.Length; i++)
            {
                int answer = i;
                ButtonAt(question.Answers[i], .08f, .405f + i * .09f, .84f, .075f, () =>
                {
                    if (current != questionIndex || chosenAnswer >= 0)
                    {
                        return;
                    }
                    chosenAnswer = answer;
                    if (answer == question.Correct)
                    {
                        quizScore++;
                    }
                    Draw();
                }, chosenAnswer >= 0 && i == question.Correct);
            }

            if (chosenAnswer >= 0)
            {
                string verdict = chosenAnswer == question.Correct ? "Верно. " : "Ответ неверный. ";
                Label(root, verdict + question.Explanation, .07f, .69f, .86f, .16f, 30);
                ButtonAt(current + 1 == Questions.Length ? "Узнать результат" : "Дальше", .16f, .87f, .68f, .075f, () =>
                {
                    if (current != questionIndex)
                    {
                        return;
                    }
                    questionIndex++;
                    chosenAnswer = -1;
                    Draw();
                    if (questionIndex == Questions.Length && quizScore >= 4)
                    {
                        Report("financial_quiz");
                    }
                });
            }
        }
    }
}
