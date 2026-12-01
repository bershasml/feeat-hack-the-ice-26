using UnityEngine;
using System.Text;
using Ulybograd.Features.MiniGames.Match3;

namespace Ulybograd.DebugTools
{
    public class Match3Test : MonoBehaviour
    {
        private void Start()
        {
            Match3Board board = new Match3Board(
                8, 8, 5, 42);

            PrintBoard(board);

            Debug.Log("Initial matches: " +
                board.FindMatches().Count);

            Debug.Log("Invalid move: " +
                board.TrySwap(0, 0, 2, 2, out _, out _));

            for (int i = 0; i < 10; i++)
            {
                if (!board.TryFindMove(out var from, out var to))
                {
                    Debug.LogError("No available moves");
                    break;
                }

                bool success = board.TrySwap(
                    from.x, from.y,
                    to.x, to.y,
                    out int removed,
                    out int cascades);

                Debug.Log($"Move {i + 1}: {success}");

                Debug.Log($"Removed: {removed}, " +
                    $"Cascades: {cascades}");

                Debug.Log("Remaining matches: " +
                    board.FindMatches().Count);
            }

            PrintBoard(board);
        }

        private void PrintBoard(Match3Board board)
        {
            StringBuilder result = new StringBuilder();

            for (int y = board.Height - 1; y >= 0; y--)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    result.Append(board.GetTile(x, y));
                    result.Append(' ');
                }

                result.AppendLine();
            }

            Debug.Log(result.ToString());
        }
    }
}
