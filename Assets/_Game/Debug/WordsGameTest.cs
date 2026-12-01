using UnityEngine;
using Ulybograd.Features.MiniGames.Words;

namespace Ulybograd.DebugTools
{
    public class WordsGameTest : MonoBehaviour
    {
        private void Start()
        {
            WordsGame game = new WordsGame(42);

            game.OnWon += () => Debug.Log("Victory!");

            Debug.Log(game.CurrentLetters);
            Debug.Log(game.CurrentHint);

            Debug.Log("Wrong: " +
                game.TrySubmit("ЧЕК"));

            Debug.Log("Correct: " +
                game.TrySubmit("БОНУС"));

            Debug.Log(game.CurrentLetters);

            Debug.Log("Correct: " +
                game.TrySubmit("скидка"));

            Debug.Log(game.CurrentLetters);

            Debug.Log("Correct: " +
                game.TrySubmit("ОПЛАТА"));

            Debug.Log("Solved: " +
                game.SolvedCount);

            Debug.Log("Won: " + game.IsWon);

            Debug.Log("After victory: " +
                game.TrySubmit("ОПЛАТА"));
        }
    }
}
