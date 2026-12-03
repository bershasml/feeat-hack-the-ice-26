using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Ulybograd.Features.Case;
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
            public RectTransform Resident;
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
                string portrait = CityPeople.Portrait(view.Info.Id);
                if (portrait != null)
                {
                    view.Resident = CityUiKit.Rect("Resident", view.Marker);
                    view.Resident.sizeDelta = new Vector2(36, 36);
                    view.Resident.anchoredPosition = artwork.bakedLabels ? new Vector2(-27, -11) : new Vector2(0, -33);
                    CityUiKit.Image(view.Resident, Color.white, CityIcons.Circle);
                    CityUiKit.SpriteIcon(view.Resident, CityIcons.Art(portrait), 2);
                }

                if (artwork.bakedLabels)
                {
                    // Названия уже есть на арте: оставляем только компактный значок состояния.
                    view.Marker.sizeDelta = new Vector2(26, 26);
                    view.Badge = CityUiKit.Rect("QuestState", view.Marker);
                    CityUiKit.Stretch(view.Badge);
                    view.BadgeImage = CityUiKit.Image(view.Badge, Orange, CityIcons.Circle);
                    view.StateText = kit.Text(view.Badge, "!", 14, true, Color.white);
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

        public void Refresh(QuestSystem quests, BureauCaseService firstCase)
        {
            foreach (BuildingView view in buildings)
            {
                bool done;
                bool active;
                switch (view.Info.Id)
                {
                    case CityLocation.Bureau:
                        done = firstCase.Stage == CaseStage.Completed;
                        active = !done;
                        break;
                    case CityLocation.Cafe:
                        done = firstCase.MissionsCompleted >= 1;
                        active = firstCase.Stage == CaseStage.Intro || firstCase.Stage == CaseStage.FirstMission;
                        break;
                    case CityLocation.Shop:
                        done = firstCase.OwnsItem(BureauCaseService.PartnerItem.Id);
                        active = !done && firstCase.PartnerProgress >= BureauCaseService.PartnerTarget;
                        break;
                    case CityLocation.EcoPark:
                        done = firstCase.MissionsCompleted >= 2;
                        active = firstCase.Stage == CaseStage.SecondMission;
                        break;
                    default:
                        done = quests.IsDone(view.Info.Id);
                        active = !done;
                        break;
                }
                view.Badge.gameObject.SetActive(done || active);
                view.BadgeImage.sprite = done ? CityIcons.Get("hud_check") : CityIcons.Circle;
                view.BadgeImage.color = done ? CityIcons.TintOf(CityLocation.Bureau) : Orange;
                view.StateText.text = done ? "" : "!";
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
                float bob = reduceMotion ? 0f : Mathf.Sin(time * 2.4f + i * .8f) * 3f;
                view.Marker.anchoredPosition = view.Target.anchoredPosition + view.MarkerOffset + Vector2.up * bob;
                view.Marker.localScale = new Vector3(scale, scale, 1f);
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
            return view.Marker.rect.Contains(local) ||
                (view.Badge.gameObject.activeSelf && view.Badge.rect.Contains(local - view.Badge.anchoredPosition)) ||
                (view.Resident != null && view.Resident.rect.Contains(local - view.Resident.anchoredPosition));
        }

        private static bool Contains(RectTransform target, Vector2 point) =>
            target.rect.Contains(point - target.anchoredPosition);

    }

    internal static class CityPeople
    {
        public static string Portrait(CityLocation location) => location switch
        {
            CityLocation.Bureau => "avatar_detective",
            CityLocation.Cafe => "char_4",
            CityLocation.Shop => "char_5",
            CityLocation.EcoPark => "char_6",
            _ => null
        };

        public static string Role(CityLocation location) => location switch
        {
            CityLocation.Bureau => "Детектив",
            CityLocation.Cafe => "Бариста",
            CityLocation.Shop => "Продавец",
            CityLocation.EcoPark => "Смотритель",
            _ => ""
        };
    }
}
