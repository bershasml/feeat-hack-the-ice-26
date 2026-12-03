using System.Collections.Generic;
using DeloMiniGames;

namespace DeloUlybki.City
{
    public enum CityLocation { Bureau, Cafe, Shop, Academy, EcoPark }

    public sealed class CityLocationInfo
    {
        public CityLocation Id { get; }
        public string Name { get; }
        public string Quest { get; }
        public MiniGameKind Game { get; }
        public int Variant { get; }

        public string ClueId { get; }

        internal CityLocationInfo(CityLocation id, string name, string quest, MiniGameKind game, int variant = 0, string clueId = null)
        {
            Id = id;
            Name = name;
            Quest = quest;
            Game = game;
            Variant = variant;
            ClueId = clueId;
        }
    }

    public static class CityLocations
    {
        public static IReadOnlyList<CityLocationInfo> All { get; } = System.Array.AsReadOnly(new[]
        {
            new CityLocationInfo(CityLocation.Bureau, "Бюро", "Вернуть находки владельцу", MiniGameKind.HiddenObjects),
            new CityLocationInfo(CityLocation.Cafe, "Кафе", "Собрать стаканчики и пакеты", MiniGameKind.Match3, clueId: "match3_clue"),
            new CityLocationInfo(CityLocation.Shop, "Магазин", "Расшифровать письмо", MiniGameKind.Word, clueId: "words_clue"),
            new CityLocationInfo(CityLocation.Academy, "Академия", "Пройти финансовую викторину", MiniGameKind.Quiz, clueId: "academy_clue"),
            new CityLocationInfo(CityLocation.EcoPark, "Экопарк", "Найти вещи художника", MiniGameKind.HiddenObjects, 1)
        });

        public static CityLocationInfo Get(CityLocation id) => All[(int)id];

        public static string GameName(MiniGameKind kind)
        {
            switch (kind)
            {
                case MiniGameKind.HiddenObjects: return "Бюро находок";
                case MiniGameKind.Match3: return "Витрина";
                case MiniGameKind.Quiz: return "Академия финансовой грамотности";
                default: return "Шифр бюро";
            }
        }
    }
}
