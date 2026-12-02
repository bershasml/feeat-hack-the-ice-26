using DeloUlybki.UI.Navigation;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.UI.Components
{
    /// <summary>
    /// Нижняя навигация: кнопка вкладки открывает экран с нужным id.
    /// Если такого экрана ещё нет, просто пишет в лог.
    /// </summary>
    public class BottomNavBar : MonoBehaviour
    {
        [SerializeField] private ScreenNavigator navigator;
        [SerializeField] private Button[] tabButtons;
        [SerializeField] private string[] screenIds;

        private void Awake()
        {
            for (int i = 0; i < tabButtons.Length && i < screenIds.Length; i++)
            {
                string id = screenIds[i];
                if (tabButtons[i] != null)
                    tabButtons[i].onClick.AddListener(() => OnTab(id));
            }
        }

        private void OnTab(string id)
        {
            if (navigator != null && navigator.HasScreen(id)) navigator.Show(id);
            else Debug.Log("Вкладка пока не готова: " + id);
        }
    }
}