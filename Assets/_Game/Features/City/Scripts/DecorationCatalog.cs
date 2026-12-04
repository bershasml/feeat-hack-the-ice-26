using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ulybograd.Features.City
{
    [Serializable]
    public sealed class DecorationItem
    {
        [SerializeField] private string id;
        [SerializeField] private string title;
        [SerializeField, Min(1)] private int price;
        [SerializeField] private Sprite icon;
        [SerializeField, Tooltip("Центр предмета на иллюстрации от 0 до 1, отсчёт снизу слева")]
        private Vector2 cabinetPosition;
        [SerializeField, Tooltip("Ширина и высота в долях полной иллюстрации")]
        private Vector2 cabinetSize = new Vector2(.18f, .12f);

        public string Id => id;
        public string Title => title;
        public int Price => price;
        public Sprite Icon => icon;
        public Vector2 CabinetPosition => cabinetPosition;
        public Vector2 CabinetSize => cabinetSize;
    }

    [CreateAssetMenu(menuName = "Дело улыбки/Каталог кабинета")]
    public sealed class DecorationCatalog : ScriptableObject
    {
        [SerializeField] private DecorationItem[] items = Array.Empty<DecorationItem>();

        public IReadOnlyList<DecorationItem> Items => items;
    }
}
