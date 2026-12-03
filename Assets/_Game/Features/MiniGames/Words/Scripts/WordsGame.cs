using System;
using System.Collections.Generic;

namespace Ulybograd.Features.MiniGames.Words
{
    public enum LetterState
    {
        Absent,
        Present,
        Correct
    }

    public class WordGuess
    {
        public string Word { get; }
        public LetterState[] States { get; }

        public WordGuess(string word, LetterState[] states)
        {
            Word = word;
            States = states;
        }
    }

    public class WordsGame
    {
        public const string Alphabet =
            "ЙЦУКЕНГШЩЗХФЫВАПРОЛДЖЭЯЧСМИТЬБЮЪЁ";

        public const int MaxAttempts = 6;

        private readonly WordPuzzle[] puzzles =
        {
            new WordPuzzle("БОНУС", "Вознаграждение за покупку"),
            new WordPuzzle("СКИДКА", "Уменьшение стоимости товара"),
            new WordPuzzle("ОПЛАТА", "Передача денег за товар или услугу")
        };

        private readonly List<WordGuess> history =
            new List<WordGuess>();

        private int currentIndex;

        public int SolvedCount { get; private set; }

        public int TotalWords => puzzles.Length;

        public int AttemptsLeft => MaxAttempts - history.Count;

        public int WordLength => puzzles[currentIndex].Answer.Length;

        public string CurrentHint => puzzles[currentIndex].Hint;

        public bool IsRoundSolved { get; private set; }

        public bool IsWon => SolvedCount == TotalWords;

        public bool IsLost => !IsRoundSolved && AttemptsLeft == 0;

        public string RevealedAnswer =>
            IsLost ? puzzles[currentIndex].Answer : "";

        public IReadOnlyList<WordGuess> History => history;

        public bool TrySubmit(string word)
        {
            if (IsRoundSolved || IsLost || IsWon ||
                string.IsNullOrWhiteSpace(word))
            {
                return false;
            }

            word = word.Trim().ToUpperInvariant();

            if (word.Length != WordLength)
            {
                return false;
            }

            foreach (char letter in word)
            {
                if (Alphabet.IndexOf(letter) == -1)
                {
                    return false;
                }
            }

            string answer = puzzles[currentIndex].Answer;

            LetterState[] states = Grade(word, answer);

            history.Add(new WordGuess(word, states));

            if (word == answer)
            {
                IsRoundSolved = true;
                SolvedCount++;
            }

            return true;
        }

        public bool NextWord()
        {
            if (!IsRoundSolved || IsWon)
            {
                return false;
            }

            currentIndex++;
            history.Clear();
            IsRoundSolved = false;

            return true;
        }

        public static LetterState[] Grade(string word, string answer)
        {
            if (word.Length != answer.Length)
                throw new ArgumentException("Word lengths must match.");

            LetterState[] states = new LetterState[word.Length];

            Dictionary<char, int> remaining =
                new Dictionary<char, int>();

            // Сначала отмечаем правильные позиции
            for (int i = 0; i < word.Length; i++)
            {
                if (word[i] == answer[i])
                {
                    states[i] = LetterState.Correct;
                }
                else
                {
                    char letter = answer[i];

                    if (!remaining.ContainsKey(letter))
                    {
                        remaining[letter] = 0;
                    }

                    remaining[letter]++;
                }
            }

            // Затем проверяем остальные буквы
            for (int i = 0; i < word.Length; i++)
            {
                if (states[i] == LetterState.Correct)
                {
                    continue;
                }

                char letter = word[i];

                if (remaining.TryGetValue(letter, out int count)
                    && count > 0)
                {
                    states[i] = LetterState.Present;
                    remaining[letter]--;
                }
            }

            return states;
        }
    }
}
