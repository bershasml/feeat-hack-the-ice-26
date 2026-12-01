using System;

namespace Ulybograd.Features.MiniGames.Words
{
    public class WordsGame
    {
        private readonly Random random;
        private readonly WordPuzzle[] puzzles;

        public int SolvedCount { get; private set; }
        public int TotalWords => puzzles.Length;

        public bool IsWon => SolvedCount == TotalWords;

        public string CurrentLetters { get; private set; }

        public string CurrentHint =>
            IsWon ? "" : puzzles[SolvedCount].Hint;

        public event Action OnGameChanged;
        public event Action OnWon;

        public WordsGame(int? seed = null)
        {
            random = seed.HasValue
                ? new Random(seed.Value)
                : new Random();

            puzzles = new WordPuzzle[]
            {
                new WordPuzzle(
                    "БОНУС",
                    "Вознаграждение за покупку"),

                new WordPuzzle(
                    "СКИДКА",
                    "Уменьшение стоимости товара"),

                new WordPuzzle(
                    "ОПЛАТА",
                    "Передача денег за товар или услугу")
            };

            SolvedCount = 0;

            PrepareWord();
        }

        private void PrepareWord()
        {
            CurrentLetters = IsWon
                ? ""
                : Shuffle(puzzles[SolvedCount].Answer);
        }

        // Перемешивание букв
        private string Shuffle(string word)
        {
            char[] letters = word.ToCharArray();

            for (int i = letters.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);

                char temp = letters[i];
                letters[i] = letters[j];
                letters[j] = temp;
            }

            string result = new string(letters);

            if (result == word)
            {
                result = word.Substring(1) + word[0];
            }

            return result;
        }

        public bool TrySubmit(string answer)
        {
            if (IsWon || string.IsNullOrWhiteSpace(answer))
            {
                return false;
            }

            answer = answer.Trim().ToUpperInvariant();

            if (answer != puzzles[SolvedCount].Answer)
            {
                return false;
            }

            SolvedCount++;

            PrepareWord();

            OnGameChanged?.Invoke();

            if (IsWon)
            {
                OnWon?.Invoke();
            }

            return true;
        }
    }
}
