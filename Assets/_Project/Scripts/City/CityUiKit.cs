using System;
using DeloUlybki.UI.Components;
using TMPro;
using DeloUlybki.UI.Components;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.City
{
    internal sealed class CityUiKit
    {
        internal static float TextScale = 1f;

        public readonly Color Cream;
        public readonly Color Ink;
        public readonly Color Accent;
        public readonly Color Muted;
        public readonly Color Outline;
        public readonly Sprite Card;
        public readonly Sprite Border;
        public readonly TMP_FontAsset Bold;
        public readonly TMP_FontAsset Heading;
        public readonly TMP_FontAsset Regular;

        public CityUiKit(Image canvasBackground, Image button, Image border, TMP_Text title, TMP_Text subtitle, TMP_Text tab)
        {
            Cream = canvasBackground.color;
            Ink = BureauStyle.Ink;
            Accent = BureauStyle.Accent;
            Muted = BureauStyle.Muted;
            Outline = border.color;
            Card = button.sprite;
            Border = border.sprite;
            Heading = title.font;
            Bold = tab.font;
            Regular = subtitle.font;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        public static void Stretch(RectTransform rect, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        public static void TopRow(RectTransform rect, float y, float height, float left = 0, float right = 0)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f, 1f);
            rect.offsetMin = new Vector2(left, -y - height);
            rect.offsetMax = new Vector2(-right, -y);
        }

        public static Image Image(RectTransform rect, Color color, Sprite sprite = null, bool raycast = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.raycastTarget = raycast;
            return image;
        }

        public Image Box(RectTransform rect, Color color, bool border = false, bool raycast = false)
        {
            var image = Image(rect, color, Card, raycast);
            if (Card != null && Card.border != Vector4.zero) image.type = UnityEngine.UI.Image.Type.Sliced;
            if (border && Border != null)
            {
                var outline = Rect("Outline", rect);
                Stretch(outline);
                var graphic = Image(outline, Outline, Border);
                if (Border.border != Vector4.zero) graphic.type = UnityEngine.UI.Image.Type.Sliced;
            }
            return image;
        }

        public TMP_Text Text(RectTransform parent, string value, float size, bool bold = false,
            Color? color = null, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            RectTransform rect = Rect("Label", parent);
            Stretch(rect, 5, 0, 5);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = bold ? (size >= 26 ? Heading : Bold) : Regular;
            text.text = value;
            size *= TextScale;
            text.fontSize = size;
            text.fontSizeMax = size;
            text.fontSizeMin = Mathf.Min(size, 10f);
            text.enableAutoSizing = true;
            text.color = color ?? Ink;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        public Button Button(RectTransform rect, string label, Action click, bool primary = false, float size = 15)
        {
            Image image = Box(rect, primary ? BureauStyle.Button : Color.white, !primary, true);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() =>
            {
                click();
                BureauAudio.Play(BureauCue.Button);
            });
            Text(rect, label, size, true, primary ? Color.white : Ink);
            return button;
        }

        public static void RowFraction(RectTransform rect, float start, float end, float gap = 3)
        {
            rect.anchorMin = new Vector2(start, 0);
            rect.anchorMax = new Vector2(end, 1);
            rect.offsetMin = new Vector2(gap, 0);
            rect.offsetMax = new Vector2(-gap, 0);
        }

        public static Image SpriteIcon(RectTransform parent, Sprite sprite, float inset = 7f)
        {
            var rect = Rect("Icon", parent);
            Stretch(rect, inset, inset, inset, inset);
            var image = Image(rect, Color.white, sprite);
            image.preserveAspect = true;
            return image;
        }
    }
}
