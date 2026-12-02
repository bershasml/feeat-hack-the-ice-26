using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Ulybograd.Core;

namespace Ulybograd.Features.MiniGames.Words
{
    public class WordsController : MonoBehaviour
    {
        [SerializeField] private GridLayoutGroup lettersContainer;
        [SerializeField] private GridLayoutGroup guessGrid;
        [SerializeField] private Button letterPrefab;

        [SerializeField] private TMP_Text hintText;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text resultText;

        [SerializeField] private Button submitButton;

        private WordsGame game;
        private string input = "";

        private readonly List<Button> keys =
            new List<Button>();

        private readonly List<Button> cells =
            new List<Button>();

        private readonly Color emptyColor =
            new Color32(210, 215, 220, 255);

        private readonly Color absentColor =
            new Color32(100, 116, 139, 255);

        private readonly Color presentColor =
            new Color32(202, 138, 4, 255);

        private readonly Color correctColor =
            new Color32(22, 163, 74, 255);

        private void Start()
        {
            CreateKeyboard();
            NewGame();
        }

        public void NewGame()
        {
            game = new WordsGame();
            input = "";

            resultText.text = "";

            Refresh();
        }

        // Создание клавиатуры
        private void CreateKeyboard()
        {
            lettersContainer.constraintCount = 11;

            foreach (char letter in WordsGame.Alphabet)
            {
                Button key = Instantiate(
                    letterPrefab, lettersContainer.transform);

                char value = letter;

                key.GetComponentInChildren<TMP_Text>().text =
                    value.ToString();

                key.onClick.AddListener(
                    () => AddLetter(value));

                keys.Add(key);
            }
        }

        private void AddLetter(char letter)
        {
            if (game.IsRoundSolved || game.IsLost ||
                game.IsWon || input.Length >= game.WordLength)
            {
                return;
            }

            input += letter;

            Refresh();
        }

        public void Undo()
        {
            if (input.Length == 0)
            {
                return;
            }

            input = input.Substring(0, input.Length - 1);

            Refresh();
        }

        public void ClearAnswer()
        {
            input = "";

            Refresh();
        }

        public void Submit()
        {
            if (game.IsWon || game.IsLost)
            {
                return;
            }

            if (game.IsRoundSolved)
            {
                game.NextWord();

                input = "";
                resultText.text = "";

                Refresh();
                return;
            }

            if (!game.TrySubmit(input))
            {
                return;
            }

            input = "";

            if (game.IsWon)
            {
                HandleVictory();
            }
            else if (game.IsLost)
            {
                resultText.text =
                    "Ответ: " + game.RevealedAnswer;
            }
            else if (game.IsRoundSolved)
            {
                resultText.text = "Слово разгадано!";
            }
            else
            {
                resultText.text =
                    "Попыток осталось: " + game.AttemptsLeft;
            }

            Refresh();
        }

        // Создание клеток игрового поля
        private void PrepareGrid()
        {
            int count = game.WordLength * WordsGame.MaxAttempts;

            guessGrid.constraintCount = game.WordLength;

            while (cells.Count < count)
            {
                Button cell = Instantiate(
                    letterPrefab, guessGrid.transform);

                cell.transition = Selectable.Transition.None;
                cell.interactable = false;

                cells.Add(cell);
            }

            for (int i = 0; i < cells.Count; i++)
            {
                cells[i].gameObject.SetActive(i < count);
            }
        }

        private Color GetColor(LetterState state)
        {
            switch (state)
            {
                case LetterState.Correct:
                    return correctColor;

                case LetterState.Present:
                    return presentColor;

                default:
                    return absentColor;
            }
        }

        private void RefreshGrid()
        {
            PrepareGrid();

            int width = game.WordLength;

            for (int row = 0; row < WordsGame.MaxAttempts; row++)
            {
                for (int col = 0; col < width; col++)
                {
                    Button cell = cells[row * width + col];

                    TMP_Text text =
                        cell.GetComponentInChildren<TMP_Text>();

                    text.text = "";
                    text.color = Color.black;
                    cell.image.color = emptyColor;

                    if (row < game.History.Count)
                    {
                        WordGuess guess = game.History[row];

                        text.text = guess.Word[col].ToString();

                        cell.image.color =
                            GetColor(guess.States[col]);

                        text.color = Color.white;
                    }
                    else if (row == game.History.Count &&
                             col < input.Length)
                    {
                        text.text = input[col].ToString();
                    }
                }
            }
        }

        private void Refresh()
        {
            RefreshGrid();

            hintText.text = game.CurrentHint;

            progressText.text =
                $"{game.SolvedCount}/{game.TotalWords}";

            bool canType = !game.IsRoundSolved &&
                !game.IsWon && !game.IsLost;

            foreach (Button key in keys)
            {
                key.interactable =
                    canType && input.Length < game.WordLength;
            }

            submitButton.interactable =
                !game.IsWon && !game.IsLost &&
                (game.IsRoundSolved ||
                input.Length == game.WordLength);

            submitButton.GetComponentInChildren<TMP_Text>().text =
                game.IsRoundSolved && !game.IsWon
                    ? "Следующее слово"
                    : "Проверить";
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

            if (manager.Investigations.TryCollectClue("words_clue"))
            {
                resultText.text += "\nУлика получена!";
            }
        }
    }
}
