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

            // В Game View редактора Screen.safeArea может приходить в разрешении
            // симулятора устройства и не совпадать с реальным размером окна.
            // Ограничиваем зону экраном, иначе UI уезжает за его пределы.
            float xMin = Mathf.Clamp01(safe.xMin / size.x);
            float yMin = Mathf.Clamp01(safe.yMin / size.y);
            float xMax = Mathf.Clamp01(safe.xMax / size.x);
            float yMax = Mathf.Clamp01(safe.yMax / size.y);
            if (xMax <= xMin || yMax <= yMin)
            {
                return;
            }

            rect.anchorMin = new Vector2(xMin, yMin);
            rect.anchorMax = new Vector2(xMax, yMax);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
