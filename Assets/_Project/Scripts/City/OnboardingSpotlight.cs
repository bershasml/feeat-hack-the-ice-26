using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.City
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class OnboardingSpotlight : MaskableGraphic
    {
        private Rect opening;
        private float radius;
        private bool passThrough;

        public void SetOpening(Rect rect, float rounding, bool allowInput)
        {
            if (opening == rect && radius == rounding && passThrough == allowInput)
            {
                return;
            }
            opening = rect;
            radius = rounding;
            passThrough = allowInput;
            SetVerticesDirty();
        }

        public override bool Raycast(Vector2 screenPoint, Camera eventCamera)
        {
            if (!base.Raycast(screenPoint, eventCamera))
            {
                return false;
            }
            if (!passThrough || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    rectTransform, screenPoint, eventCamera, out var local) || !opening.Contains(local))
            {
                return true;
            }
            float r = Mathf.Min(radius, Mathf.Min(opening.width, opening.height) * .5f);
            var nearest = new Vector2(
                Mathf.Clamp(local.x, opening.xMin + r, opening.xMax - r),
                Mathf.Clamp(local.y, opening.yMin + r, opening.yMax - r));
            return (local - nearest).sqrMagnitude > r * r;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect outer = rectTransform.rect;
            if (opening.width <= 0 || opening.height <= 0)
            {
                Quad(mesh, outer);
                return;
            }

            Quad(mesh, Rect.MinMaxRect(outer.xMin, outer.yMin, opening.xMin, outer.yMax));
            Quad(mesh, Rect.MinMaxRect(opening.xMax, outer.yMin, outer.xMax, outer.yMax));
            Quad(mesh, Rect.MinMaxRect(opening.xMin, outer.yMin, opening.xMax, opening.yMin));
            Quad(mesh, Rect.MinMaxRect(opening.xMin, opening.yMax, opening.xMax, outer.yMax));

            float r = Mathf.Min(radius, Mathf.Min(opening.width, opening.height) * .5f);
            if (r <= 0)
            {
                return;
            }
            Corner(mesh, opening.min, r, -1, -1);
            Corner(mesh, new Vector2(opening.xMax, opening.yMin), r, 1, -1);
            Corner(mesh, opening.max, r, 1, 1);
            Corner(mesh, new Vector2(opening.xMin, opening.yMax), r, -1, 1);
        }

        private void Quad(VertexHelper mesh, Rect rect)
        {
            if (rect.width <= 0 || rect.height <= 0)
            {
                return;
            }
            int first = mesh.currentVertCount;
            mesh.AddVert(rect.min, color, Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMin, rect.yMax), color, Vector2.zero);
            mesh.AddVert(rect.max, color, Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMax, rect.yMin), color, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        private void Corner(VertexHelper mesh, Vector2 corner, float r, int x, int y)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(corner, color, Vector2.zero);
            Vector2 center = corner - new Vector2(x, y) * r;
            const int segments = 8;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * Mathf.PI / (2 * segments);
                mesh.AddVert(center + new Vector2(x * Mathf.Cos(angle), y * Mathf.Sin(angle)) * r, color, Vector2.zero);
                if (i > 0)
                {
                    mesh.AddTriangle(first, first + i, first + i + 1);
                }
            }
        }
    }
}
