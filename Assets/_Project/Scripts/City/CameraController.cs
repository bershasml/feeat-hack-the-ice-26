using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DeloUlybki.City
{
    public sealed class CameraController : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IInitializePotentialDragHandler, IDragHandler, IScrollHandler
    {
        public readonly struct View
        {
            public readonly Vector2 Position;
            public readonly float Zoom;

            public View(Vector2 position, float zoom)
            {
                Position = position;
                Zoom = zoom;
            }

            public static View Interpolate(View from, View to, float t) =>
                new View(Vector2.LerpUnclamped(from.Position, to.Position, t), Mathf.LerpUnclamped(from.Zoom, to.Zoom, t));
        }

        private sealed class Pointer
        {
            public Vector2 Origin;
            public Vector2 Position;
            public bool Moved;
        }

        private const float TapSlop = 8f;
        private const float MaxZoom = 1.65f;
        private readonly Dictionary<int, Pointer> pointers = new Dictionary<int, Pointer>(2);
        private RectTransform viewport;
        private RectTransform world;
        private View current = new View(Vector2.zero, 1f);
        private bool inputEnabled;
        private float lastMinimumZoom;

        public event Action<Vector2> Tapped;
        public View Current => current;

        public void SetUp(RectTransform viewport, RectTransform world)
        {
            this.viewport = viewport;
            this.world = world;
            SetView(current);
        }

        public void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;
            if (!enabled) pointers.Clear();
        }

        public void SetView(View view)
        {
            if (world == null || viewport == null) return;
            lastMinimumZoom = MinimumZoom;
            float zoom = Mathf.Max(.01f, view.Zoom);
            Vector2 extent = (world.rect.size * zoom - viewport.rect.size) * .5f;
            Vector2 offset = new Vector2(
                Mathf.Clamp(view.Position.x, -Mathf.Max(0, extent.x), Mathf.Max(0, extent.x)),
                Mathf.Clamp(view.Position.y, -Mathf.Max(0, extent.y), Mathf.Max(0, extent.y)));
            current = new View(offset, zoom);
            world.anchoredPosition = offset;
            world.localScale = new Vector3(zoom, zoom, 1f);
        }

        public View FocusOn(Vector2 worldPoint)
        {
            float zoom = Mathf.Max(current.Zoom + .28f, MinimumZoom * 1.30f);
            return new View(-worldPoint * zoom, zoom);
        }

        public View ResetTo(Vector2 worldPoint)
        {
            float zoom = MinimumZoom * 1.15f;
            return new View(-worldPoint * zoom, zoom);
        }

        /// <summary>Стартовый обзор: вся доступная высота карты по центру.</summary>
        public View Overview() => new View(Vector2.zero, MinimumZoom);
        public Vector2 ToWorld(Vector2 viewportPoint) => (viewportPoint - current.Position) / current.Zoom;

        private float MinimumZoom => Mathf.Max(.01f, Mathf.Min(
            viewport.rect.width / Mathf.Max(1f, world.rect.width),
            viewport.rect.height / Mathf.Max(1f, world.rect.height)));

        private void OnRectTransformDimensionsChange()
        {
            if (viewport == null || world == null) return;
            if (current.Zoom <= lastMinimumZoom + .001f)
            {
                SetView(Overview());
            }
            else
            {
                SetView(new View(current.Position, Mathf.Max(current.Zoom, MinimumZoom)));
            }
        }

        private void OnDisable() => pointers.Clear();
        private void OnApplicationFocus(bool focused)
        {
            if (!focused) pointers.Clear();
        }

        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!inputEnabled || eventData.button != PointerEventData.InputButton.Left || pointers.Count >= 2 ||
                !LocalPoint(eventData, out Vector2 position)) return;
            if (pointers.ContainsKey(eventData.pointerId)) return;
            var pointer = new Pointer { Origin = position, Position = position };
            pointers.Add(eventData.pointerId, pointer);
            if (pointers.Count == 2)
                foreach (Pointer item in pointers.Values) item.Moved = true;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (inputEnabled && LocalPoint(eventData, out Vector2 position))
                MovePointer(eventData.pointerId, position);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!pointers.TryGetValue(eventData.pointerId, out Pointer pointer)) return;
            if (LocalPoint(eventData, out Vector2 position)) MovePointer(eventData.pointerId, position);
            pointers.Remove(eventData.pointerId);
            if (inputEnabled && !pointer.Moved && viewport.rect.Contains(pointer.Position))
                Tapped?.Invoke(ToWorld(pointer.Position));
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (!inputEnabled || !LocalPoint(eventData, out Vector2 point)) return;
            float scroll = eventData.scrollDelta.y;
            float ticks = Mathf.Abs(scroll) > 10f ? scroll / 120f : scroll;
            ZoomAround(point, point, current.Zoom * Mathf.Pow(1.12f, ticks));
        }

        private void MovePointer(int id, Vector2 position)
        {
            if (!pointers.TryGetValue(id, out Pointer pointer)) return;
            Vector2 previous = pointer.Position;
            pointer.Position = position;

            if (pointers.Count == 2)
            {
                foreach (Pointer other in pointers.Values)
                {
                    if (ReferenceEquals(other, pointer)) continue;
                    float before = Vector2.Distance(previous, other.Position);
                    float after = Vector2.Distance(position, other.Position);
                    Vector2 oldCenter = (previous + other.Position) * .5f;
                    Vector2 newCenter = (position + other.Position) * .5f;
                    ZoomAround(oldCenter, newCenter, current.Zoom * (before > 5f ? after / before : 1f));
                }
                return;
            }

            if (!pointer.Moved)
            {
                if ((position - pointer.Origin).sqrMagnitude <= TapSlop * TapSlop) return;
                pointer.Moved = true;
                previous = pointer.Origin;
            }
            SetView(new View(current.Position + position - previous, current.Zoom));
        }

        private void ZoomAround(Vector2 oldPoint, Vector2 newPoint, float zoom)
        {
            float minimum = MinimumZoom;
            zoom = Mathf.Clamp(zoom, minimum, Mathf.Max(MaxZoom, minimum * 1.25f));
            SetView(new View(newPoint - ToWorld(oldPoint) * zoom, zoom));
        }

        private bool LocalPoint(PointerEventData eventData, out Vector2 point) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, eventData.position, eventData.pressEventCamera, out point);
    }
}
