using UnityEngine;

namespace DeloUlybki.UI.Components
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class ScreenSafeArea : MonoBehaviour
    {
        private Rect previous;
        private Vector2Int resolution;

        private void OnEnable()
        {
            resolution = Vector2Int.zero;
            LateUpdate();
        }

        private void LateUpdate()
        {
            Rect safe = Screen.safeArea;
            var size = new Vector2Int(Screen.width, Screen.height);
            if (safe == previous && size == resolution)
            {
                return;
            }
            previous = safe;
            resolution = size;
            Apply((RectTransform)transform, safe, size);
        }

        internal static void Apply(RectTransform rect, Rect safe, Vector2Int size)
        {
            if (size.x <= 0 || size.y <= 0 || safe.width <= 0 || safe.height <= 0)
            {
                return;
            }
            rect.anchorMin = new Vector2(safe.xMin / size.x, safe.yMin / size.y);
            rect.anchorMax = new Vector2(safe.xMax / size.x, safe.yMax / size.y);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
