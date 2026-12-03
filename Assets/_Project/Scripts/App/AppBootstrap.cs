using DeloUlybki.Auth;
using DeloUlybki.UI.Navigation;
using UnityEngine;

namespace DeloUlybki.App
{
    public class AppBootstrap : MonoBehaviour
    {
        [SerializeField] private ScreenNavigator navigator;
        [SerializeField] private string welcomeScreenId = "Welcome";
        [SerializeField] private string mainScreenId = "Main";

        public IAuthService Auth { get; private set; }

        private void Awake()
        {
            Auth = new LocalAuthStub();
        }

        private void Start()
        {
            if (navigator == null)
            {
                Debug.LogError("AppBootstrap: ScreenNavigator is not assigned.");
                return;
            }

            if ((Auth.IsAuthenticated || Ulybograd.Core.GameManager.Instance?.ReturningFromArchive == true) && navigator.HasScreen(mainScreenId))
            {
                navigator.Show(mainScreenId);
                return;
            }

            navigator.Show(welcomeScreenId);
        }
    }
}
