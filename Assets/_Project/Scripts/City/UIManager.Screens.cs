using System;
using TMPro;
using DeloUlybki.UI.Components;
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
        private static readonly string[] CharacterNames = { "Лупик", "Фрост", "Блик" };
        private static readonly string[] CharacterArt = { "lupik-transparent-onboarding", "frost", "blik" };

        private static readonly Color HeroFill = new Color32(0xDD, 0xEE, 0xDF, 255);
        private static readonly Color SoftGreen = new Color32(0xE3, 0xEE, 0xDE, 255);
        private static readonly Color GoldFill = new Color32(0xFF, 0xF1, 0xCF, 255);
        private static readonly Color Gold = new Color32(0xD9, 0x99, 0x2B, 255); // янтарный контур звезды
        private static readonly Color Flame = new Color32(0xF0, 0x7A, 0x2E, 255);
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
            if (bold && (view == ScreenView.Home || view == ScreenView.Benefit ||
                (view == ScreenView.Tasks && !caseDetails)))
            {
                label.font = kit.Heading;
            }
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
            button.onClick.AddListener(() =>
            {
                click();
                BureauAudio.Play(BureauCue.Button);
            });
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
        private void SeeAll(RectTransform parent, float right, float y, Action click, string name = "All")
        {
            var rect = AtRight(parent, name, right, y, 64, 26);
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

        // ------------------------------------------------------------------
        // Главная
        // ------------------------------------------------------------------

        private float DrawHome()
        {
            int streak = quests.Streak;
            var config = game.Investigations.GetConfig(CaseId);
            var investigation = game.Investigations.GetProgress(CaseId);
            int found = investigation?.collectedClues.Count ?? 0;

            DrawCatalogHeader(26, true);
            Say(page, 87, 34, "Привет, " + DisplayName + "!", 25, true, CatalogInk).richText = false;
            Say(page, 116, 20, investigation?.isCompleted == true ? "Тайна пропавших улыбок раскрыта" :
                "Сегодня тебя ждёт новое расследование", 13, false, CatalogMuted);

            var strip = Panel(page, "Stats", 134, 48, Color.white, false, 18, 20);
            Stat(strip, 0, "stat_flame", Color.white, streak + " " + Days(streak) + "\nподряд");
            Stat(strip, 1, "stat_star", Color.white, game.XP + " XP");
            Stat(strip, 2, "stat_clue", Color.white, found + " " + Plural(found, "улика", "улики", "улик"));

            var hero = Panel(page, "DailyCase", 195, 186, CatalogCase, false);
            SayAt(hero, 18, 13, 215, 18, $"ДЕЛО ДНЯ  ·  +{config.rewardXp} XP", 11, true, CatalogMuted);
            SayAt(hero, 18, 36, 190, 63, config.title, 25, true, CatalogInk);
            int neededClues = config.requiredClueIds.Length;
            string description = investigation == null ? $"Найди {neededClues} {Plural(neededClues, "улику", "улики", "улик")} и раскрой тайну"
                : investigation.isCompleted ? "Дело раскрыто"
                : $"Улики {found}/{neededClues} · Дни с оплатой {investigation.paymentDays.Count}/{config.requiredPaymentDays}";
            SayAt(hero, 18, 105, 238, 26, description, 13, false, CatalogMuted);
            Pic(AtRight(hero, "Art", 14, 19, 108, 96), CityIcons.Art("case_folder"), Color.white);

            var next = GetHomeAction(investigation);
            var go = Slot(hero, "Go", 132, 44, 16, 16);
            string actionLabel = OnboardingActive ? "Начать расследование" : next.Label;
            homeCaseButton = CatalogButton(go, actionLabel, () =>
            {
                if (!OnboardingActive)
                {
                    next.Open();
                }
                else if (onboardingStep == OnboardingStep.Case)
                {
                    EndOnboarding(true);
                }
            }, CatalogHeroGreen, 15);
            Pic(AtRight(go, "Arrow", 15, 14, 16, 16), CityIcons.Get("icon_chevron"), Color.white);

            var level = Panel(page, "Level", 392, 86, Color.white, false);
            homeLevelCard = level;
            var star = At(level, "StarBox", 14, 15, 48, 48);
            kit.Box(star, CatalogGold);
            IconCenter(star, "star_solid", Color.white, 27);
            SayAt(level, 74, 12, 240, 24, "Уровень " + quests.Level + " · " + game.Experience.Rank, 17, true, CatalogInk);
            int toNext = 100 - quests.LevelProgress;
            SayAt(level, 74, 35, 240, 20, $"Ещё {toNext} XP до уровня {quests.Level + 1}", 12, false, CatalogMuted);
            Bar(level, 70, 8, 16, 86, quests.LevelProgress / 100f, CatalogLevel);
            Write(AtRight(level, "Xp", 10, 65, 75, 17), quests.LevelProgress + " / 100 XP", 10, true, CatalogMuted, TextAlignmentOptions.Right);

            var offers = Panel(page, "HomeBonuses", 486, 178, CatalogCard, true);
            var stripe = At(offers, "Accent", 2, 0, 7, 178);
            kit.Box(stripe, CatalogAmber);
            SayAt(offers, 20, 10, 211, 18, "БОНУСЫ ДЛЯ ТЕБЯ", 10, true, CatalogDarkGreen);
            SayAt(offers, 20, 28, 210, 52, "Награды и\nпредложения", 23, true, CatalogInk);
            SayAt(offers, 20, 83, 207, 35, "Предложения партнёров и особые награды за расследования", 12, false, CatalogMuted);
            CatalogGift(AtRight(offers, "Gift", 26, 18, 58, 58));
            CatalogButton(Slot(offers, "BrowseBonuses", 123, 42, 20, 24), "Смотреть бонусы",
                () => OpenBonuses(BonusTab.ForYou), CatalogGreen, 14);

            Say(page, 664, 24, "Твоё бюро", 19, true, CatalogInk);
            var tiles = Slot(page, "Tiles", 695, 80, 15, 16);
            Tile(tiles, 0, "Мои дела", "nav_cases", SoftGreen, kit.Accent, OpenCaseList);
            Tile(tiles, 1, "Город", "nav_map", new Color32(235, 228, 248, 255), CatalogMuted, () => Navigate(ScreenView.Map));
            Tile(tiles, 2, "Награды", "icon_gift", CatalogGold, Gold, () => OpenBonuses(BonusTab.Game));
            Tile(tiles, 3, "Персонажи", "characters", new Color32(226, 237, 249, 255), new Color32(60, 120, 166, 255), OpenCollection);

            var shortcuts = Slot(page, "DecorationShortcuts", 786, 46);
            HomeShortcut(shortcuts, 0, "Игры", () => Navigate(ScreenView.Puzzles));
            HomeShortcut(shortcuts, 1, "Магазин", OpenShop);
            HomeShortcut(shortcuts, 2, "Кабинет", OpenCabinet);

            float y = 846;
            if (!OnboardingActive && GuideEnabled && next.Hint.Length > 0)
            {
                LupikMood mood = investigation == null ? LupikMood.Thinking :
                    investigation.isCompleted || game.Investigations.CanComplete() ? LupikMood.Happy : LupikMood.Confident;
                y = DrawLupikTip(y, next.Hint, mood);
            }
            Say(page, y, 26, "Достижения", 19, true, CatalogInk);
            SeeAll(page, 20, y, ShowAchievements);
            var cards = Slot(page, "Cards", y + 34, 66);
            var shown = QuestSystem.Achievements[0];
            foreach (var item in QuestSystem.Achievements)
            {
                if (quests.IsUnlocked(item))
                {
                    shown = item;
                    break;
                }
            }
            bool unlocked = quests.IsUnlocked(shown);
            HomeBadge(cards, 0, "star_solid", Gold, GoldFill, false, shown.Title,
                unlocked ? "Получено" : quests.AchievementProgress(shown) + " из " + shown.Target);
            HomeBadge(cards, 1, "stat_flame", Color.white, Color.white, true, "Серия " + streak + " " + Days(streak),
                Mathf.Min(streak, 7) + " из 7 · так держать!");
            return y + 117;
        }

        private void HomeShortcut(RectTransform row, int index, string label, Action open)
        {
            var rect = CityUiKit.Rect(label, row);
            CityUiKit.RowFraction(rect, index / 3f, (index + 1) / 3f, 4);
            kit.Button(rect, label, open);
        }

        private void OpenCollection()
        {
            showAchievements = false;
            Navigate(ScreenView.Profile);
            if (view == ScreenView.Profile)
            {
                ScrollToCatalogItem("Collection");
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
            var label = kit.Text(cell, text, 12, true, CatalogInk, TextAlignmentOptions.Left);
            label.font = kit.Heading;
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

        private void HomeBadge(RectTransform row, int index, string icon, Color tint, Color fill, bool border,
            string title, string subtitle)
        {
            var card = CityUiKit.Rect("Badge" + index, row);
            CityUiKit.RowFraction(card, index * .5f, (index + 1) * .5f, 4);
            kit.Box(card, fill, border);
            IconAt(card, icon, tint, 12, 19, 28);
            var name = CityUiKit.Rect("Title", card);
            CityUiKit.TopRow(name, 12, 22, 48, 6);
            Write(name, title, 13, true, kit.Ink);
            var detail = CityUiKit.Rect("Detail", card);
            CityUiKit.TopRow(detail, 34, 20, 48, 6);
            Write(detail, subtitle, 10, false, kit.Muted);
        }

        // ------------------------------------------------------------------
        // Профиль
        // ------------------------------------------------------------------

        private float DrawProfile()
        {
            if (showAchievements) return DrawAchievementsPage();

            Say(page, 6, 44, "Профиль", 32, true, kit.Ink);
            var edit = AtRight(page, "Edit", 20, 12, 124, 36);
            kit.Button(edit, "Редактировать", ShowSettings, false, 12);

            // Карточка игрока
            var card = Panel(page, "Player", 64, 160, Color.white, true);
            Sprite avatar = CityIcons.Art("lupik-profile-avatar");
            var avatarRect = At(card, "Avatar", 16, 16, 84, 84);
            if (avatar != null) Pic(avatarRect, avatar, Color.white);
            else Disc(avatarRect, SoftGreen);
            SayAt(card, 114, 24, 200, 30, DisplayName, 24, true, kit.Ink).richText = false;
            SayAt(card, 114, 56, 200, 20, game.Experience.Rank, 14, false, kit.Muted);
            SayAt(card, 16, 112, 150, 20, "Уровень " + quests.Level, 14, true, kit.Ink);
            var xp = AtRight(card, "Xp", 16, 112, 150, 20);
            Write(xp, quests.LevelProgress + " / 100 XP", 12, false, kit.Muted, TextAlignmentOptions.Right);
            Bar(card, 138, 9, 16, 16, quests.LevelProgress / 100f, kit.Accent);

            // Статистика
            Say(page, 244, 28, "Статистика", 20, true, kit.Ink);
            var stats = Slot(page, "Stats", 280, 92);
            StatTile(stats, 0, quests.CasesSolved, "Раскрыто\nдел");
            StatTile(stats, 1, quests.CompletedQuests, "Решено\nзадач");
            StatTile(stats, 2, quests.RewardsClaimed, "Наград\nполучено");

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
                var badge = CityUiKit.Rect("Badge", disc);
                CityUiKit.Stretch(badge);
                Pic(badge, CityIcons.Art("s3-badge-" + i), unlocked ? Color.white : new Color(.82f, .85f, .80f, 1));
            }
            SayAt(ach, 16, 112, 280, 18, "Получено " + quests.CompletedCount + " из " + QuestSystem.Achievements.Count,
                11, false, kit.Muted);

            var collection = Panel(page, "Collection", 546, 144, Color.white, true);
            SayAt(collection, 16, 12, 240, 26, "Персонажи Бюро", 18, true, kit.Ink);
            var faces = Slot(collection, "Faces", 44, 90, 12, 12);
            for (int i = 0; i < CharacterNames.Length; i++)
            {
                var cell = CityUiKit.Rect("Character" + i, faces);
                CityUiKit.RowFraction(cell, i / (float)CharacterNames.Length, (i + 1) / (float)CharacterNames.Length, 4);
                var face = Slot(cell, "Portrait", 0, 66, 5, 5);
                Pic(face, CityIcons.Art(CharacterArt[i]), Color.white);
                Write(Slot(cell, "Name", 68, 21), CharacterNames[i], 12, true, kit.Ink, TextAlignmentOptions.Center);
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
