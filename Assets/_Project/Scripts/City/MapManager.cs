using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.City
{
    public sealed class MapManager : MonoBehaviour
    {
        private sealed class BuildingView
        {
            public CityLocationInfo Info;
            public RectTransform Target;
            public RectTransform Marker;
            public Vector2 MarkerOffset;
            public RectTransform Badge;
            public RectTransform FloatingIcon;
            public TMP_Text StateText;
            public Image QuestIcon;
            public Image CompleteIcon;
        }

        private readonly List<BuildingView> buildings = new List<BuildingView>();
        private CameraController cameraController;
        private bool reduceMotion;

        public event Action<CityLocation> Selected;
        public CameraController Camera => cameraController;
        public bool ReduceMotion { set => reduceMotion = value; }

        internal void Build(CityUiKit kit, CityMapArtwork artwork)
        {
            var viewport = (RectTransform)transform;
            gameObject.AddComponent<RectMask2D>();
            CityUiKit.Image(viewport, kit.Cream, raycast: true);
            var world = CityUiKit.Rect("City", viewport);
            world.sizeDelta = new Vector2(Mathf.Max(320f, artwork.size.x), Mathf.Max(480f, artwork.size.y));

            if (artwork.city != null)
            {
                var backdrop = CityUiKit.Rect("CityArtwork", world);
                CityUiKit.Stretch(backdrop);
                CityUiKit.Image(backdrop, Color.white, artwork.city);
            }

            var specs = CityLocations.All.Select(info => (info, art: artwork.GetBuilding(info.Id)))
                .OrderByDescending(entry => entry.art.position.y).ToArray();
            foreach (var entry in specs)
            {
                var target = CityUiKit.Rect(entry.info.Id.ToString(), world);
                target.anchoredPosition = Vector2.Scale(entry.art.position - Vector2.one * .5f, world.sizeDelta);
                target.sizeDelta = new Vector2(Mathf.Max(44f, entry.art.size.x), Mathf.Max(44f, entry.art.size.y));
                if (entry.art.sprite != null)
                    CityUiKit.SpriteIcon(target, entry.art.sprite);
                buildings.Add(new BuildingView { Info = entry.info, Target = target, MarkerOffset = entry.art.markerOffset });
            }

            for (int i = 0; i < specs.Length; i++)
            {
                var view = buildings[i];
                var art = specs[i].art;
                view.Marker = CityUiKit.Rect(view.Info.Name, world);
                view.Marker.anchoredPosition = view.Target.anchoredPosition + art.markerOffset;
                view.Marker.sizeDelta = new Vector2(106, 34);
                if (art.showName || (art.sprite == null && artwork.city == null))
                {
                    kit.Box(view.Marker, Color.white, true);
                    kit.Text(view.Marker, view.Info.Name, 14, true);
                }

                if (art.floatingIcon != null)
                {
                    var icon = CityUiKit.Rect("FloatingIcon", view.Marker);
                    icon.anchoredPosition = new Vector2(0, 41);
                    icon.sizeDelta = new Vector2(52, 52);
                    CityUiKit.SpriteIcon(icon, art.floatingIcon);
                    view.FloatingIcon = icon;
                }

                view.Badge = CityUiKit.Rect("QuestState", view.Marker);
                view.Badge.anchoredPosition = new Vector2(46, 22);
                view.Badge.sizeDelta = new Vector2(48, 25);
                if (artwork.questBadge != null)
                    view.QuestIcon = CreateBadgeIcon(view.Badge, artwork.questBadge);
                if (artwork.completeBadge != null)
                    view.CompleteIcon = CreateBadgeIcon(view.Badge, artwork.completeBadge);
                view.StateText = kit.Text(view.Badge, "", 12, true);
            }

            cameraController = gameObject.AddComponent<CameraController>();
            cameraController.SetUp(viewport, world);
            cameraController.SetView(cameraController.ResetTo(PositionOf(CityLocation.Bureau)));
            cameraController.Tapped += OnTap;
        }

        private static Image CreateBadgeIcon(RectTransform parent, Sprite sprite)
        {
            RectTransform icon = CityUiKit.Rect("BadgeIcon", parent);
            CityUiKit.Stretch(icon);
            var image = CityUiKit.Image(icon, Color.white, sprite);
            image.preserveAspect = true;
            return image;
        }

        public Vector2 PositionOf(CityLocation location) =>
            buildings.Find(view => view.Info.Id == location).Target.anchoredPosition;

        public void Refresh(QuestSystem quests)
        {
            foreach (BuildingView view in buildings)
            {
                bool done = quests.IsDone(view.Info.Id);
                if (view.QuestIcon != null) view.QuestIcon.enabled = !done;
                if (view.CompleteIcon != null) view.CompleteIcon.enabled = done;
                view.StateText.text = done
                    ? (view.CompleteIcon == null ? "Готово" : "")
                    : (view.QuestIcon == null ? "!" : "");
            }
        }

        private void Update()
        {
            float time = Time.unscaledTime;
            for (int i = 0; i < buildings.Count; i++)
            {
                BuildingView view = buildings[i];
                float bob = reduceMotion ? 0f : Mathf.Sin(time * 2.4f + i * .8f) * 3f;
                view.Marker.anchoredPosition = view.Target.anchoredPosition + view.MarkerOffset + Vector2.up * bob;
            }
        }

        private void OnTap(Vector2 point)
        {
            for (int i = buildings.Count - 1; i >= 0; i--)
            {
                BuildingView view = buildings[i];
                bool hitIcon = view.FloatingIcon != null && ContainsRelative(view.FloatingIcon, view.Marker, point);
                if (Contains(view.Marker, point) || hitIcon || ContainsRelative(view.Badge, view.Marker, point))
                {
                    Selected?.Invoke(view.Info.Id);
                    return;
                }
            }

            for (int i = buildings.Count - 1; i >= 0; i--)
            {
                BuildingView view = buildings[i];
                if (!Contains(view.Target, point)) continue;
                Selected?.Invoke(view.Info.Id);
                return;
            }
        }

        private static bool Contains(RectTransform target, Vector2 point) =>
            target.rect.Contains(point - target.anchoredPosition);

        private static bool ContainsRelative(RectTransform target, RectTransform parent, Vector2 point) =>
            target.rect.Contains(point - target.anchoredPosition - parent.anchoredPosition);
    }
}
