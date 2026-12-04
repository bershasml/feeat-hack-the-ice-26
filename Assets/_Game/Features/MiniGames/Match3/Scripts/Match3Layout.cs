using System;

namespace Ulybograd.Features.MiniGames.Match3
{
    internal static class Match3Layout
    {
        internal const int GenerationAttempts = 32;
        internal const int CascadeLimit = 16;

        internal static Random CreateRandom(int? seed) => new Random(seed ?? Guid.NewGuid().GetHashCode());

        internal static void Fill(int[] cells, int width, int tileTypes, Random random, bool guaranteeMove)
        {
            int first = guaranteeMove ? random.Next(tileTypes) : 0;
            int second = (first + 1) % tileTypes;
            int third = (first + 2) % tileTypes;
            for (int i = 0; i < cells.Length; i++)
            {
                int x = i % width;
                int y = i / width;
                if (guaranteeMove && x < 3 && y < 2)
                {
                    cells[i] = y == 0 ? (x == 1 ? second : first) : (x == 1 ? first : third);
                    continue;
                }

                int horizontal = x >= 2 && cells[i - 1] == cells[i - 2] ? cells[i - 1] : -1;
                int vertical = y >= 2 && cells[i - width] == cells[i - 2 * width] ? cells[i - width] : -1;
                int available = tileTypes - (horizontal >= 0 ? 1 : 0) -
                    (vertical >= 0 && vertical != horizontal ? 1 : 0);
                int choice = random.Next(available);
                for (int tile = 0; tile < tileTypes; tile++)
                {
                    if (tile != horizontal && tile != vertical && choice-- == 0)
                    {
                        cells[i] = tile;
                        break;
                    }
                }
            }
        }
    }
}
