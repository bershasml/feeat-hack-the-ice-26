using System;
using System.Collections.Generic;
using System.Linq;

namespace DeloMiniGames
{
    public sealed class Match3Game
    {
        public const int Size = 6, Smile = 5;
        private static readonly int[] Opening = {
            3,3,1,3,4,2, 0,2,3,4,1,0, 1,4,0,2,3,4,
            2,0,4,1,2,3, 4,1,2,3,4,0, 0,3,1,4,0,2
        };
        private readonly Random random;
        private readonly int coffeeGoal;
        private readonly int bagGoal;
        public int[] Board { get; private set; }
        public int Coffee { get; private set; }
        public int Bags { get; private set; }
        public int Selected { get; private set; } = -1;
        public bool Won => Coffee == 0 && Bags == 0;
        public int Moves { get; private set; }

        public Match3Game(int? seed = null, int coffeeGoal = 6, int bagGoal = 4)
        {
            this.coffeeGoal = Math.Max(1, coffeeGoal);
            this.bagGoal = Math.Max(1, bagGoal);
            random = seed.HasValue ? new Random(seed.Value) : new Random();
            Reset();
        }

        public void Reset()
        {
            Board = (int[])Opening.Clone();
            Coffee = coffeeGoal; Bags = bagGoal; Selected = -1; Moves = 0;
        }

        public static bool Adjacent(int a, int b) =>
            Math.Abs(a / Size - b / Size) + Math.Abs(a % Size - b % Size) == 1;

        public static List<List<int>> Matches(int[] board)
        {
            var runs = new List<List<int>>();
            for (int axis = 0; axis < 2; axis++)
            for (int line = 0; line < Size; line++)
            {
                var run = new List<int>();
                int last = -1;
                for (int p = 0; p <= Size; p++)
                {
                    int i = axis == 0 ? line * Size + p : p * Size + line;
                    int value = p == Size ? -1 : board[i];
                    if (value != last || value < 0 || value == Smile)
                    {
                        if (run.Count >= 3) runs.Add(run);
                        run = new List<int>();
                    }
                    if (value >= 0 && value != Smile) run.Add(i);
                    last = value;
                }
            }
            return runs;
        }

        private static void Swap(int[] b, int a, int c)
        {
            int old = b[a]; b[a] = b[c]; b[c] = old;
        }

        public int[] Hint()
        {
            for (int i = 0; i < Board.Length; i++)
            {
                if (Board[i] == Smile) return new[] { i };
                foreach (int j in new[] { i + 1, i + Size })
                {
                    if (j >= Board.Length || !Adjacent(i, j) ||
                        Board[i] == Board[j] || Board[j] == Smile) continue;
                    Swap(Board, i, j);
                    bool valid = Matches(Board).Count > 0;
                    Swap(Board, i, j);
                    if (valid) return new[] { i, j };
                }
            }
            return new int[0];
        }

        public string Select(int i)
        {
            if (Won || i < 0 || i >= Board.Length) return "";
            if (Board[i] == Smile)
            {
                Selected = -1; Moves++;
                Remove(new HashSet<int>(Enumerable.Range(i / Size * Size, Size)), new HashSet<int>());
                return Resolve(new int[0], true);
            }
            if (i == Selected) { Selected = -1; return "Выберите соседние фишки."; }
            if (Selected < 0 || !Adjacent(Selected, i))
            {
                Selected = i; return "Выберите соседнюю фишку.";
            }
            int from = Selected; Selected = -1;
            Swap(Board, from, i);
            if (Matches(Board).Count == 0)
            {
                Swap(Board, from, i); return "Эта пара не образует линию.";
            }
            Moves++;
            return Resolve(new[] { i, from }, false);
        }

        private void Remove(HashSet<int> removed, HashSet<int> boosters)
        {
            foreach (int i in removed)
            {
                if (Board[i] == 3) Coffee = Math.Max(0, Coffee - 1);
                if (Board[i] == 4) Bags = Math.Max(0, Bags - 1);
                Board[i] = -1;
            }
            foreach (int i in boosters) Board[i] = Smile;
            for (int col = 0; col < Size; col++)
            {
                var kept = new Queue<int>();
                for (int row = Size - 1; row >= 0; row--)
                    if (Board[row * Size + col] >= 0) kept.Enqueue(Board[row * Size + col]);
                for (int row = Size - 1; row >= 0; row--)
                    Board[row * Size + col] = kept.Count > 0 ? kept.Dequeue() : random.Next(5);
            }
        }

        private string Resolve(int[] preferred, bool usedSmile)
        {
            bool boosted = false;
            for (int cascade = 0; ; cascade++)
            {
                var runs = Matches(Board);
                if (runs.Count == 0) break;
                if (cascade > 60) { Shuffle(); break; }
                var removed = new HashSet<int>(runs.SelectMany(run => run));
                var boosters = new HashSet<int>();
                foreach (var run in runs.Where(r => r.Count >= 4))
                {
                    int position = run[run.Count / 2];
                    foreach (int p in preferred)
                        if (run.Contains(p)) { position = p; break; }
                    boosters.Add(position); boosted = true;
                }
                Remove(removed, boosters);
                preferred = new int[0];
            }
            if (Won) return "Кафе открыто!";
            if (Hint().Length == 0) { Shuffle(); return "Фишки перемешались."; }
            return boosted ? "Получилась «Улыбка»! Нажмите на неё." :
                usedSmile ? "Улыбка собрала весь ряд!" : "Отлично! Продолжайте.";
        }

        private void Shuffle()
        {
            do
            {
                Board = new int[Size * Size];
                for (int i = 0; i < Board.Length; i++)
                {
                    int t;
                    do { t = random.Next(5); }
                    while ((i % Size >= 2 && Board[i - 1] == t && Board[i - 2] == t) ||
                        (i >= 2 * Size && Board[i - Size] == t && Board[i - 2 * Size] == t));
                    Board[i] = t;
                }
            } while (Hint().Length == 0);
        }
    }
}
