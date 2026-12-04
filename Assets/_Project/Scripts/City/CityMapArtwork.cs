using System;
using UnityEngine;

namespace DeloUlybki.City
{
    [CreateAssetMenu(menuName = "Дело улыбки/Карта Улыбограда", fileName = "CityMapArtwork")]
    public sealed class CityMapArtwork : ScriptableObject
    {
        [Serializable]
        public sealed class Building
        {
            public CityLocation location;
            [Tooltip("Координаты центра зоны на карте. Начало в нижнем левом углу.")]
            public Vector2 position = new Vector2(.5f, .5f);
            public Vector2 size = new Vector2(135, 95);
            public Vector2 markerOffset = new Vector2(0, 60);
            [Min(0)] public float bakedBadgeSize;
            public Sprite sprite;
            public Sprite floatingIcon;
            public bool showName = true;
        }

        public Sprite city;
        public Vector2 size = new Vector2(820, 1080);
        [Tooltip("Названия зданий уже нарисованы на фоне — код рисует только значки состояния.")]
        public bool bakedLabels;
        public Building[] buildings = Array.Empty<Building>();
        public Sprite settingsIcon;
        public Sprite achievementIcon;
        public Sprite questBadge;
        public Sprite completeBadge;

        internal Building GetBuilding(CityLocation id)
        {
            Building entry = Array.Find(buildings ?? Array.Empty<Building>(), item => item != null && item.location == id);
            if (entry != null) return entry;
            Vector2[] positions =
            {
                new Vector2(.50f, .51f), new Vector2(.70f, .64f), new Vector2(.30f, .61f),
                new Vector2(.63f, .37f), new Vector2(.31f, .38f)
            };
            return new Building { location = id, position = positions[(int)id], markerOffset = new Vector2(0, 33) };
        }
    }
}
