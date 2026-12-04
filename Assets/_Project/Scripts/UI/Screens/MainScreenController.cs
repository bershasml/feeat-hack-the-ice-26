using DeloUlybki.App;
using DeloUlybki.City;
using DeloUlybki.UI.Navigation;
using Ulybograd.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.UI.Screens
{
    public class MainScreenController : MonoBehaviour
    {
        [SerializeField] private AppBootstrap app;
        [SerializeField] private ScreenNavigator navigator;
        [SerializeField] private Button logoutButton;
        [SerializeField] private string welcomeScreenId = "Welcome";

        [SerializeField] private CityMapArtwork cityArtwork;

        private void Start()
        {
            if (GameManager.Instance != null && logoutButton != null)
            {
                gameObject.AddComponent<UIManager>().SetUp(cityArtwork, logoutButton, Logout, GetDisplayName);
                return;
            }

            if (logoutButton != null) logoutButton.onClick.AddListener(Logout);
        }

        private string GetDisplayName()
        {
            string account = app?.Auth?.CurrentEmail;
            if (account == "demo@sber.ru")
            {
                return "детектив";
            }
            int separator = account?.IndexOf('@') ?? -1;
            return separator > 0 ? account.Substring(0, separator) : "детектив";
        }

        private void Logout()
        {
            app?.Auth?.Logout();
            navigator?.Show(welcomeScreenId);
        }
    }
}
