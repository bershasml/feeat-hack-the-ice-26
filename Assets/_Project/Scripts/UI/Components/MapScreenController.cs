using System;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.UI.Screens
{
    public static class MapBuildingIds
    {
        public const string Bureau = "bureau";
        public const string Cafe = "cafe";
        public const string Shop = "shop";
        public const string Academy = "academy";
        public const string EcoPark = "ecopark";
    }

    /// <summary>
    /// Экран карты. Сам ничего не запускает, только сообщает, какое здание нажали.
    /// Подписывается внешний код (мини-игры, логика).
    /// </summary>
    public class MapScreenController : MonoBehaviour
    {
        [Serializable]
        public class Building
        {
            public string id;
            public Button button;
        }

        [SerializeField] private Building[] buildings;

        public event Action<string> BuildingSelected;

        private void Awake()
        {
            foreach (Building b in buildings)
            {
                if (b == null || b.button == null) continue;
                string id = b.id;
                b.button.onClick.AddListener(() => BuildingSelected?.Invoke(id));
            }
        }
    }
}