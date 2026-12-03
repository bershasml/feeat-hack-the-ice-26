using System;

namespace Ulybograd.Features.MiniGames.Memory
{
    public class MemoryGame
    {
        private readonly int[] cards;
        private readonly bool[] matched;

        public int PairCount { get; }
        public int CardCount => cards.Length;

        public int FoundPairs { get; private set; }
        public int Attempts { get; private set; }

        public int FirstIndex { get; private set; } = -1;
        public int SecondIndex { get; private set; } = -1;

        public bool IsWon => FoundPairs == PairCount;

        public bool IsWaiting => SecondIndex != -1;

        public MemoryGame(int pairCount = 6)
        {
            if (pairCount <= 0)
            {
                throw new ArgumentException("Invalid pair count");
            }

            PairCount = pairCount;

            cards = new int[pairCount * 2];
            matched = new bool[cards.Length];

            for (int i = 0; i < cards.Length; i++)
            {
                cards[i] = i / 2;
            }

            Shuffle();
        }

        private void Shuffle()
        {
            Random random = new Random();

            for (int i = cards.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);

                int temp = cards[i];
                cards[i] = cards[j];
                cards[j] = temp;
            }
        }

        public int GetCard(int index)
        {
            return cards[index];
        }

        public bool IsMatched(int index)
        {
            return matched[index];
        }

        public bool IsOpen(int index)
        {
            return matched[index] ||
                index == FirstIndex ||
                index == SecondIndex;
        }

        public bool TryOpen(int index)
        {
            if (index < 0 || index >= CardCount ||
                IsWon || IsWaiting || IsOpen(index))
            {
                return false;
            }

            if (FirstIndex == -1)
            {
                FirstIndex = index;
                return true;
            }

            SecondIndex = index;
            Attempts++;

            // Проверка совпадения карточек
            if (cards[FirstIndex] == cards[SecondIndex])
            {
                matched[FirstIndex] = true;
                matched[SecondIndex] = true;

                FoundPairs++;

                FirstIndex = -1;
                SecondIndex = -1;
            }

            return true;
        }

        public void CloseUnmatched()
        {
            if (!IsWaiting)
            {
                return;
            }

            FirstIndex = -1;
            SecondIndex = -1;
        }
    }
}
