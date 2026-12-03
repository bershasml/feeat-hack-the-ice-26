using DeloUlybki.App;
using DeloUlybki.UI.Navigation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.UI.Screens
{
    public class RegisterScreenController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private AppBootstrap app;
        [SerializeField] private ScreenNavigator navigator;

        [Header("Fields")]
        [SerializeField] private TMP_InputField phoneInput;
        [SerializeField] private TMP_InputField passwordInput;
        [SerializeField] private Button passwordEyeButton;
        [SerializeField] private Image passwordEyeImage;
        [SerializeField] private Sprite eyeOpenSprite;
        [SerializeField] private Sprite eyeClosedSprite;

        [Header("Buttons")]
        [SerializeField] private Button submitButton;
        [SerializeField] private Button backButton;
        [SerializeField] private Button biometricButton;
        [SerializeField] private TMP_Text feedbackText;

        [Header("Navigation")]
        [SerializeField] private string mainScreenId = "Main";
        [SerializeField] private string loginScreenId = "Login";
        [SerializeField] private string welcomeScreenId = "Welcome";

        private bool passwordVisible;

        private void Awake()
        {
            if (submitButton != null) submitButton.onClick.AddListener(Submit);
            if (backButton != null) backButton.onClick.AddListener(GoBack);
            if (biometricButton != null) biometricButton.onClick.AddListener(UseBiometrics);
            if (passwordEyeButton != null) passwordEyeButton.onClick.AddListener(TogglePassword);

            ApplyPasswordVisibility();
        }

        private void OnDestroy()
        {
            if (submitButton != null) submitButton.onClick.RemoveListener(Submit);
            if (backButton != null) backButton.onClick.RemoveListener(GoBack);
            if (biometricButton != null) biometricButton.onClick.RemoveListener(UseBiometrics);
            if (passwordEyeButton != null) passwordEyeButton.onClick.RemoveListener(TogglePassword);
        }

        private void Submit()
        {
            if (app == null || app.Auth == null)
            {
                SetFeedback("Авторизация не инициализирована.");
                return;
            }

            string phone = Digits(Text(phoneInput));

            // Российский мобильный: 11 цифр, после +7 идёт 9.
            if (phone.Length != 11 || phone[1] != '9')
            {
                SetFeedback("Проверь номер телефона.");
                return;
            }

            string password = Text(passwordInput);
            if (password.Length < 6)
            {
                SetFeedback("Пароль должен быть не короче 6 символов.");
                return;
            }

            if (!app.Auth.Register(phone, password))
            {
                SetFeedback("Не удалось создать аккаунт.");
                return;
            }

            SetFeedback(string.Empty);
            navigator?.Show(mainScreenId);
        }

        private void TogglePassword()
        {
            passwordVisible = !passwordVisible;
            ApplyPasswordVisibility();
        }

        private void ApplyPasswordVisibility()
        {
            if (passwordInput != null)
            {
                passwordInput.contentType = passwordVisible
                    ? TMP_InputField.ContentType.Standard
                    : TMP_InputField.ContentType.Password;
                passwordInput.ForceLabelUpdate();
            }

            if (passwordEyeImage != null)
            {
                Sprite sprite = passwordVisible ? eyeOpenSprite : eyeClosedSprite;
                if (sprite != null)
                {
                    passwordEyeImage.sprite = sprite;
                }
            }
        }

        private void UseBiometrics()
        {
            if (app == null || app.Auth == null)
            {
                SetFeedback("Авторизация не инициализирована.");
                return;
            }

            if (!app.Auth.LoginWithBiometrics())
            {
                SetFeedback("Биометрия пока недоступна.");
                return;
            }

            SetFeedback(string.Empty);
            navigator?.Show(mainScreenId);
        }

        private void GoBack()
        {
            navigator?.Show(welcomeScreenId);
        }

        private void SetFeedback(string message)
        {
            if (feedbackText != null) feedbackText.text = message;
        }

        private static string Text(TMP_InputField field)
        {
            return field != null ? field.text : string.Empty;
        }

        // Оставляем только цифры: "+7 (999) 123-45-67" -> "79991234567"
        private static string Digits(string value)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in value ?? string.Empty)
            {
                if (char.IsDigit(c)) sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
