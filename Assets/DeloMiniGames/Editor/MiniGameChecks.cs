using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DeloMiniGames
{
    // Optional smoke checks run from the Editor menu, without NUnit.
    public static class MiniGameChecks
    {
        private static void Check(bool value, string message)
        {
            if (!value) throw new InvalidOperationException(message);
        }

        [MenuItem("Tools/Delo Mini Games/Run logic checks")]
        private static void Run()
        {
            var hidden = JsonUtility.FromJson<HiddenContent>(Resources.Load<TextAsset>("DeloMiniGames/hidden_cases").text);
            var search = new HiddenGame(hidden);
            foreach (var c in hidden.cases)
            {
                Check(!search.Return(), "Return must require all items");
                foreach (string id in c.targets)
                {
                    Check(search.Find(id), "Target should be findable");
                    Check(!search.Find(id), "Duplicate target");
                }
                Check(search.Return() && !search.Return(), "Return only once");
                search.Next();
            }
            var content = JsonUtility.FromJson<WordContent>(Resources.Load<TextAsset>("DeloMiniGames/word_cases").text);
            var word = new WordGame(content, new DateTime(2026, 12, 1));
            Check(word.DailyIndex == 0, "Daily index");
            Check(WordGame.Grade("ААААА", "КАРТА").SequenceEqual(new[] {
                LetterMark.Absent, LetterMark.Correct, LetterMark.Absent, LetterMark.Absent, LetterMark.Correct
            }), "Repeated letters");
            foreach (var i in Enumerable.Range(0, content.cases.Length))
            {
                word.Open(i);
                Check(!word.Submit(), "Incomplete input");
                foreach (char ch in word.Current.word) word.Input(ch.ToString());
                Check(word.Submit() && word.Won, "Word should be solvable");
            }
            word.Open(0); word.Reset();
            for (int attempt = 0; attempt < WordGame.Attempts; attempt++)
            {
                foreach (char ch in "ЯЯЯЯЯ") word.Input(ch.ToString());
                Check(word.Submit(), "Submit failed");
            }
            Check(word.Ended && !word.Won && !word.Submit(), "Six-attempt limit");

            for (int seed = 0; seed < 50; seed++)
            {
                var game = new Match3Game(seed);
                Check(Match3Game.Matches(game.Board).Count == 0, "Opening board has matches");
                game.Select(2); game.Select(8);
                Check(game.Board.Contains(Match3Game.Smile) || game.Won, "Four-match booster");
                for (int turn = 0; turn < 200 && !game.Won; turn++)
                {
                    var move = game.Hint();
                    Check(move.Length > 0, "Dead board");
                    foreach (int cell in move) game.Select(cell);
                    Check(game.Board.All(t => t >= 0 && t <= Match3Game.Smile), "Invalid tile");
                    Check(Match3Game.Matches(game.Board).Count == 0, "Unresolved cascade");
                }
                Check(game.Won, "Hint-driven game did not finish, seed " + seed);
                game.Reset();
                Check(game.Coffee == 6 && game.Bags == 4, "Restart targets");
            }
            Debug.Log("Delo Mini Games: all logic checks passed.");
        }
    }
}
