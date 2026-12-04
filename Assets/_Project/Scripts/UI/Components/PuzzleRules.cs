using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.UI.Components
{
    public static class PuzzleRules
    {
        public static GameObject Show(RectTransform parent, TMP_FontAsset font, Sprite shape,
            string id, string title, string instructions, Action dismissed = null)
        {
            string key = "delo_ulybki.puzzle_rules." + id;
            if (PlayerPrefs.GetInt(key, 0) != 0)
            {
                return null;
            }

            var shade = Place(parent, "PuzzleRules", 0, 0, 1, 1);
            AddImage(shade, new Color(.06f, .17f, .13f, .72f));
            bool hidden = id == "HiddenObjects";
            var card = hidden
                ? Place(shade, "RulesCard", .10f, .30f, .90f, .70f)
                : Place(shade, "RulesCard", .07f, .26f, .93f, .74f);
            AddImage(card, BureauStyle.Cream, shape);
            if (hidden)
            {
                card.gameObject.AddComponent<Mask>();
                var background = AddImage(Place(card, "Paper", 0, 0, 1, 1), Color.white);
                background.sprite = BureauStyle.Art("final-reward-paper");
                background.raycastTarget = false;
            }
            var portrait = AddImage(Place(card, "Lupik", .33f, .64f, .67f, .94f), Color.white);
            portrait.sprite = BureauStyle.Art(hidden ? "lupik-surprised" : "lupik-confident");
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            AddText(Place(card, "RulesTitle", .07f, .51f, .93f, .65f), title, font, hidden ? 45 : 49);
            AddText(Place(card, "RulesText", .08f, .29f, .92f, .50f), instructions, font, hidden ? 31 : 36);

            void Dismiss()
            {
                if (!shade.gameObject.activeSelf)
                {
                    return;
                }
                PlayerPrefs.SetInt(key, 1);
                PlayerPrefs.Save();
                shade.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(shade.gameObject);
                dismissed?.Invoke();
            }
            AddButton(Place(card, "RulesPlay", .08f, .14f, .92f, .26f), font, shape, "Играть", true, Dismiss);
            AddButton(Place(card, "RulesSkip", .16f, .025f, .84f, .14f), font, shape, "Пропустить", false, Dismiss);
            return shade.gameObject;
        }

        public static void Victory(RectTransform parent, TMP_FontAsset font, Sprite shape, string title, string receipt)
        {
            var shade = Place(parent, "PuzzleVictory", 0, 0, 1, 1);
            AddImage(shade, new Color(.06f, .17f, .13f, .68f));
            var card = Place(shade, "VictoryCard", .09f, .27f, .91f, .73f);
            AddImage(card, BureauStyle.Cream, shape);
            AddText(Place(card, "Title", .06f, .83f, .94f, .97f), title, font, 45);
            var portrait = AddImage(Place(card, "Lupik", .23f, .35f, .77f, .80f), Color.white);
            portrait.sprite = BureauStyle.Art("s3-victory");
            portrait.preserveAspect = true;
            string[] rows = string.IsNullOrWhiteSpace(receipt) ? new[] { "Головоломка пройдена" } : receipt.Split('·');
            for (int i = 0; i < rows.Length; i++)
            {
                float step = .90f / rows.Length;
                var tile = Place(card, "Result", .05f + step * i, .17f, .04f + step * (i + 1), .33f);
                AddImage(tile, i == 1 ? new Color32(255, 241, 209, 255) : BureauStyle.Mint, shape);
                AddText(Place(tile, "Receipt", .03f, .07f, .97f, .93f), rows[i].Trim(), font, 28);
            }
            AddButton(Place(card, "Continue", .06f, .025f, .94f, .15f), font, shape, "Продолжить", true,
                () => UnityEngine.Object.Destroy(shade.gameObject));
        }

        private static RectTransform Place(Transform parent, string name, float x1, float y1, float x2, float y2)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(x1, y1);
            rect.anchorMax = new Vector2(x2, y2);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static Image AddImage(RectTransform rect, Color color, Sprite shape = null)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = shape;
            if (shape != null)
            {
                image.type = Image.Type.Sliced;
            }
            return image;
        }

        private static TMP_Text AddText(RectTransform rect, string value, TMP_FontAsset font, float size)
        {
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font != null ? font : TMP_Settings.defaultFontAsset;
            text.text = value;
            text.fontSizeMax = text.fontSize = size;
            text.fontSizeMin = size * .38f;
            text.enableAutoSizing = true;
            text.color = BureauStyle.Ink;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        private static void AddButton(RectTransform rect, TMP_FontAsset font, Sprite shape, string label, bool primary, Action click)
        {
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = AddImage(rect, primary ? BureauStyle.Button : BureauStyle.Mint, shape);
            AddText(Place(rect, "Text", .02f, 0, .98f, 1), label, font, 35).color = primary ? Color.white : BureauStyle.Ink;
            button.onClick.AddListener(() => click());
        }
    }
}
