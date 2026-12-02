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
                gameObject.AddComponent<UIManager>().SetUp(cityArtwork, logoutButton, Logout);
                return;
            }

            if (logoutButton != null) logoutButton.onClick.AddListener(Logout);
        }

        private void Logout()
        {
            app?.Auth?.Logout();
            navigator?.Show(welcomeScreenId);
        }
    }
}
