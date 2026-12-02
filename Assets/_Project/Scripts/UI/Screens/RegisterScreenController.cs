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
        [SerializeField] private TMP_InputField nameInput;
        [SerializeField] private TMP_InputField phoneInput;
        [SerializeField] private TMP_InputField passwordInput;
        [SerializeField] private TMP_InputField repeatPasswordInput;
        [SerializeField] private Toggle agreeToggle;

        [Header("Buttons")]
        [SerializeField] private Button submitButton;
        [SerializeField] private Button backButton;
        [SerializeField] private Button loginLinkButton;
        [SerializeField] private TMP_Text feedbackText;

        [Header("Navigation")]
        [SerializeField] private string mainScreenId = "Main";
        [SerializeField] private string loginScreenId = "Login";
        [SerializeField] private string welcomeScreenId = "Welcome";
        [SerializeField] private int minPasswordLength = 6;

        private void Awake()
        {
            if (submitButton != null) submitButton.onClick.AddListener(Submit);
            if (backButton != null) backButton.onClick.AddListener(GoBack);
            if (loginLinkButton != null) loginLinkButton.onClick.AddListener(GoLogin);
        }

        private void OnDestroy()
        {
            if (submitButton != null) submitButton.onClick.RemoveListener(Submit);
            if (backButton != null) backButton.onClick.RemoveListener(GoBack);
            if (loginLinkButton != null) loginLinkButton.onClick.RemoveListener(GoLogin);
        }

        private void Submit()
        {
            if (app == null || app.Auth == null)
            {
                SetFeedback("Авторизация не инициализирована.");
                return;
            }

            string name = Text(nameInput).Trim();
            string phone = Digits(Text(phoneInput));

            if (name.Length == 0)
            {
                SetFeedback("Напиши, как к тебе обращаться.");
                return;
            }

            // Российский мобильный: 11 цифр, после +7 идёт 9
            if (phone.Length != 11 || phone[1] != '9')
            {
                SetFeedback("Проверь номер телефона.");
                return;
            }

            if (agreeToggle != null && !agreeToggle.isOn)
            {
                SetFeedback("Нужно согласиться с условиями использования.");
                return;
            }

            if (!app.Auth.Register(phone, name))
            {
                SetFeedback("Не удалось создать аккаунт.");
                return;
            }

            SetFeedback(string.Empty);
            navigator?.Show(mainScreenId);
        }

        private void GoBack()
        {
            navigator?.Show(welcomeScreenId);
        }

        private void GoLogin()
        {
            navigator?.Show(loginScreenId);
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