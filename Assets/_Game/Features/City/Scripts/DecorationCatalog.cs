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
        [SerializeField] private Vector2 cabinetPosition;

        public string Id => id;
        public string Title => title;
        public int Price => price;
        public Sprite Icon => icon;
        public Vector2 CabinetPosition => cabinetPosition;
    }

    [CreateAssetMenu(menuName = "Дело улыбки/Каталог кабинета")]
    public sealed class DecorationCatalog : ScriptableObject
    {
        [SerializeField] private DecorationItem[] items = Array.Empty<DecorationItem>();

        public IReadOnlyList<DecorationItem> Items => items;
    }
}
