using System;
using System.Collections.Generic;
using System.Linq;

namespace DeloMiniGames
{
    [Serializable] public sealed class HiddenItem
    {
        public string id, name, tip;
        // Percentages of the complete image; origin top left, coordinates at center.
        public float x, y, w, h;
    }
    [Serializable] public sealed class HiddenCase
    {
        public string id, title, request, returnLabel, ending;
        public string[] targets;
    }
    [Serializable] public sealed class HiddenContent
    {
        public HiddenItem[] items;
        public HiddenCase[] cases;
    }

    public sealed class HiddenGame
    {
        public HiddenContent Content { get; }
        public int Index { get; private set; }
        public HiddenCase Current => Content.cases[Index];
        public HashSet<string> Found { get; } = new HashSet<string>();
        public bool Ready => Found.Count == Current.targets.Length;
        public bool Returned { get; private set; }
        public int HintCount { get; private set; }
        public string NextTarget => Current.targets.FirstOrDefault(id => !Found.Contains(id));
        public HiddenGame(HiddenContent content) { Content = content; }
        public HiddenItem Item(string id) => Content.items.First(x => x.id == id);
        public bool Find(string id)
        {
            if (Returned || !Current.targets.Contains(id) || !Found.Add(id)) return false;
            HintCount = 0;
            return true;
        }
        public HiddenItem Hint()
        {
            if (Ready) return null;
            HintCount++;
            return Item(NextTarget);
        }
        public bool Return()
        {
            if (!Ready || Returned) return false;
            Returned = true;
            return true;
        }
        public void Next()
        {
            Open((Index + 1) % Content.cases.Length);
        }
        public void Open(int index)
        {
            if (index < 0 || index >= Content.cases.Length) throw new ArgumentOutOfRangeException(nameof(index));
            Index = index;
            Found.Clear();
            Returned = false;
            HintCount = 0;
        }
    }
}
