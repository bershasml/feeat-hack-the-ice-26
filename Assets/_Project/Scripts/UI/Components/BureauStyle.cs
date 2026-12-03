using UnityEngine;

namespace DeloUlybki.UI.Components
{
    public static class BureauStyle
    {
        public static readonly Color Cream = new Color32(255, 249, 239, 255);
        public static readonly Color Mint = new Color32(221, 245, 233, 255);
        public static readonly Color Ink = new Color32(23, 63, 56, 255);
        public static readonly Color Accent = new Color32(33, 166, 107, 255);
        public static readonly Color Button = new Color32(25, 116, 77, 255);
        public static readonly Color Muted = new Color32(73, 103, 92, 255);

        public static Sprite Art(string name) => Resources.Load<Sprite>("Bureau/Art/" + name);
        public static Sprite Icon(string name) => Resources.Load<Sprite>("Bureau/Icons/" + name);
    }
}
