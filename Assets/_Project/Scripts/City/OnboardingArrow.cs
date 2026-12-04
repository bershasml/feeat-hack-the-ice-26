using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.City
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class OnboardingArrow : MaskableGraphic
    {
        private Vector2 start;
        private Vector2 end;

        public void Aim(Vector2 from, Vector2 to)
        {
            if (start == from && end == to)
            {
                return;
            }
            start = from;
            end = to;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if ((end - start).sqrMagnitude < 1)
            {
                return;
            }

            Vector2 corner = new Vector2(end.x, start.y);
            Vector2 previous = start;
            const int segments = 22;
            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector2 point = Vector2.Lerp(Vector2.Lerp(start, corner, t), Vector2.Lerp(corner, end, t), t);
                Line(mesh, previous, point);
                previous = point;
            }
            Vector2 back = (corner - end).normalized;
            Vector2 normal = new Vector2(back.y, -back.x);
            Line(mesh, end, end + back * 9 + normal * 6);
            Line(mesh, end, end + back * 9 - normal * 6);
        }

        private void Line(VertexHelper mesh, Vector2 a, Vector2 b)
        {
            Vector2 direction = (b - a).normalized;
            Vector2 edge = new Vector2(direction.y, -direction.x) * .9f;
            int first = mesh.currentVertCount;
            mesh.AddVert(a - edge, color, Vector2.zero);
            mesh.AddVert(a + edge, color, Vector2.zero);
            mesh.AddVert(b + edge, color, Vector2.zero);
            mesh.AddVert(b - edge, color, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }
    }
}
