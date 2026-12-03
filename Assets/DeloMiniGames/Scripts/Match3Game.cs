using System;
using System.Collections.Generic;
using System.Linq;

namespace DeloMiniGames
{
    public sealed class Match3Game
    {
        public const int Size = 6;
        public const int Smile = 5;
        public const int CrossSmile = 6;

        public readonly struct Fall
        {
            public readonly int SourceRow;
            public readonly int Destination;
            public readonly int Type;

            public Fall(int sourceRow, int destination, int type)
            {
                SourceRow = sourceRow;
                Destination = destination;
                Type = type;
            }
        }

        public sealed class Cascade
        {
            public int[] Removed;
            public Dictionary<int, int> Specials;
            public List<Fall> Falls;
            public int Points, Score, Coffee, Bags;
        }

        public sealed class Move
        {
            public int From = -1, To = -1;
            public bool Accepted, Shuffled;
            public readonly List<Cascade> Cascades = new List<Cascade>();
        }

        private static readonly int[] Opening = {
            3,3,1,3,4,2, 0,2,3,4,1,0, 1,4,0,2,3,4,
            2,0,4,1,2,3, 4,1,2,3,4,0, 0,3,1,4,0,2
        };

        private readonly Random random;
        private readonly int coffeeGoal, bagGoal, moveLimit;
        public int[] Board { get; private set; }
        public int Coffee { get; private set; }
        public int Bags { get; private set; }
        public int Goal => coffeeGoal + bagGoal;
        public int Selected { get; private set; }
        public bool Won => Coffee == 0 && Bags == 0;
        public bool Lost => !Won && MovesLeft == 0;
        public int Moves { get; private set; }
        public int MovesLeft => moveLimit - Moves;
        public int Score { get; private set; }
        public Move LastMove { get; private set; }

        public Match3Game(int? seed = null, int coffeeGoal = 6, int bagGoal = 4, int moveLimit = 18)
        {
            this.coffeeGoal = Math.Max(1, coffeeGoal);
            this.bagGoal = Math.Max(1, bagGoal);
            this.moveLimit = Math.Max(1, moveLimit);
            random = seed.HasValue ? new Random(seed.Value) : new Random();
            Reset();
        }

        public void Reset()
        {
            Board = (int[])Opening.Clone();
            Coffee = coffeeGoal;
            Bags = bagGoal;
            Selected = -1;
            Moves = 0;
            Score = 0;
            LastMove = null;
        }

        public static bool Adjacent(int a, int b) =>
            Math.Abs(a / Size - b / Size) + Math.Abs(a % Size - b % Size) == 1;

        public static List<List<int>> Matches(int[] board)
        {
            var runs = new List<List<int>>();
            for (int axis = 0; axis < 2; axis++)
            {
                for (int line = 0; line < Size; line++)
                {
                    var run = new List<int>();
                    int last = -1;
                    for (int p = 0; p <= Size; p++)
                    {
                        int i = axis == 0 ? line * Size + p : p * Size + line;
                        int value = p == Size ? -1 : board[i];
                        if (value != last || value < 0 || value >= Smile)
                        {
                            if (run.Count >= 3)
                            {
                                runs.Add(run);
                            }
                            run = new List<int>();
                        }
                        if (value >= 0 && value < Smile)
                        {
                            run.Add(i);
                        }
                        last = value;
                    }
                }
            }
            return runs;
        }

        private void Swap(int a, int b)
        {
            int old = Board[a];
            Board[a] = Board[b];
            Board[b] = old;
        }

        public int[] Hint() => FindMove(true);

        private int[] FindMove(bool prioritizeOrder)
        {
            int[] best = Array.Empty<int>();
            int bestValue = -1;
            for (int i = 0; i < Board.Length; i++)
            {
                if (Board[i] >= Smile)
                {
                    if (!prioritizeOrder)
                    {
                        return new[] { i };
                    }
                    bool cross = Board[i] == CrossSmile;
                    int value = Enumerable.Range(0, Board.Length)
                        .Where(cell => cell / Size == i / Size || (cross && cell % Size == i % Size))
                        .Sum(cell => TileValue(Board[cell]));
                    if (value > bestValue)
                    {
                        best = new[] { i };
                        bestValue = value;
                    }
                    continue;
                }
                foreach (int j in new[] { i + 1, i + Size })
                {
                    if (j >= Board.Length || !Adjacent(i, j) || Board[i] == Board[j] || Board[j] >= Smile)
                    {
                        continue;
                    }
                    Swap(i, j);
                    var runs = Matches(Board);
                    int value = prioritizeOrder && runs.Count > 0
                        ? runs.SelectMany(run => run).Distinct().Sum(cell => TileValue(Board[cell]))
                          + runs.Sum(run => run.Count >= 4 ? run.Count : 0)
                        : 0;
                    Swap(i, j);
                    if (runs.Count == 0)
                    {
                        continue;
                    }
                    if (!prioritizeOrder)
                    {
                        return new[] { i, j };
                    }
                    if (value > bestValue)
                    {
                        best = new[] { i, j };
                        bestValue = value;
                    }
                }
            }
            return best;
        }

        private int TileValue(int tile) => (tile == 3 && Coffee > 0) || (tile == 4 && Bags > 0) ? 9 : 1;

        public string Select(int i)
        {
            LastMove = null;
            if (!CanTouch(i))
            {
                return "";
            }
            if (Board[i] >= Smile)
            {
                return Activate(i);
            }
            if (Selected >= 0 && Adjacent(Selected, i))
            {
                return Exchange(Selected, i);
            }
            Selected = Selected == i ? -1 : i;
            return Selected < 0 ? "" : "Выбери соседнюю фишку";
        }

        public string Exchange(int from, int to)
        {
            LastMove = null;
            if (!CanTouch(from) || !CanTouch(to) || !Adjacent(from, to))
            {
                return "";
            }
            if (Board[from] >= Smile || Board[to] >= Smile)
            {
                return Activate(Board[from] >= Smile ? from : to);
            }

            Selected = -1;
            LastMove = new Move { From = from, To = to };
            Swap(from, to);
            var runs = Matches(Board);
            if (runs.Count == 0)
            {
                Swap(from, to);
                return "Эта пара не образует линию";
            }
            LastMove.Accepted = true;
            Moves++;
            return Resolve(runs, from, to, false);
        }

        private bool CanTouch(int i) => !Won && !Lost && i >= 0 && i < Board.Length;

        private string Activate(int index)
        {
            Selected = -1;
            LastMove = new Move { Accepted = true };
            Moves++;
            bool cross = Board[index] == CrossSmile;
            var removed = new HashSet<int>(Enumerable.Range(index / Size * Size, Size));
            if (cross)
            {
                for (int row = 0; row < Size; row++)
                {
                    removed.Add(row * Size + index % Size);
                }
            }
            Remove(removed, new Dictionary<int, int>());
            return Resolve(Matches(Board), -1, -1, true);
        }

        private string Resolve(List<List<int>> runs, int from, int to, bool usedSmile)
        {
            int boostType = 0;
            while (runs.Count > 0 && LastMove.Cascades.Count < 16)
            {
                var removed = new HashSet<int>(runs.SelectMany(run => run));
                var specials = new Dictionary<int, int>();
                foreach (var run in runs.Where(run => run.Count >= 4))
                {
                    int at = run.Contains(to) ? to : run.Contains(from) ? from : run[run.Count / 2];
                    int type = run.Count >= 5 ? CrossSmile : Smile;
                    if (!specials.TryGetValue(at, out int previous) || type > previous)
                    {
                        specials[at] = type;
                    }
                    boostType = Math.Max(boostType, type);
                }
                Remove(removed, specials);
                from = to = -1;
                runs = Matches(Board);
            }

            if (runs.Count > 0 || (!Won && !Lost && ShuffleIfStuck()))
            {
                if (runs.Count > 0)
                {
                    Shuffle();
                }
                LastMove.Shuffled = true;
            }
            if (Won)
            {
                return "Заказ собран!";
            }
            if (Lost)
            {
                return "Ходы закончились";
            }
            if (LastMove.Shuffled)
            {
                return "Витрина перемешалась";
            }
            if (boostType == CrossSmile)
            {
                return "«Улыбка+» очистит ряд и столбец";
            }
            return boostType == Smile ? "Нажми на «Улыбку», чтобы очистить ряд" :
                usedSmile ? "«Улыбка» очистила витрину" : "";
        }

        private void Remove(HashSet<int> removed, Dictionary<int, int> specials)
        {
            foreach (int i in removed)
            {
                if (Board[i] == 3)
                {
                    Coffee = Math.Max(0, Coffee - 1);
                }
                if (Board[i] == 4)
                {
                    Bags = Math.Max(0, Bags - 1);
                }
                Board[i] = specials.TryGetValue(i, out int special) ? special : -1;
            }

            var falls = new List<Fall>();
            for (int col = 0; col < Size; col++)
            {
                int target = Size - 1;
                for (int row = Size - 1; row >= 0; row--)
                {
                    int tile = Board[row * Size + col];
                    if (tile < 0)
                    {
                        continue;
                    }
                    int destination = target * Size + col;
                    Board[destination] = tile;
                    if (target != row)
                    {
                        falls.Add(new Fall(row, destination, tile));
                    }
                    target--;
                }

                int newTiles = target + 1;
                for (int row = target; row >= 0; row--)
                {
                    int destination = row * Size + col;
                    int tile = random.Next(5);
                    Board[destination] = tile;
                    falls.Add(new Fall(row - newTiles, destination, tile));
                }
            }

            int points = removed.Count * 10 * (LastMove.Cascades.Count + 1);
            Score += points;
            LastMove.Cascades.Add(new Cascade
            {
                Removed = removed.OrderBy(i => i).ToArray(),
                Specials = specials,
                Falls = falls,
                Points = points,
                Score = Score,
                Coffee = Coffee,
                Bags = Bags
            });
        }

        internal bool ShuffleIfStuck()
        {
            if (FindMove(false).Length > 0)
            {
                return false;
            }
            Shuffle();
            return true;
        }

        private void Shuffle()
        {
            for (int attempt = 0; attempt < 32; attempt++)
            {
                Board = new int[Size * Size];
                for (int i = 0; i < Board.Length; i++)
                {
                    int tile;
                    do
                    {
                        tile = random.Next(5);
                    } while ((i % Size >= 2 && Board[i - 1] == tile && Board[i - 2] == tile) ||
                        (i >= 2 * Size && Board[i - Size] == tile && Board[i - 2 * Size] == tile));
                    Board[i] = tile;
                }
                if (FindMove(false).Length > 0)
                {
                    return;
                }
            }
            Board = (int[])Opening.Clone();
        }
    }
}
