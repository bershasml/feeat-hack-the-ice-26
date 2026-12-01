using DeloUlybki.App;
using DeloUlybki.UI.Navigation;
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

        private void Awake()
        {
            if (logoutButton != null)
            {
                logoutButton.onClick.AddListener(Logout);
            }
        }

        private void OnDestroy()
        {
            if (logoutButton != null)
            {
                logoutButton.onClick.RemoveListener(Logout);
            }
        }

        private void Logout()
        {
            app?.Auth?.Logout();
            navigator?.Show(welcomeScreenId);
        }
    }
}
