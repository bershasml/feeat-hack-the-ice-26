using DeloUlybki.City;
using DeloUlybki.UI.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ulybograd.Features.MiniGames.Memory
{
    public partial class MemoryController
    {
        private static readonly Color ArchivePaper = new Color32(248, 245, 233, 255);
        private static readonly Color ArchiveTray = new Color32(232, 236, 224, 255);
        private static readonly Color ArchiveLine = new Color32(212, 224, 208, 255);
        private static readonly Color ArchiveWhite = new Color32(255, 253, 246, 255);
        private static readonly Color ArchiveGold = new Color32(247, 207, 117, 255);
        private static readonly Color ArchiveGreen = new Color32(28, 132, 76, 255);

        [SerializeField] private Sprite archivePill;
        [SerializeField] private Sprite archivePillOutline;
        [SerializeField] private TMP_FontAsset archiveBold;

        private RectTransform archive, archiveGrid;
        private Image progressFill, lupik;
        private Image[] backMedals, pairBadges, pairFlashes;
        private Coroutine progressAnimation;
        private Vector2 gridSize;

        private void ConfigureArchive(RectTransform safe)
        {
            archive = ArchiveBox(safe, "ArchiveLayout", 0, 0, 1, 1);
            var fit = archive.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 1080f / 1920f;
            ArchiveImage(archive, ArchivePaper);
            if (safe.parent.Find("Background") is RectTransform background)
            {
                background.GetComponent<Image>().color = ArchivePaper;
            }

            ArchiveArt(archive, "BureauLogo", BureauStyle.Art("catalog-logo"), .05f, .018f, .322f, .053f);
            ArchiveImage(ArchiveBox(archive, "HeaderDivider", .05f, .082f, .90f, .0015f), ArchiveLine);
            var exit = ArchiveBox(archive, "Закрыть", .87f, .020f, .080f, .045f);
            var close = exit.gameObject.AddComponent<Button>();
            close.targetGraphic = ArchiveImage(exit, ArchiveWhite, CityIcons.Circle);
            close.image.preserveAspect = true;
            close.image.raycastTarget = true;
            close.onClick.AddListener(ReturnToCity);
            ArchiveLabel(exit, "CloseLabel", "×", 0, 0, 1, 1, 52, true, BureauStyle.Ink, TextAlignmentOptions.Center);

            var title = safe.Find("TitleText").GetComponent<TMP_Text>();
            Reposition(title.rectTransform, archive, .055f, .106f, .89f, .070f);
            ArchiveTextStyle(title, 72, true, BureauStyle.Ink, TextAlignmentOptions.Left);
            ArchiveLabel(archive, "ArchiveInstructions", "Открой две карточки и найди одинаковые улики.", .055f, .188f, .89f,
                .041f, 32, false, BureauStyle.Muted);

            var stats = ArchiveFrame(archive, "ArchiveCounters", .05f, .245f, .90f, .119f, ArchiveWhite);
            ArchiveLabel(stats, "PairsLabel", "НАЙДЕНО ПАР", .047f, .09f, .42f, .22f, 26, true, BureauStyle.Muted);
            ArchiveLabel(stats, "AttemptsLabel", "ПОПЫТКИ", .535f, .09f, .415f, .22f, 26, true, BureauStyle.Muted);
            Reposition(progressText.rectTransform, stats, .047f, .33f, .38f, .39f);
            Reposition(attemptsText.rectTransform, stats, .535f, .33f, .415f, .39f);
            ArchiveTextStyle(progressText, 52, true, BureauStyle.Ink, TextAlignmentOptions.Left);
            ArchiveTextStyle(attemptsText, 52, true, BureauStyle.Ink, TextAlignmentOptions.Left);
            var track = ArchiveBox(stats, "ArchiveProgress", .047f, .805f, .906f, .10f);
            ArchiveImage(track, ArchiveLine, archivePill, true);
            progressFill = ArchiveImage(ArchiveBox(track, "Fill", 0, 0, 1, 1), ArchiveGreen, archivePill, true);

            var board = ArchiveFrame(archive, "ArchiveBoard", .05f, .375f, .90f, .396f, ArchiveTray);
            archiveGrid = (RectTransform)grid.transform;
            Reposition(archiveGrid, board, .022f, .036f, .956f, .928f);
            grid.childAlignment = TextAnchor.MiddleCenter;

            var guide = ArchiveFrame(archive, "ArchiveFeedback", .05f, .787f, .90f, .097f, ArchiveWhite);
            var medal = ArchiveImage(ArchiveBox(guide, "Disc", .025f, .08f, .18f, .84f), BureauStyle.Mint, CityIcons.Circle);
            medal.preserveAspect = true;
            lupik = ArchiveArt(guide, "ArchiveLupik", BureauStyle.Art("lupik-thinking"), .045f, .09f, .14f, .82f);
            ArchiveLabel(guide, "LupikName", "ЛУПИК", .225f, .08f, .72f, .23f, 23, true, ArchiveGreen);
            Reposition(resultText.rectTransform, guide, .225f, .32f, .72f, .60f);
            ArchiveTextStyle(resultText, 33, true, BureauStyle.Ink, TextAlignmentOptions.Left);

            StyleArchiveButton(safe.Find("BackButton").GetComponent<Button>(), .902f, .05f, .43f, "В город", false);
            StyleArchiveButton(safe.Find("RestartButton").GetComponent<Button>(), .902f, .52f, .43f, "Новая партия", true);
        }

        private void StyleArchiveButton(Button button, float y, float x, float w, string text, bool primary)
        {
            Reposition((RectTransform)button.transform, archive, x, y, w, .063f);
            button.image.sprite = archivePill != null ? archivePill : cardPrefab.image.sprite;
            button.image.type = Image.Type.Sliced;
            button.image.color = primary ? ArchiveGreen : ArchiveWhite;
            if (!primary && archivePillOutline != null)
            {
                var border = ArchiveImage(ArchiveBox((RectTransform)button.transform, "Outline", 0, 0, 1, 1),
                    ArchiveGreen, archivePillOutline, true);
                border.transform.SetAsFirstSibling();
            }
            var label = button.GetComponentInChildren<TMP_Text>();
            label.text = text;
            Reposition(label.rectTransform, (RectTransform)button.transform, .04f, 0, .92f, 1);
            ArchiveTextStyle(label, 38, true, primary ? Color.white : BureauStyle.Ink, TextAlignmentOptions.Center);
        }

        private void LateUpdate()
        {
            if (archiveGrid == null || archiveGrid.rect.size == gridSize)
            {
                return;
            }
            gridSize = archiveGrid.rect.size;
            float gap = gridSize.x * .018f;
            grid.spacing = Vector2.one * gap;
            grid.cellSize = new Vector2(Mathf.Max(1, (gridSize.x - 3 * gap) / 4), Mathf.Max(1, (gridSize.y - 2 * gap) / 3));
        }

        private void Guide(string text, string mood)
        {
            resultText.text = text;
            lupik.sprite = BureauStyle.Art("lupik-" + mood);
            lupik.color = Color.white;
        }

        private RectTransform ArchiveFrame(RectTransform parent, string name, float x, float y, float w, float h, Color color)
        {
            var frame = ArchiveBox(parent, name, x, y, w, h);
            ArchiveImage(frame, ArchiveLine, cardPrefab.image.sprite, true);
            var fill = ArchiveBox(frame, "Paper", 0, 0, 1, 1);
            fill.offsetMin = Vector2.one * 2;
            fill.offsetMax = -Vector2.one * 2;
            ArchiveImage(fill, color, cardPrefab.image.sprite, true);
            return frame;
        }

        private static Image ArchiveImage(RectTransform rect, Color color, Sprite sprite = null, bool sliced = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (sprite != null && sliced)
            {
                image.type = Image.Type.Sliced;
            }
            return image;
        }

        private static Image ArchiveArt(RectTransform parent, string name, Sprite sprite, float x, float y, float w, float h)
        {
            var image = ArchiveImage(ArchiveBox(parent, name, x, y, w, h), Color.white, sprite);
            image.preserveAspect = true;
            return image;
        }

        private void ArchiveLabel(RectTransform parent, string name, string text, float x, float y, float w, float h,
            int size, bool bold, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Left)
        {
            var label = ArchiveBox(parent, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            ArchiveTextStyle(label, size, bold, color, alignment);
        }

        private void ArchiveTextStyle(TMP_Text label, int size, bool bold, Color color, TextAlignmentOptions alignment)
        {
            label.font = bold && archiveBold != null ? archiveBold : resultText.font;
            label.fontStyle = FontStyles.Normal;
            label.enableAutoSizing = true;
            label.fontSize = label.fontSizeMax = size;
            label.fontSizeMin = 16;
            label.color = color;
            label.alignment = alignment;
            label.raycastTarget = false;
        }

        private static RectTransform ArchiveBox(RectTransform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            Reposition(rect, parent, x, y, w, h);
            return rect;
        }

        private static void Reposition(RectTransform rect, RectTransform parent, float x, float y, float w, float h)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(x, 1 - y - h);
            rect.anchorMax = new Vector2(x + w, 1 - y);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
