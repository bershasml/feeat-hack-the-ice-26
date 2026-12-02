using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Ulybograd.Core;

namespace Ulybograd.Features.MiniGames.Words
{
    public class WordsController : MonoBehaviour
    {
        [SerializeField] private Transform lettersContainer;
        [SerializeField] private Button letterPrefab;

        [SerializeField] private TMP_Text hintText;
        [SerializeField] private TMP_Text answerText;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text resultText;

        [SerializeField] private Button submitButton;

        private WordsGame game;

        private readonly List<Button> buttons =
            new List<Button>();

        private readonly List<int> selected =
            new List<int>();

        private void Start()
        {
            NewGame();
        }

        public void NewGame()
        {
            game = new WordsGame();

            selected.Clear();
            resultText.text = "";

            Refresh();
        }

        // Создание кнопок с буквами
        private void CreateButtons(int count)
        {
            while (buttons.Count < count)
            {
                int index = buttons.Count;

                Button button = Instantiate(
                    letterPrefab, lettersContainer);

                button.onClick.AddListener(
                    () => SelectLetter(index));

                buttons.Add(button);
            }
        }

        private void SelectLetter(int index)
        {
            if (game.IsWon || selected.Contains(index) ||
                index < 0 || index >= game.CurrentLetters.Length)
            {
                return;
            }

            selected.Add(index);

            resultText.text = "";

            Refresh();
        }

        public void Undo()
        {
            if (game.IsWon || selected.Count == 0)
            {
                return;
            }

            selected.RemoveAt(selected.Count - 1);

            resultText.text = "";

            Refresh();
        }

        public void ClearAnswer()
        {
            if (game.IsWon)
            {
                return;
            }

            selected.Clear();

            resultText.text = "";

            Refresh();
        }

        private string GetAnswer()
        {
            string answer = "";

            foreach (int index in selected)
            {
                answer += game.CurrentLetters[index];
            }

            return answer;
        }

        public void Submit()
        {
            if (game.IsWon ||
                selected.Count != game.CurrentLetters.Length)
            {
                return;
            }

            string answer = GetAnswer();

            if (!game.TrySubmit(answer))
            {
                resultText.text = "Неверное слово";
                return;
            }

            selected.Clear();

            resultText.text = "Правильно!";

            if (game.IsWon)
            {
                HandleVictory();
            }

            Refresh();
        }

        // Обновление интерфейса
        private void Refresh()
        {
            string letters = game.CurrentLetters;

            CreateButtons(letters.Length);

            for (int i = 0; i < buttons.Count; i++)
            {
                bool visible = i < letters.Length;

                buttons[i].gameObject.SetActive(visible);

                if (!visible)
                {
                    continue;
                }

                buttons[i].GetComponentInChildren<TMP_Text>()
                    .text = letters[i].ToString();

                buttons[i].interactable =
                    !selected.Contains(i);
            }

            hintText.text = game.IsWon
                ? "Все слова разгаданы!"
                : game.CurrentHint;

            answerText.text = GetAnswer()
                .PadRight(letters.Length, '_');

            progressText.text =
                $"{game.SolvedCount}/{game.TotalWords}";

            submitButton.interactable =
                !game.IsWon &&
                selected.Count == letters.Length;
        }

        private void HandleVictory()
        {
            resultText.text = "Победа!";

            GameManager manager = GameManager.Instance;

            if (manager == null)
            {
                return;
            }

            if (manager.TryRewardMiniGame())
            {
                resultText.text += "\n+20 монет, +10 XP";
            }
            else
            {
                resultText.text += "\nНет энергии";
            }

            if (manager.Investigations
                .TryCollectClue("words_clue"))
            {
                resultText.text += "\nУлика получена!";
            }
        }
    }
}
