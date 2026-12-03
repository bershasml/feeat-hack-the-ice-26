using System;
using System.Collections.Generic;
using Ulybograd.Features.MiniGames.Words;

namespace DeloMiniGames
{
    [Serializable] public sealed class WordCase
    {
        public string id, word, title, letter, hint, end;
    }
    [Serializable] public sealed class WordContent
    {
        public WordCase[] cases;
    }
    [Serializable] public sealed class WordState
    {
        public List<string> guesses = new List<string>();
        public string input = "";
        public bool hint;
    }
    public enum LetterMark { Unused, Absent, Present, Correct }
    public sealed class WordGame
    {
        public const int Attempts = 6;
        public WordContent Content { get; }
        public int Index { get; private set; }
        public int DailyIndex { get; }
        private readonly Dictionary<int, WordState> states = new Dictionary<int, WordState>();
        public WordCase Current => Content.cases[Index];
        public WordState State => states[Index];
        public bool Won => State.guesses.Contains(Normalize(Current.word));
        public bool Ended => Won || State.guesses.Count >= Attempts;

        public WordGame(WordContent content, DateTime day)
        {
            Content = content;
            int days = (day.Date - new DateTime(2026, 12, 1)).Days;
            DailyIndex = ((days % content.cases.Length) + content.cases.Length) % content.cases.Length;
            Open(DailyIndex);
        }
        public void Open(int index)
        {
            Index = ((index % Content.cases.Length) + Content.cases.Length) % Content.cases.Length;
            if (!states.ContainsKey(Index)) states[Index] = new WordState();
        }
        public void Restore(int index, WordState restored)
        {
            Open(index);
            if (restored != null && restored.guesses != null && restored.input != null)
            {
                int length = Current.word.Length;
                if (restored.guesses.Count <= Attempts && restored.input.Length <= length &&
                    restored.guesses.TrueForAll(g => g != null && g.Length == length)) states[Index] = restored;
            }
        }
        public void Reset() { states[Index] = new WordState(); }
        public static string Normalize(string x) => x.ToUpperInvariant().Replace('Ё', 'Е');
        public void Input(string value)
        {
            if (Ended || string.IsNullOrEmpty(value)) return;
            string s = Normalize(value);
            if (s.Length == 1 && s[0] >= 'А' && s[0] <= 'Я' && State.input.Length < Current.word.Length)
                State.input += s;
        }
        public void Backspace()
        {
            if (!Ended && State.input.Length > 0)
                State.input = State.input.Substring(0, State.input.Length - 1);
        }
        public bool Submit()
        {
            if (Ended || State.input.Length != Current.word.Length) return false;
            State.guesses.Add(State.input); State.input = ""; return true;
        }
        public static LetterMark[] Grade(string guess, string answer)
        {
            LetterState[] states = WordsGame.Grade(Normalize(guess), Normalize(answer));
            var result = new LetterMark[states.Length];
            for (int i = 0; i < states.Length; i++)
                result[i] = states[i] switch
                {
                    LetterState.Correct => LetterMark.Correct,
                    LetterState.Present => LetterMark.Present,
                    _ => LetterMark.Absent
                };
            return result;
        }
    }
}
