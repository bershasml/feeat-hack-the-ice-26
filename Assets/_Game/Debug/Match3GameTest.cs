using UnityEngine;
using Ulybograd.Features.MiniGames.Match3;

namespace Ulybograd.DebugTools
{
    public class Match3GameTest : MonoBehaviour
    {
        private void Start()
        {
            Match3Game game = new Match3Game(
                moves: 15,
                targetScore: 30,
                seed: 42);

            game.OnWon += () => Debug.Log("Victory!");
            game.OnLost += () => Debug.Log("Defeat!");

            Debug.Log("Invalid swap: " +
                game.TrySwap(0, 0, 2, 2, out _, out _));

            Debug.Log("Moves: " + game.MovesLeft);

            while (game.State == Match3State.Playing)
            {
                if (!game.TryFindMove(out var from, out var to))
                {
                    Debug.LogError("No moves");
                    break;
                }

                game.TrySwap(
                    from.x, from.y,
                    to.x, to.y,
                    out int removed,
                    out int cascades);

                Debug.Log($"Removed: {removed}, " +
                    $"Score: {game.Score}, " +
                    $"Moves: {game.MovesLeft}");
            }

            Debug.Log("State: " + game.State);

            Debug.Log("Swap after game: " +
                game.TrySwap(0, 0, 1, 0, out _, out _));

            // Проверка поражения
            Match3Game hardGame = new Match3Game(
                moves: 1,
                targetScore: int.MaxValue,
                seed: 42);

            if (hardGame.TryFindMove(out var a, out var b))
            {
                hardGame.TrySwap(
                    a.x, a.y, b.x, b.y, out _, out _);
            }

            Debug.Log("Hard game: " + hardGame.State);
        }
    }
}
