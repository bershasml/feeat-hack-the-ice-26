using System.Collections;
using DeloUlybki.UI.Components;
using UnityEngine;
using UnityEngine.UI;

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
            Label(root, "АКАДЕМИЯ", .055f, .088f, .89f, .026f, 25, Muted, TextAnchor.MiddleLeft);
            Label(root, "Финансовая грамотность", .055f, .116f, .89f, .066f, 53, ink, TextAnchor.MiddleLeft);
            if (questionIndex == Questions.Length)
            {
                bool passed = quizScore >= 4;
                var summary = PaperCard(root, "QuizResult", .05f, .24f, .90f, .45f, Card);
                var portrait = Lupik(summary, .32f, .05f, .36f, .48f, passed ? "happy" : "thinking");
                StartCoroutine(Pop(portrait.rectTransform, 1.14f, .32f));
                PuzzleFeedback.For(this).Play(passed ? 4 : 6, PuzzleAudioGroup.Quiz);
                Label(summary, passed ? "Проверка пройдена" : "Попробуй ещё раз", .06f, .57f, .88f, .15f, 44);
                Label(summary, $"Верных ответов: {quizScore} из {Questions.Length}", .06f, .76f, .88f, .14f, 33);
                ButtonAt(passed ? "Вернуться в город" : "Пройти ещё раз", .10f, .75f, .80f, .065f, () =>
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
            Label(root, $"Вопрос {current + 1} из {Questions.Length}", .055f, .185f, .49f, .042f, 29, green, TextAnchor.MiddleLeft);
            Label(root, $"Верно: {quizScore} · Зачёт: 4", .52f, .185f, .425f, .042f, 26, Muted);
            for (int i = 0; i < Questions.Length; i++)
            {
                Color tone = i < current || (i == current && chosenAnswer >= 0) ? green : i == current ? pale : CardLine;
                Rounded(Box(root, "QuestionProgress " + i, .055f + .181f * i, .235f, .165f, .012f), tone);
            }
            var prompt = PaperCard(root, "Question", .05f, .263f, .90f, .126f, Card);
            Label(prompt, question.Prompt, .05f, .07f, .90f, .86f, 38, ink, TextAnchor.MiddleLeft);
            for (int i = 0; i < question.Answers.Length; i++)
            {
                int answer = i;
                var button = ButtonAt(question.Answers[i], .055f, .411f + i * .087f, .89f, .073f, () =>
                {
                    if (current != questionIndex || chosenAnswer >= 0)
                    {
                        return;
                    }
                    chosenAnswer = answer;
                    bool correct = answer == question.Correct;
                    if (correct)
                    {
                        quizScore++;
                    }
                    Draw();
                    PuzzleFeedback.For(this).Play(correct ? 2 : 1, PuzzleAudioGroup.Quiz);
                    PuzzleFeedback.Buzz();
                }, false);
                button.transition = Selectable.Transition.None;
                button.interactable = chosenAnswer < 0;
                if (chosenAnswer >= 0 && (i == question.Correct || i == chosenAnswer))
                {
                    bool correct = i == question.Correct;
                    var label = button.GetComponentInChildren<TMPro.TMP_Text>();
                    label.text = (correct ? "+  " : "×  ") + question.Answers[i];
                    StartCoroutine(ShowAnswer(button.image, label, correct ? green : ErrorColor));
                }
            }

            if (chosenAnswer < 0)
            {
                var guide = PaperCard(root, "AnswerGuide", .05f, .70f, .90f, .23f, Card);
                Lupik(guide, .03f, .12f, .29f, .76f, "thinking");
                Label(guide, "Как поступишь? Выбери ответ, и мы разберём его вместе.",
                    .35f, .10f, .60f, .80f, 31, ink, TextAnchor.MiddleLeft);
            }
            else
            {
                bool correct = chosenAnswer == question.Correct;
                var explanation = PaperCard(root, "Explanation", .05f, .681f, .90f, .179f, Card);
                Lupik(explanation, .04f, .13f, .22f, .71f, correct ? "confident" : "surprised");
                Label(explanation, (correct ? "Верно. " : "Ответ неверный. ") + question.Explanation,
                    .27f, .07f, .68f, .86f, 30, ink, TextAnchor.MiddleLeft);
                StartCoroutine(RevealExplanation(explanation));
                ButtonAt(current + 1 == Questions.Length ? "Узнать результат" : "Дальше", .16f, .889f, .68f, .065f, () =>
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
                        PuzzleRules.Victory(root, regularFont, buttonShape, "Проверка пройдена!", victoryReceipt);
                    }
                });
            }
        }

        private IEnumerator ShowAnswer(Image target, TMPro.TMP_Text label, Color color)
        {
            yield return PuzzleFeedback.Tween(.22f, t =>
            {
                target.color = Color.Lerp(pale, color, t);
                label.color = Color.Lerp(ink, Color.white, t);
            });
        }

        private IEnumerator RevealExplanation(RectTransform card)
        {
            var group = card.gameObject.AddComponent<CanvasGroup>();
            yield return PuzzleFeedback.Tween(.22f, t =>
            {
                group.alpha = t;
                card.localScale = Vector3.one * Mathf.Lerp(.97f, 1, t);
            });
        }
    }
}
