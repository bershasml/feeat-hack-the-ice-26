using System;
using System.Collections.Generic;

namespace Ulybograd.Features.MiniGames.Match3
{
    public class Match3Board
    {
        private readonly int[,] board;
        private readonly Random random;
        private readonly int tileTypes;

        public int Width { get; }
        public int Height { get; }

        public Match3Board(int width = 8, int height = 8,
            int tileTypes = 5, int? seed = null)
        {
            if (width < 3 || height < 3 || tileTypes < 3)
            {
                throw new ArgumentException("Invalid board settings");
            }

            Width = width;
            Height = height;
            this.tileTypes = tileTypes;

            board = new int[Width, Height];

            random = seed.HasValue
                ? new Random(seed.Value)
                : new Random();

            Generate();
        }

        public int GetTile(int x, int y)
        {
            return board[x, y];
        }

        private bool IsInside(int x, int y)
        {
            return x >= 0 && x < Width &&
                y >= 0 && y < Height;
        }

        // Генерация поля без начальных совпадений
        private void Generate()
        {
            do
            {
                for (int y = 0; y < Height; y++)
                {
                    for (int x = 0; x < Width; x++)
                    {
                        int tile;

                        do
                        {
                            tile = random.Next(tileTypes);
                        }
                        while (
                            (x >= 2 &&
                            board[x - 1, y] == tile &&
                            board[x - 2, y] == tile) ||
                            (y >= 2 &&
                            board[x, y - 1] == tile &&
                            board[x, y - 2] == tile));

                        board[x, y] = tile;
                    }
                }
            }
            while (!TryFindMove(out _, out _));
        }

        private void Swap(int x1, int y1, int x2, int y2)
        {
            int temp = board[x1, y1];

            board[x1, y1] = board[x2, y2];
            board[x2, y2] = temp;
        }

        // Поиск всех совпавших фишек
        public HashSet<(int x, int y)> FindMatches()
        {
            var matches = new HashSet<(int x, int y)>();

            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    int tile = board[x, y];

                    if (tile < 0)
                    {
                        continue;
                    }

                    if (x + 2 < Width &&
                        board[x + 1, y] == tile &&
                        board[x + 2, y] == tile)
                    {
                        matches.Add((x, y));
                        matches.Add((x + 1, y));
                        matches.Add((x + 2, y));
                    }

                    if (y + 2 < Height &&
                        board[x, y + 1] == tile &&
                        board[x, y + 2] == tile)
                    {
                        matches.Add((x, y));
                        matches.Add((x, y + 1));
                        matches.Add((x, y + 2));
                    }
                }
            }

            return matches;
        }

        private bool WouldMatch(int x1, int y1,
            int x2, int y2)
        {
            Swap(x1, y1, x2, y2);

            bool result = FindMatches().Count > 0;

            Swap(x1, y1, x2, y2);

            return result;
        }

        // Поиск доступного хода
        public bool TryFindMove(
            out (int x, int y) from,
            out (int x, int y) to)
        {
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    if (x + 1 < Width &&
                        WouldMatch(x, y, x + 1, y))
                    {
                        from = (x, y);
                        to = (x + 1, y);
                        return true;
                    }

                    if (y + 1 < Height &&
                        WouldMatch(x, y, x, y + 1))
                    {
                        from = (x, y);
                        to = (x, y + 1);
                        return true;
                    }
                }
            }

            from = (-1, -1);
            to = (-1, -1);

            return false;
        }

        public bool TrySwap(int x1, int y1,
            int x2, int y2,
            out int removed, out int cascades)
        {
            removed = 0;
            cascades = 0;

            if (!IsInside(x1, y1) || !IsInside(x2, y2))
            {
                return false;
            }

            if (Math.Abs(x1 - x2) +
                Math.Abs(y1 - y2) != 1)
            {
                return false;
            }

            Swap(x1, y1, x2, y2);

            var matches = FindMatches();

            if (matches.Count == 0)
            {
                Swap(x1, y1, x2, y2);
                return false;
            }

            // Обработка каскадов
            while (matches.Count > 0)
            {
                removed += matches.Count;
                cascades++;

                foreach (var cell in matches)
                {
                    board[cell.x, cell.y] = -1;
                }

                ApplyGravity();
                matches = FindMatches();
            }

            if (!TryFindMove(out _, out _))
            {
                Generate();
            }

            return true;
        }

        // Падение и заполнение фишек
        private void ApplyGravity()
        {
            for (int x = 0; x < Width; x++)
            {
                int write = 0;

                for (int y = 0; y < Height; y++)
                {
                    if (board[x, y] != -1)
                    {
                        board[x, write] = board[x, y];
                        write++;
                    }
                }

                while (write < Height)
                {
                    board[x, write] = random.Next(tileTypes);
                    write++;
                }
            }
        }
    }
}
