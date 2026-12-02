using DeloUlybki.UI.Navigation;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.UI.Screens
{
    public class WelcomeScreenController : MonoBehaviour
    {
        [SerializeField] private ScreenNavigator navigator;
        [SerializeField] private Button loginButton;
        [SerializeField] private Button registerButton;
        [SerializeField] private Button skipButton;
        [SerializeField] private string loginScreenId = "Login";
        [SerializeField] private string registerScreenId = "Register";
        [SerializeField] private string mainScreenId = "Main";

        private void Awake()
        {
            if (loginButton != null)
            {
                loginButton.onClick.AddListener(OpenLogin);
            }

            if (registerButton != null)
            {
                registerButton.onClick.AddListener(OpenRegister);
            }

            if (skipButton != null)
            {
                skipButton.onClick.AddListener(ContinueWithoutAccount);
            }
        }

        private void OnDestroy()
        {
            if (loginButton != null)
            {
                loginButton.onClick.RemoveListener(OpenLogin);
            }

            if (registerButton != null)
            {
                registerButton.onClick.RemoveListener(OpenRegister);
            }

            if (skipButton != null)
            {
                skipButton.onClick.RemoveListener(ContinueWithoutAccount);
            }
        }

        private void OpenLogin()
        {
            navigator?.Show(loginScreenId);
        }

        private void OpenRegister()
        {
            navigator?.Show(registerScreenId);
        }

        private void ContinueWithoutAccount()
        {
            navigator?.Show(mainScreenId);
        }
    }
}
