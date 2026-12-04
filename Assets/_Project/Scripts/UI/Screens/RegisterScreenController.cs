using DeloUlybki.App;
using DeloUlybki.UI.Components;
using DeloUlybki.UI.Navigation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.UI.Screens
{
    /// <summary>
    /// Регистрация через Sber ID: имя и телефон. После проверки открывается
    /// экран подтверждения по СМС, а профиль создаётся уже там.
    /// </summary>
    public class RegisterScreenController : MonoBehaviour
    {
        internal const string PendingPhoneKey = "delo_ulybki.auth.pending_phone";
        internal const string PendingNameKey = "delo_ulybki.auth.pending_name";

        [Header("Dependencies")]
        [SerializeField] private AppBootstrap app;
        [SerializeField] private ScreenNavigator navigator;

        [Header("Fields")]
        [SerializeField] private TMP_InputField nameInput;
        [SerializeField] private TMP_InputField phoneInput;

        [Header("Buttons")]
        [SerializeField] private Button submitButton;
        [SerializeField] private Button backButton;
        [SerializeField] private Button sberButton;
        [SerializeField] private Button createButton;
        [SerializeField] private TMP_Text feedbackText;

        [Header("Navigation")]
        [SerializeField] private string confirmScreenId = "Confirm";
        [SerializeField] private string welcomeScreenId = "Welcome";
        [SerializeField] private string mainScreenId = "Main";

        private void Awake()
        {
            if (submitButton != null) submitButton.onClick.AddListener(Submit);
            if (backButton != null) backButton.onClick.AddListener(GoBack);
            if (sberButton != null) sberButton.onClick.AddListener(UseSberId);
            if (createButton != null)
            {
                createButton.onClick.AddListener(CreateSberId);
                if (navigator != null && navigator.HasScreen(ScreenIds.Login))
                {
                    var emailLink = Instantiate(createButton, createButton.transform.parent);
                    emailLink.name = "EmailLogin";
                    ((RectTransform)emailLink.transform).anchoredPosition += Vector2.down * 42f;
                    emailLink.GetComponentInChildren<TMP_Text>().text = "Вход по почте";
                    emailLink.onClick = new Button.ButtonClickedEvent();
                    emailLink.onClick.AddListener(() => navigator.Show(ScreenIds.Login));
                }
            }
        }

        private void OnDestroy()
        {
            if (submitButton != null) submitButton.onClick.RemoveListener(Submit);
            if (backButton != null) backButton.onClick.RemoveListener(GoBack);
            if (sberButton != null) sberButton.onClick.RemoveListener(UseSberId);
            if (createButton != null) createButton.onClick.RemoveListener(CreateSberId);
        }

        private void OnEnable()
        {
            SetFeedback(string.Empty);
            if (nameInput != null) nameInput.SetTextWithoutNotify(PlayerPrefs.GetString(PendingNameKey, string.Empty));
            if (phoneInput != null) phoneInput.SetTextWithoutNotify(PlayerPrefs.GetString(PendingPhoneKey, string.Empty));
        }

        private void Submit()
        {
            string name = (nameInput != null ? nameInput.text : string.Empty).Trim();
            string digits = Digits(phoneInput != null ? phoneInput.text : string.Empty);

            if (name.Length < 2)
            {
                SetFeedback("Напишите, как вас зовут.");
                nameInput?.ActivateInputField();
                return;
            }

            if (digits.Length != 11 || digits[1] != '9')
            {
                SetFeedback("Проверьте номер телефона.");
                phoneInput?.ActivateInputField();
                return;
            }

            PlayerPrefs.SetString(PendingNameKey, name);
            PlayerPrefs.SetString(PendingPhoneKey, digits);
            PlayerPrefs.Save();

            SetFeedback(string.Empty);
            navigator?.Show(confirmScreenId);
        }

        private void GoBack()
        {
            navigator?.Show(welcomeScreenId);
        }

        private void UseSberId()
        {
            if (app == null || app.Auth == null)
            {
                SetFeedback("Сервис входа недоступен. Попробуйте ещё раз.");
                return;
            }

            if (!app.Auth.Login("demo@sber.ru", "demo"))
            {
                SetFeedback("Не удалось войти по Sber ID.");
                return;
            }

            SetFeedback(string.Empty);
            navigator?.Show(mainScreenId);
        }

        private void CreateSberId()
        {
            SetFeedback("Заполните имя и телефон — и продолжим.");
            nameInput?.ActivateInputField();
        }

        private void SetFeedback(string message)
        {
            if (feedbackText != null) feedbackText.text = message;
        }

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
