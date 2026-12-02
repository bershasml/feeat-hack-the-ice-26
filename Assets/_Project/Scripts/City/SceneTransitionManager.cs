using System;
using System.Collections;
using UnityEngine;

namespace DeloUlybki.City
{
    public sealed class SceneTransitionManager : MonoBehaviour
    {
        private RectTransform root;
        private CanvasGroup blocker;
        private RectTransform movingPanel;
        private Vector2 panelOrigin;

        public bool Busy { get; private set; }
        public bool ReduceMotion { get; set; }
        public event Action Settled;

        internal void SetUp(RectTransform root, Color fadeColor)
        {
            this.root = root;
            var shield = CityUiKit.Rect("Transition", root);
            CityUiKit.Stretch(shield);
            CityUiKit.Image(shield, fadeColor, raycast: true);
            blocker = shield.gameObject.AddComponent<CanvasGroup>();
            HideShield();
        }

        public void EnterBuilding(CameraController camera, Vector2 target, Action show)
        {
            Run(Enter(camera, target, show));
        }

        public void LeaveBuilding(CameraController camera, CameraController.View end, Action show)
        {
            Run(Leave(camera, end, show));
        }

        public void Slide(RectTransform panel, bool opening, Action finished)
        {
            Run(SlidePanel(panel, opening, finished));
        }

        private void Run(IEnumerator transition)
        {
            if (Busy) return;
            Busy = true;
            blocker.transform.SetAsLastSibling();
            blocker.blocksRaycasts = true;
            StartCoroutine(Animate(transition));
        }

        private IEnumerator Animate(IEnumerator transition)
        {
            try
            {
                yield return transition;
            }
            finally
            {
                Busy = false;
                HideShield();
                Settled?.Invoke();
            }
        }

        private IEnumerator Enter(CameraController camera, Vector2 target, Action show)
        {
            var start = camera.Current;
            var end = camera.FocusOn(target);
            yield return Tween(.38f, t =>
            {
                camera.SetView(CameraController.View.Interpolate(start, end, t));
                blocker.alpha = Mathf.Clamp01((t - .36f) / .64f);
            });
            show();
            yield return Tween(.17f, t => blocker.alpha = 1f - t);
        }

        private IEnumerator Leave(CameraController camera, CameraController.View end, Action show)
        {
            yield return Tween(.14f, t => blocker.alpha = t);
            show();
            var start = camera.Current;
            yield return Tween(.38f, t =>
            {
                camera.SetView(CameraController.View.Interpolate(start, end, t));
                blocker.alpha = 1f - Mathf.Clamp01(t / .6f);
            });
        }

        private IEnumerator SlidePanel(RectTransform panel, bool opening, Action finished)
        {
            movingPanel = panel;
            panelOrigin = panel.anchoredPosition;
            Vector2 offset = Vector2.right * root.rect.width;
            yield return Tween(.28f, t => panel.anchoredPosition = panelOrigin + offset * (opening ? 1f - t : t));
            RestorePanelPosition();
            finished?.Invoke();
        }

        private IEnumerator Tween(float seconds, Action<float> sample)
        {
            if (!ReduceMotion)
            {
                float elapsed = 0f;
                while (elapsed < seconds)
                {
                    float t = elapsed / seconds;
                    sample(t * t * (3f - 2f * t));
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            sample(1f);
        }

        private void OnDisable()
        {
            if (blocker == null) return;
            StopAllCoroutines();
            RestorePanelPosition();
            Busy = false;
            HideShield();
        }

        private void RestorePanelPosition()
        {
            if (movingPanel != null) movingPanel.anchoredPosition = panelOrigin;
            movingPanel = null;
        }

        private void HideShield()
        {
            blocker.alpha = 0f;
            blocker.blocksRaycasts = false;
        }
    }
}
