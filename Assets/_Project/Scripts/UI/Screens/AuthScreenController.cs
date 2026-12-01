using DeloUlybki.App;
using DeloUlybki.UI.Navigation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.UI.Screens
{
    public class AuthScreenController : MonoBehaviour
    {
        public enum Mode
        {
            Login = 0,
            Register = 1,
        }

        [Header("Dependencies")]
        [SerializeField] private AppBootstrap app;
        [SerializeField] private ScreenNavigator navigator;

        [Header("Mode")]
        [SerializeField] private Mode mode = Mode.Register;
        [SerializeField] private string mainScreenId = "Main";
        [SerializeField] private string loginScreenId = "Login";
        [SerializeField] private string registerScreenId = "Register";
        [SerializeField] private string welcomeScreenId = "Welcome";

        [Header("UI")]
        [SerializeField] private TMP_InputField emailInput;
        [SerializeField] private TMP_InputField passwordInput;
        [SerializeField] private Button submitButton;
        [SerializeField] private Button backButton;
        [SerializeField] private Button secondaryButton;
        [SerializeField] private TMP_Text feedbackText;

        private void Awake()
        {
            if (submitButton != null)
            {
                submitButton.onClick.AddListener(Submit);
            }

            if (backButton != null)
            {
                backButton.onClick.AddListener(GoBack);
            }

            if (secondaryButton != null)
            {
                secondaryButton.onClick.AddListener(OpenSecondary);
            }
        }

        private void OnDestroy()
        {
            if (submitButton != null)
            {
                submitButton.onClick.RemoveListener(Submit);
            }

            if (backButton != null)
            {
                backButton.onClick.RemoveListener(GoBack);
            }

            if (secondaryButton != null)
            {
                secondaryButton.onClick.RemoveListener(OpenSecondary);
            }
        }

        private void Submit()
        {
            if (app == null || app.Auth == null)
            {
                SetFeedback("Auth service is not initialized.");
                return;
            }

            string email = emailInput != null ? emailInput.text : string.Empty;
            string password = passwordInput != null ? passwordInput.text : string.Empty;

            bool ok = mode == Mode.Register
                ? app.Auth.Register(email, password)
                : app.Auth.Login(email, password);

            if (!ok)
            {
                SetFeedback("Введите email и пароль.");
                return;
            }

            SetFeedback(string.Empty);
            navigator?.Show(mainScreenId);
        }

        private void GoBack()
        {
            navigator?.Show(welcomeScreenId);
        }

        private void OpenSecondary()
        {
            if (mode == Mode.Register)
            {
                navigator?.Show(loginScreenId);
                return;
            }

            navigator?.Show(registerScreenId);
        }

        private void SetFeedback(string message)
        {
            if (feedbackText != null)
            {
                feedbackText.text = message;
            }
        }
    }
}
