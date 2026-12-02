using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeloUlybki.UI.Navigation
{
    public class ScreenNavigator : MonoBehaviour
    {
        [Serializable]
        public class ScreenEntry
        {
            public string id;
            public GameObject root;
        }

        [SerializeField] private List<ScreenEntry> screens = new List<ScreenEntry>();
        [SerializeField] private string initialScreenId;

        public string CurrentScreenId { get; private set; }

        private void Awake()
        {
            if (!string.IsNullOrWhiteSpace(initialScreenId))
            {
                Show(initialScreenId);
            }
        }

        public void Show(string screenId)
        {
            if (string.IsNullOrWhiteSpace(screenId))
            {
                Debug.LogWarning("ScreenNavigator.Show called with empty screenId.");
                return;
            }

            bool found = false;
            for (int i = 0; i < screens.Count; i++)
            {
                ScreenEntry entry = screens[i];
                if (entry == null || entry.root == null)
                {
                    continue;
                }

                bool isTarget = string.Equals(entry.id, screenId, StringComparison.Ordinal);
                entry.root.SetActive(isTarget);
                if (isTarget)
                {
                    found = true;
                }
            }

            if (!found)
            {
                Debug.LogWarning($"ScreenNavigator: screen '{screenId}' not found.");
                return;
            }

            CurrentScreenId = screenId;
        }

        public bool HasScreen(string screenId)
        {
            for (int i = 0; i < screens.Count; i++)
            {
                ScreenEntry entry = screens[i];
                if (entry != null && string.Equals(entry.id, screenId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
