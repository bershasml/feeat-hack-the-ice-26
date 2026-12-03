using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DeloMiniGames
{
    public sealed class Match3Swipe : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private RectTransform board;
        private Action<Vector2> swipe;
        private Func<bool> canStart;
        private readonly HashSet<int> blockedPresses = new HashSet<int>();
        private readonly HashSet<int> drags = new HashSet<int>();

        internal void Bind(RectTransform board, Func<bool> canStart, Action<Vector2> swipe)
        {
            this.board = board;
            this.canStart = canStart;
            this.swipe = swipe;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            int id = eventData.pointerId;
            drags.Remove(id);
            if (canStart())
            {
                blockedPresses.Remove(id);
            }
            else
            {
                blockedPresses.Add(id);
                eventData.eligibleForClick = false;
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            eventData.eligibleForClick = false;
            if (canStart() && !blockedPresses.Remove(eventData.pointerId))
            {
                drags.Add(eventData.pointerId);
            }
        }

        public void OnDrag(PointerEventData eventData) {}

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!drags.Remove(eventData.pointerId) || !canStart() || board == null ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(board, eventData.pressPosition, eventData.pressEventCamera, out Vector2 start) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(board, eventData.position, eventData.pressEventCamera, out Vector2 end))
            {
                return;
            }
            Vector2 difference = end - start;
            if (Mathf.Max(Mathf.Abs(difference.x), Mathf.Abs(difference.y)) >= board.rect.width / Match3Game.Size * .24f)
            {
                swipe?.Invoke(difference);
            }
        }
    }
}
