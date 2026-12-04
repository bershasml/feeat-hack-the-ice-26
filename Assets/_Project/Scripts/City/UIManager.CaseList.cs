using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.City
{
    /// <summary>
    /// Вкладка «Дела» по макету: шапка, Лупик, фильтры и карточки дел.
    /// Нажатие на карточку открывает само расследование (DrawCase).
    /// </summary>
    public sealed partial class UIManager
    {
        private enum CaseFilter { All, Active, Completed }

        private CaseFilter caseFilter;
        private bool caseDetails; // false — список дел, true — открытое дело

        // Цвета макета
        private static readonly Color CaseHighlight = new Color32(12, 140, 233, 255);    // синяя рамка активного дела
        private static readonly Color CaseChipIdle = new Color32(238, 241, 228, 255);    // невыбранный фильтр
        private static readonly Color CaseCover = new Color32(214, 197, 155, 255);       // заглушка обложки
        private static readonly Color CaseEmptyCover = new Color32(216, 214, 200, 255);  // заглушка пустой карточки
        private static readonly Color CaseTrack = new Color32(222, 230, 220, 255);       // фон полосы прогресса

        // Вход во вкладку через нижнее меню и плитки: всегда показываем список
        private void OpenCaseList()
        {
            if (!CanNavigate) return;
            caseDetails = false;
            page.anchoredPosition = Vector2.zero;
            Navigate(ScreenView.Tasks);
        }

        private float DrawCaseList()
        {
            DrawCaseHeader();

            // Заголовок и Лупик
            SayAt(page, 18, 54, 190, 44, "Дела", 32, true, CatalogDarkGreen);
            SayAt(page, 18, 102, 200, 38, "Расследуй дела, собирай улики\nи раскрывай тайны города!",
                12, false, CatalogMuted);
            var circle = AtRight(page, "LupikCircle", 36, 56, 110, 110);
            Disc(circle, CatalogCase);
            var lupik = CityUiKit.Rect("Lupik", circle);
            CityUiKit.Stretch(lupik, 4, 2, 4, 2);
            Sprite thinking = CityIcons.Art("lupik-cases");
            Pic(lupik, thinking != null ? thinking : CityIcons.Art(LupikArt(LupikMood.Thinking)), Color.white);

            // Фильтры
            var filters = Panel(page, "CaseFilters", 170, 52, CatalogCard, true, 17, 17);
            CaseFilterButton(filters, CaseFilter.All, "Все дела", .015f, .34f);
            CaseFilterButton(filters, CaseFilter.Active, "Активные", .355f, .665f);
            CaseFilterButton(filters, CaseFilter.Completed, "Завершённые", .68f, .985f);

            // Карточки
            var progress = game.Investigations.GetProgress(CaseId);
            bool completed = progress?.isCompleted == true;
            bool visible = caseFilter == CaseFilter.All ||
                (caseFilter == CaseFilter.Active && progress != null && !completed) ||
                (caseFilter == CaseFilter.Completed && completed);

            float y = 232;
            if (visible)
            {
                y = DrawCaseCard(y);
            }
            else
            {
                Say(page, y + 20, 40,
                    caseFilter == CaseFilter.Active ? "Активных дел пока нет" : "Завершённых дел пока нет",
                    14, false, CatalogMuted, TextAlignmentOptions.Center);
                y += 80;
            }

            // Пустые места под будущие дела
            if (caseFilter == CaseFilter.All)
            {
                y = DrawEmptyCaseCard(y, 0);
                y = DrawEmptyCaseCard(y, 1);
            }
            return y + 8;
        }

        // Логотип, круглая кнопка бонусов и разделитель
        private void DrawCaseHeader()
        {
            var row = Slot(page, "CatalogHeader", 0, 46, 18, 18);
            Pic(At(row, "Logo", 0, 0, 120, 40), CityIcons.Art("catalog-logo"), Color.white);

            var bell = AtRight(row, "Bell", 0, 6, 28, 28);
            var circle = CityUiKit.Image(bell, Color.white, CityIcons.Circle);
            Tappable(bell, circle, () => OpenBonuses(BonusTab.ForYou));
            bool hasReward = quests.CanClaimGift || quests.CanClaimChallenge || quests.CanClaimCashback ||
                game.Rewards.CanClaimDemoReward() || game.Rewards.CanClaimInvestigationReward(CaseId);
            if (hasReward)
            {
                Disc(AtRight(bell, "Dot", -2, -2, 9, 9), CatalogGreen);
            }

            CityUiKit.Image(Slot(row, "Divider", 45, 1, 0, 0), kit.Outline);
        }

        private void CaseFilterButton(RectTransform row, CaseFilter filter, string label, float min, float max)
        {
            var rect = CityUiKit.Rect("Filter_" + filter, row);
            rect.anchorMin = new Vector2(min, 0);
            rect.anchorMax = new Vector2(max, 1);
            rect.offsetMin = new Vector2(2, 8);
            rect.offsetMax = new Vector2(-2, -8);

            bool selected = caseFilter == filter;
            var button = kit.Button(rect, label, () =>
            {
                caseFilter = filter;
                RenderPage();
            }, true, 12);
            button.image.color = selected ? CatalogHeroGreen : CaseChipIdle;
            var text = button.GetComponentInChildren<TMP_Text>();
            text.font = kit.Heading;
            text.color = selected ? Color.white : CatalogDarkGreen;
        }

        private float DrawCaseCard(float y)
        {
            var config = game.Investigations.GetConfig(CaseId);
            var progress = game.Investigations.GetProgress(CaseId);
            int needed = config.requiredClueIds.Length;
            int found = progress?.collectedClues.Count ?? 0;
            bool completed = progress?.isCompleted == true;

            // Рамка — внешний прямоугольник, внутри светлая карточка
            var card = Slot(page, "CaseCard", y, 152, 17, 17);
            var frame = kit.Box(card, completed ? kit.Outline : CaseHighlight);
            var inner = CityUiKit.Rect("Inner", card);
            CityUiKit.Stretch(inner, 2.5f, 2.5f, 2.5f, 2.5f);
            kit.Box(inner, CatalogCard);
            Tappable(card, frame, OpenCase);

            // Обложка: положи case-cover.png в Resources/Bureau/Art, и она заменит заглушку
            var cover = At(card, "Cover", 11, 12, 100, 128);
            Sprite art = CityIcons.Art("case-cover");
            if (art != null) Pic(cover, art, Color.white);
            else kit.Box(cover, CaseCover);

            // Статус
            var chip = At(card, "Status", 122, 11, 86, 26);
            kit.Box(chip, CatalogMint);
            Disc(At(chip, "Dot", 10, 9, 8, 8), completed ? CatalogMuted : CatalogGreen);
            string status = completed ? "Завершено" : progress != null ? "Активно" : "Новое";
            SayAt(chip, 23, 3, 60, 20, status, 11, true, CatalogDarkGreen);

            Write(Slot(card, "Title", 42, 28, 124, 8), config.title, 18, true, CatalogInk);
            Write(Slot(card, "Description", 72, 46, 124, 28), config.description.Trim(), 11, false, CatalogInk);
            Pic(AtRight(card, "Chevron", 18, 70, 12, 12), CityIcons.Get("icon_chevron"), CatalogDarkGreen);

            // Прогресс по уликам
            SayAt(card, 144, 119, 44, 20, found + " / " + needed, 14, true, CatalogInk);
            var track = Slot(card, "Progress", 126, 6, 190, 16);
            kit.Box(track, CaseTrack);
            if (found > 0)
            {
                var fill = CityUiKit.Rect("Fill", track);
                CityUiKit.Stretch(fill);
                fill.anchorMax = new Vector2(Mathf.Clamp01(found / (float)Mathf.Max(1, needed)), 1f);
                kit.Box(fill, CatalogDarkGreen);
            }
            return y + 163;
        }

        private float DrawEmptyCaseCard(float y, int index)
        {
            var card = Panel(page, "EmptyCase" + index, y, 130, CatalogCard, true, 17, 17);
            kit.Box(At(card, "Cover", 11, 11, 100, 108), CaseEmptyCover);
            return y + 141;
        }
    }
}
