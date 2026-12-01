using System;

namespace Ulybograd.Features.MiniGames.Match3
{
    public enum Match3State
    {
        Playing,
        Won,
        Lost
    }

    public class Match3Game
    {
        private readonly Match3Board board;

        public int Score { get; private set; }
        public int MovesLeft { get; private set; }
        public int TargetScore { get; }

        public int Width => board.Width;
        public int Height => board.Height;

        public Match3State State { get; private set; }

        public event Action OnGameChanged;
        public event Action OnWon;
        public event Action OnLost;

        public Match3Game(int width = 8, int height = 8,
            int tileTypes = 5, int moves = 15,
            int targetScore = 30, int? seed = null)
        {
            if (moves <= 0 || targetScore <= 0)
            {
                throw new ArgumentException("Invalid game settings");
            }

            board = new Match3Board(
                width, height, tileTypes, seed);

            MovesLeft = moves;
            TargetScore = targetScore;
            Score = 0;
            State = Match3State.Playing;
        }

        public int GetTile(int x, int y)
        {
            return board.GetTile(x, y);
        }

        public bool TryFindMove(
            out (int x, int y) from,
            out (int x, int y) to)
        {
            if (State != Match3State.Playing)
            {
                from = (-1, -1);
                to = (-1, -1);
                return false;
            }

            return board.TryFindMove(out from, out to);
        }

        public bool TrySwap(int x1, int y1,
            int x2, int y2,
            out int removed, out int cascades)
        {
            removed = 0;
            cascades = 0;

            if (State != Match3State.Playing)
            {
                return false;
            }

            if (!board.TrySwap(x1, y1, x2, y2,
                out removed, out cascades))
            {
                return false;
            }

            MovesLeft--;
            Score += removed;

            // Проверка результата игры
            if (Score >= TargetScore)
            {
                State = Match3State.Won;
            }
            else if (MovesLeft == 0)
            {
                State = Match3State.Lost;
            }

            OnGameChanged?.Invoke();

            if (State == Match3State.Won)
            {
                OnWon?.Invoke();
            }
            else if (State == Match3State.Lost)
            {
                OnLost?.Invoke();
            }

            return true;
        }
    }
}
