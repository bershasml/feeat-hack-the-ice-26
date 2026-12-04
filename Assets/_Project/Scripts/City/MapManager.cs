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
            public bool FixedBadge;
            public Image BadgeImage;
            public TMP_Text StateText;
        }

        // Размер таблички здания (в единицах мира) и границы масштаба таблички при зуме карты
        private static readonly Vector2 MarkerSize = new Vector2(134, 36);
        private static readonly Color Orange = new Color32(0xF0, 0x95, 0x3A, 255);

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

                if (artwork.bakedLabels)
                {
                    // Названия уже есть на арте: оставляем только компактный значок состояния.
                    view.FixedBadge = art.bakedBadgeSize > 0;
                    view.Marker.sizeDelta = Vector2.one * (view.FixedBadge ? art.bakedBadgeSize : 26);
                    view.Badge = CityUiKit.Rect("QuestState", view.Marker);
                    CityUiKit.Stretch(view.Badge);
                    view.BadgeImage = CityUiKit.Image(view.Badge, Orange, CityIcons.Circle);
                    view.StateText = kit.Text(view.Badge, "!", view.FixedBadge ? 42 : 14, true, view.FixedBadge ? kit.Ink : Color.white);
                    continue;
                }

                view.Marker.sizeDelta = MarkerSize;

                // Белая «табличка» с названием
                kit.Box(view.Marker, Color.white, true);

                // Цветной круг со значком слева
                var glyph = CityUiKit.Rect("Glyph", view.Marker);
                glyph.anchorMin = glyph.anchorMax = new Vector2(0, .5f);
                glyph.pivot = new Vector2(0, .5f);
                glyph.anchoredPosition = new Vector2(4, 0);
                glyph.sizeDelta = new Vector2(28, 28);
                CityUiKit.Image(glyph, CityIcons.TintOf(view.Info.Id), CityIcons.Circle);
                CityUiKit.SpriteIcon(glyph, CityIcons.Get(CityIcons.GlyphOf(view.Info.Id)), 6f);

                // Название справа от круга
                var nameText = kit.Text(view.Marker, view.Info.Name, 13, true, null, TextAlignmentOptions.Left);
                nameText.rectTransform.offsetMin = new Vector2(38, 0);

                // Значок состояния в правом верхнем углу: «!» — есть задание, галочка — выполнено
                view.Badge = CityUiKit.Rect("QuestState", view.Marker);
                view.Badge.anchoredPosition = new Vector2(MarkerSize.x * .5f - 6, MarkerSize.y * .5f);
                view.Badge.sizeDelta = new Vector2(22, 22);
                view.BadgeImage = CityUiKit.Image(view.Badge, Orange, CityIcons.Circle);
                view.StateText = kit.Text(view.Badge, "!", 14, true, Color.white);
            }

            cameraController = gameObject.AddComponent<CameraController>();
            cameraController.SetUp(viewport, world);
            cameraController.SetView(cameraController.Overview());
            cameraController.Tapped += OnTap;
        }

        public Vector2 PositionOf(CityLocation location) =>
            buildings.Find(view => view.Info.Id == location).Target.anchoredPosition;

        public void Refresh(QuestSystem quests)
        {
            foreach (BuildingView view in buildings)
            {
                bool done = quests.IsDone(view.Info.Id);
                // Выполнено — зелёный круг с галочкой, иначе оранжевый с «!»
                view.BadgeImage.sprite = done && !view.FixedBadge ? CityIcons.Get("hud_check") : CityIcons.Circle;
                view.BadgeImage.color = done ? CityIcons.TintOf(CityLocation.Bureau) : Orange;
                view.StateText.text = done ? (view.FixedBadge ? "✓" : "") : "!";
            }
        }

        private void Update()
        {
            float time = Time.unscaledTime;
            // Таблички держат примерно постоянный размер на экране при зуме карты
            float scale = Mathf.Clamp(1f / Mathf.Max(.01f, cameraController.Current.Zoom), .8f, 1.4f);
            for (int i = 0; i < buildings.Count; i++)
            {
                BuildingView view = buildings[i];
                float bob = reduceMotion || view.FixedBadge ? 0f : Mathf.Sin(time * 2.4f + i * .8f) * 3f;
                view.Marker.anchoredPosition = view.Target.anchoredPosition + view.MarkerOffset + Vector2.up * bob;
                view.Marker.localScale = view.FixedBadge ? Vector3.one : new Vector3(scale, scale, 1f);
            }
        }

        private void OnTap(Vector2 point)
        {
            for (int i = buildings.Count - 1; i >= 0; i--)
            {
                BuildingView view = buildings[i];
                if (HitMarker(view, point))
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

        // Попадание по табличке с учётом её масштаба (и по значку состояния в углу)
        private static bool HitMarker(BuildingView view, Vector2 point)
        {
            float scale = Mathf.Max(.01f, view.Marker.localScale.x);
            Vector2 local = (point - view.Marker.anchoredPosition) / scale;
            return view.Marker.rect.Contains(local) || view.Badge.rect.Contains(local - view.Badge.anchoredPosition);
        }

        private static bool Contains(RectTransform target, Vector2 point) =>
            target.rect.Contains(point - target.anchoredPosition);

    }
}
