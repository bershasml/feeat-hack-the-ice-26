namespace Ulybograd.Features.MiniGames.Words
{
    public class WordPuzzle
    {
        public string Answer { get; }
        public string Hint { get; }

        public WordPuzzle(string answer, string hint)
        {
            Answer = answer.ToUpperInvariant();
            Hint = hint;
        }
    }
}