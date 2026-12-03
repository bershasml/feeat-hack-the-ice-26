using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.City
{
    /// <summary>
    /// Главная и профиль по макету. Рисуются в коде в общий ScrollRect (page), как остальные экраны.
    /// Картинки берутся из Resources/UiArt (logo, case_folder, avatar_detective, char_1..6):
    /// чтобы заменить, достаточно положить PNG с тем же именем.
    /// </summary>
    public sealed partial class UIManager
    {
        private const int CharacterCount = 6;

        private static readonly Color HeroFill = new Color32(0xDD, 0xEE, 0xDF, 255);
        private static readonly Color SoftGreen = new Color32(0xE3, 0xEE, 0xDE, 255);
        private static readonly Color GoldFill = new Color32(0xFF, 0xF1, 0xCF, 255);
        private static readonly Color Gold = new Color32(0xD9, 0x99, 0x2B, 255); // янтарный контур звезды
        private static readonly Color BodyText = new Color32(0x5B, 0x6B, 0x62, 255);
        private static readonly Color[] Pastels =
        {
            new Color32(0xFF, 0xF1, 0xCF, 255), new Color32(0xD6, 0xF0, 0xE3, 255),
            new Color32(0xFD, 0xEB, 0xD0, 255), new Color32(0xE6, 0xE1, 0xF9, 255),
            new Color32(0xC9, 0xE6, 0xFA, 255)
        };

        // ------------------------------------------------------------------
        // Маленькие помощники для вёрстки
        // ------------------------------------------------------------------

        // Полоса на всю ширину страницы: y — отступ сверху, h — высота
        private static RectTransform Slot(RectTransform parent, string name, float y, float h, float left = 20, float right = 20)
        {
            var rect = CityUiKit.Rect(name, parent);
            CityUiKit.TopRow(rect, y, h, left, right);
            return rect;
        }

        // Прямоугольник от левого верхнего угла родителя
        private static RectTransform At(RectTransform parent, string name, float x, float y, float w, float h)
        {
            var rect = CityUiKit.Rect(name, parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        // Прямоугольник от правого верхнего угла родителя
        private static RectTransform AtRight(RectTransform parent, string name, float right, float y, float w, float h)
        {
            var rect = CityUiKit.Rect(name, parent);
            rect.anchorMin = rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(1, 1);
            rect.anchoredPosition = new Vector2(-right, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        private TMP_Text Write(RectTransform rect, string text, float size, bool bold, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var label = kit.Text(rect, text, size, bold, color, align);
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            return label;
        }

        private TMP_Text Say(RectTransform parent, float y, float h, string text, float size, bool bold, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Left, float left = 20, float right = 20) =>
            Write(Slot(parent, "Text", y, h, left, right), text, size, bold, color, align);

        private TMP_Text SayAt(RectTransform parent, float x, float y, float w, float h, string text, float size,
            bool bold, Color color, TextAlignmentOptions align = TextAlignmentOptions.Left) =>
            Write(At(parent, "Text", x, y, w, h), text, size, bold, color, align);

        private static Image Pic(RectTransform rect, Sprite sprite, Color color)
        {
            var image = CityUiKit.Image(rect, color, sprite);
            image.preserveAspect = true;
            return image;
        }

        private static Image IconAt(RectTransform parent, string icon, Color tint, float x, float y, float size) =>
            Pic(At(parent, "Icon", x, y, size, size), CityIcons.Get(icon), tint);

        // Значок по центру родителя
        private static Image IconCenter(RectTransform parent, string icon, Color tint, float size)
        {
            var rect = CityUiKit.Rect("Icon", parent);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(size, size);
            return Pic(rect, CityIcons.Get(icon), tint);
        }

        // Круглая подложка (цветной круг) с картинкой внутри
        private static void Disc(RectTransform rect, Color color) => CityUiKit.Image(rect, color, CityIcons.Circle);

        private void Tappable(RectTransform rect, Image target, Action click)
        {
            target.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = target;
            button.onClick.AddListener(() => click());
        }

        // Карточка: белая с рамкой или цветная без рамки
        private RectTransform Panel(RectTransform parent, string name, float y, float h, Color fill, bool border,
            float left = 20, float right = 20)
        {
            var rect = Slot(parent, name, y, h, left, right);
            kit.Box(rect, fill, border);
            return rect;
        }

        private void Bar(RectTransform parent, float y, float h, float left, float right, float progress, Color color)
        {
            var back = CityUiKit.Rect("Bar", parent);
            CityUiKit.TopRow(back, y, h, left, right);
            kit.Box(back, new Color32(0xE8, 0xF3, 0xEC, 255));
            var fill = CityUiKit.Rect("Fill", back);
            CityUiKit.Stretch(fill);
            fill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
            var image = CityUiKit.Image(fill, color, kit.Card);
            if (kit.Card != null && kit.Card.border != Vector4.zero) image.type = Image.Type.Sliced;
        }

        // Ссылка «Все ›» справа от заголовка секции
        private void SeeAll(RectTransform parent, float right, float y, Action click)
        {
            var rect = AtRight(parent, "All", right, y, 64, 26);
            var hit = CityUiKit.Image(rect, new Color(1, 1, 1, 0), null, true);
            Tappable(rect, hit, click);
            var text = Write(rect, "Все", 13, true, kit.Accent, TextAlignmentOptions.Right);
            text.rectTransform.offsetMax = new Vector2(-14, 0);
            var chevron = AtRight(rect, "Chevron", 0, 7, 12, 12);
            Pic(chevron, CityIcons.Get("icon_chevron"), kit.Accent);
        }

        private static string Plural(int count, string one, string few, string many)
        {
            int tail = count % 100;
            if (tail >= 11 && tail <= 14) return many;
            switch (count % 10)
            {
                case 1: return one;
                case 2:
                case 3:
                case 4: return few;
                default: return many;
            }
        }

        private void Stat(RectTransform strip, int index, string icon, Color tint, string text)
        {
            var cell = CityUiKit.Rect("Stat" + index, strip);
            CityUiKit.RowFraction(cell, index / 3f, (index + 1) / 3f, 0);
            if (index > 0)
            {
                var line = CityUiKit.Rect("Divider", cell);
                line.anchorMin = new Vector2(0, .22f);
                line.anchorMax = new Vector2(0, .78f);
                line.sizeDelta = new Vector2(1, 0);
                CityUiKit.Image(line, kit.Outline);
            }
            var iconRect = CityUiKit.Rect("Icon", cell);
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0, .5f);
            iconRect.pivot = new Vector2(0, .5f);
            iconRect.anchoredPosition = new Vector2(10, 0);
            iconRect.sizeDelta = new Vector2(20, 20);
            Pic(iconRect, CityIcons.Get(icon), tint);
            var label = kit.Text(cell, text, 12, true, kit.Ink, TextAlignmentOptions.Left);
            label.rectTransform.offsetMin = new Vector2(34, 0);
            label.rectTransform.offsetMax = new Vector2(-2, 0);
        }

        private void Tile(RectTransform row, int index, string title, string icon, Color fill, Color tint, Action click)
        {
            var cell = CityUiKit.Rect(title, row);
            CityUiKit.RowFraction(cell, index / 4f, (index + 1) / 4f, 4);
            Tappable(cell, kit.Box(cell, Color.white, true), click);
            var square = CityUiKit.Rect("IconBox", cell);
            square.anchorMin = square.anchorMax = new Vector2(.5f, 1);
            square.pivot = new Vector2(.5f, 1);
            square.anchoredPosition = new Vector2(0, -10);
            square.sizeDelta = new Vector2(38, 38);
            kit.Box(square, fill);
            IconCenter(square, icon, tint, 22);
            var label = CityUiKit.Rect("Label", cell);
            CityUiKit.TopRow(label, 54, 20, 2, 2);
            Write(label, title, 11, true, kit.Ink, TextAlignmentOptions.Center);
        }

        private float DrawProfile()
        {
            if (showAchievements) return DrawAchievementsPage();

            Say(page, 6, 44, "Профиль", 32, true, kit.Ink);
            var edit = AtRight(page, "Edit", 20, 12, 124, 36);
            kit.Button(edit, "Редактировать", ShowSettings, false, 12);

            // Карточка игрока
            var card = Panel(page, "Player", 64, 160, Color.white, true);
            Sprite avatar = CityIcons.Art("avatar_detective");
            var avatarRect = At(card, "Avatar", 16, 16, 84, 84);
            if (avatar != null) Pic(avatarRect, avatar, Color.white);
            else Disc(avatarRect, SoftGreen);
            SayAt(card, 114, 24, 200, 30, "Детектив", 24, true, kit.Ink);
            SayAt(card, 114, 56, 200, 20, game.Experience.Rank, 14, false, kit.Muted);
            SayAt(card, 16, 112, 150, 20, "Уровень " + quests.Level, 14, true, kit.Ink);
            var xp = AtRight(card, "Xp", 16, 112, 150, 20);
            Write(xp, quests.LevelProgress + " / 100 XP", 12, false, kit.Muted, TextAlignmentOptions.Right);
            Bar(card, 138, 9, 16, 16, quests.LevelProgress / 100f, kit.Accent);

            // Статистика
            Say(page, 244, 28, "Статистика", 20, true, kit.Ink);
            var stats = Slot(page, "Stats", 280, 92);
            StatTile(stats, 0, quests.CasesSolved + (firstCase.MissionsCompleted == 2 ? 1 : 0), "Раскрыто\nдел");
            StatTile(stats, 1, quests.CompletedQuests + firstCase.MissionsCompleted, "Решено\nзадач");
            StatTile(stats, 2, quests.RewardsClaimed + (firstCase.Stage == Ulybograd.Features.Case.CaseStage.Completed ? 1 : 0), "Наград\nполучено");

            // Достижения
            var ach = Panel(page, "Achievements", 392, 138, Color.white, true);
            SayAt(ach, 16, 12, 200, 26, "Достижения", 18, true, kit.Ink);
            SeeAll(ach, 6, 12, ShowAchievements);
            var circles = Slot(ach, "Circles", 52, 54, 12, 12);
            int count = Mathf.Min(5, QuestSystem.Achievements.Count);
            for (int i = 0; i < count; i++)
            {
                bool unlocked = quests.IsUnlocked(QuestSystem.Achievements[i]);
                var cell = CityUiKit.Rect("Cell" + i, circles);
                CityUiKit.RowFraction(cell, i / 5f, (i + 1) / 5f, 0);
                var disc = CityUiKit.Rect("Disc", cell);
                disc.anchorMin = disc.anchorMax = new Vector2(.5f, .5f);
                disc.sizeDelta = new Vector2(50, 50);
                Disc(disc, unlocked ? Pastels[i % Pastels.Length] : new Color32(0xEE, 0xEE, 0xEA, 255));
                IconCenter(disc, "star_solid", unlocked ? Gold : new Color32(0xC9, 0xC9, 0xC2, 255), 24);
            }
            SayAt(ach, 16, 112, 280, 18, "Получено " + quests.CompletedCount + " из " + QuestSystem.Achievements.Count,
                11, false, kit.Muted);

            // Коллекция персонажей
            var collection = Panel(page, "Collection", 546, 128, Color.white, true);
            SayAt(collection, 16, 12, 240, 26, "Коллекция персонажей", 18, true, kit.Ink);
            var counter = AtRight(collection, "Counter", 16, 12, 70, 26);
            Write(counter, CharacterCount + " / " + CharacterCount, 14, true, kit.Accent, TextAlignmentOptions.Right);
            var faces = Slot(collection, "Faces", 54, 56, 12, 12);
            for (int i = 0; i < CharacterCount; i++)
            {
                var cell = CityUiKit.Rect("Cell" + i, faces);
                CityUiKit.RowFraction(cell, i / (float)CharacterCount, (i + 1) / (float)CharacterCount, 0);
                var face = CityUiKit.Rect("Face", cell);
                face.anchorMin = face.anchorMax = new Vector2(.5f, .5f);
                face.sizeDelta = new Vector2(48, 48);
                Sprite sprite = CityIcons.Art("char_" + (i + 1));
                if (sprite != null) Pic(face, sprite, Color.white);
                else Disc(face, Pastels[i % Pastels.Length]);
            }
            return 700;
        }

        private void StatTile(RectTransform row, int index, int value, string caption)
        {
            var tile = CityUiKit.Rect("Stat" + index, row);
            CityUiKit.RowFraction(tile, index / 3f, (index + 1) / 3f, 4);
            kit.Box(tile, SoftGreen);
            var number = CityUiKit.Rect("Value", tile);
            CityUiKit.TopRow(number, 12, 38, 2, 2);
            Write(number, value.ToString(), 28, true, kit.Ink, TextAlignmentOptions.Center);
            var label = CityUiKit.Rect("Caption", tile);
            CityUiKit.TopRow(label, 52, 34, 2, 2);
            Write(label, caption, 11, false, kit.Muted, TextAlignmentOptions.Top);
        }

        // Полный список достижений («Все»)
        private float DrawAchievementsPage()
        {
            Heading("Достижения");
            var back = Row("Back", 58, 38);
            kit.Button(back, "Назад", () => { showAchievements = false; RenderPage(); });
            return DrawAchievements(106f);
        }
    }
}
