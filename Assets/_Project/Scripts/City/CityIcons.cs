using System.Collections.Generic;
using DeloUlybki.UI.Components;
using UnityEngine;

namespace DeloUlybki.City
{
    /// <summary>
    /// Иконки интерфейса из Resources/CityIcons. Работает, даже если PNG импортирован как обычная
    /// текстура (не Sprite): тогда спрайт собирается в коде.
    /// </summary>
    internal static class CityIcons
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static Sprite circle;

        public static Sprite Get(string name)
        {
            string designIcon = name switch
            {
                "hud_bell" => "bell",
                "stat_flame" => "streak",
                "stat_star" => "experience",
                "stat_clue" => "clues",
                "icon_chevron" => "chevron",
                "star_solid" => "level-star",
                "nav_cases" => "cases",
                "nav_map" => "map-tab",
                "icon_gift" => "rewards",
                "nav_puzzles" => "puzzles",
                "characters" => "characters",
                _ => null
            };
            return designIcon != null ? BureauStyle.Icon(designIcon) : Load("CityIcons/" + name, true);
        }

        /// <summary>Картинки макета (логотип, персонажи) из Resources/UiArt. Нет файла — вернёт null.</summary>
        public static Sprite Art(string name) => BureauStyle.Art(name) ?? Load("UiArt/" + name, false);

        private static Sprite Load(string path, bool warn)
        {
            if (Cache.TryGetValue(path, out Sprite cached) && cached != null) return cached;
            // Берём текстуру целиком и собираем спрайт сами: если PNG в Unity импортирован как Sprite (Multiple)
            // со старой нарезкой, готовый спрайт может показывать только кусок картинки.
            Sprite sprite = null;
            Texture2D texture = Resources.Load<Texture2D>(path);
            if (texture != null)
            {
                texture.wrapMode = TextureWrapMode.Clamp;
                sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                    new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
            }
            else sprite = Resources.Load<Sprite>(path);
            if (sprite == null && warn) Debug.LogWarning("Нет иконки Resources/" + path);
            Cache[path] = sprite;
            return sprite;
        }

        /// <summary>Белый круг с гладким краем (рисуется один раз в коде).</summary>
        public static Sprite Circle
        {
            get
            {
                if (circle != null) return circle;
                const int size = 128;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                var pixels = new Color32[size * size];
                float radius = size * .5f;
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(radius, radius));
                    byte alpha = (byte)(Mathf.Clamp01(radius - distance) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                circle = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f);
                return circle;
            }
        }

        public static string GlyphOf(CityLocation location)
        {
            switch (location)
            {
                case CityLocation.Cafe: return "map_cafe";
                case CityLocation.Shop: return "map_shop";
                case CityLocation.Academy: return "map_academy";
                case CityLocation.EcoPark: return "map_ecopark";
                default: return "map_bureau";
            }
        }

        public static Color TintOf(CityLocation location)
        {
            switch (location)
            {
                case CityLocation.Cafe: return new Color32(0xF0, 0x95, 0x3A, 255);
                case CityLocation.Shop: return new Color32(0x0C, 0x8C, 0xE9, 255);
                case CityLocation.Academy: return new Color32(0x8E, 0x6B, 0xD9, 255);
                case CityLocation.EcoPark: return new Color32(0x17, 0xA2, 0x8F, 255);
                default: return new Color32(0x21, 0xA6, 0x66, 255);
            }
        }
    }
}
