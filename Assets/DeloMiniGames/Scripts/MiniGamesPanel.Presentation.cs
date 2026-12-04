using System.Collections;
using DeloUlybki.UI.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeloMiniGames
{
    public sealed partial class MiniGamesPanel
    {
        [SerializeField] private TMP_FontAsset brandFont;
        private static readonly Color Paper = new Color32(248, 245, 233, 255);
        private static readonly Color Card = new Color32(255, 253, 246, 255);
        private static readonly Color CardLine = new Color32(217, 224, 212, 255);
        private static readonly Color SoftGreen = new Color32(230, 241, 228, 255);
        private static readonly Color Muted = new Color32(72, 102, 88, 255);
        private static readonly Color ErrorColor = new Color32(158, 58, 54, 255);
        private GameObject rulesOverlay;
        private bool RulesOpen => rulesOverlay != null && rulesOverlay.activeSelf;

        private void ShowPuzzleRules()
        {
            (string title, string rules) = kind switch
            {
                MiniGameKind.Match3 => ("Каменная загадка", "Смахни камень или нажми два соседних. Собирай ряды из трёх. Цель и оставшиеся ходы указаны над полем."),
                MiniGameKind.Word => ("Словесный шифр", "Введи слово за шесть попыток. + — буква на месте, ~ — в другой клетке, · — буквы нет."),
                MiniGameKind.Quiz => ("Финансовая академия", "Выбирай один ответ и читай пояснение. Для зачёта нужны четыре верных ответа из пяти."),
                _ => ("Пропавшие вещи", "Найди на картинке предметы из списка. Нужна помощь — нажми «Попросить подсказку».")
            };
            rulesOverlay = PuzzleRules.Show(root, regularFont, buttonShape, kind.ToString(), title, rules,
                () => { matchLastInput = Time.unscaledTime; });
        }

        private Image Rounded(RectTransform rect, Color color)
        {
            var image = Fill(rect, color);
            if (buttonShape != null)
            {
                image.sprite = buttonShape;
                image.type = Image.Type.Sliced;
            }
            return image;
        }

        private RectTransform PaperCard(RectTransform parent, string name, float x, float y, float w, float h, Color color)
        {
            var rect = Box(parent, name, x, y, w, h);
            Rounded(rect, CardLine);
            var fill = Box(rect, "Paper", 0, 0, 1, 1);
            fill.offsetMin = Vector2.one * 2;
            fill.offsetMax = -Vector2.one * 2;
            Rounded(fill, color);
            return rect;
        }

        private void DrawPuzzleHeader()
        {
            var mark = Fill(Box(root, "BureauMark", .049f, .008f, .102f, .068f), Color.white);
            mark.sprite = BureauStyle.Art("welcome-mark");
            mark.preserveAspect = true;
            TMP_Text wordmark = Label(root, "БЮРО\nУЛЫБОК", .167f, .011f, .29f, .057f, 40, ink, TextAnchor.MiddleLeft);
            if (brandFont != null)
            {
                wordmark.font = brandFont;
            }
            Fill(Box(root, "Divider", .05f, .073f, .90f, .002f), CardLine);
        }

        private Image Lupik(RectTransform parent, float x, float y, float w, float h, string mood)
        {
            var image = Fill(Box(parent, "Lupik", x, y, w, h), Color.white);
            image.preserveAspect = true;
            SetMood(image, mood);
            return image;
        }

        private static void SetMood(Image image, string mood)
        {
            image.sprite = BureauStyle.Art("lupik-" + mood);
        }

        private IEnumerator Pop(RectTransform target, float scale = 1.08f, float seconds = .18f)
        {
            yield return PuzzleFeedback.Tween(seconds,
                t => target.localScale = Vector3.one * (1 + Mathf.Sin(t * Mathf.PI) * (scale - 1)));
        }
    }
}
