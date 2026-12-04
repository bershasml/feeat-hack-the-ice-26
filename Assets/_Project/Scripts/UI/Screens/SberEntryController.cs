using DeloUlybki.App;
using DeloUlybki.UI.Navigation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.UI.Screens
{
    /// <summary>
    /// Экран «Войти по Сбер ID» (демоверсия): вход сразу открывает главную,
    /// «Создать Сбер ID» — форму с именем и телефоном.
    /// </summary>
    public class SberEntryController : MonoBehaviour
    {
        [SerializeField] private AppBootstrap app;
        [SerializeField] private ScreenNavigator navigator;
        [SerializeField] private Button signInButton;
        [SerializeField] private Button createButton;
        [SerializeField] private Button emailButton;
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text feedbackText;

        private void Awake()
        {
            Wire(signInButton, SignIn, true);
            Wire(createButton, Create, true);
            Wire(emailButton, OpenEmail, true);
            Wire(backButton, GoBack, true);
        }

        private void OnDestroy()
        {
            Wire(signInButton, SignIn, false);
            Wire(createButton, Create, false);
            Wire(emailButton, OpenEmail, false);
            Wire(backButton, GoBack, false);
        }

        private void OnEnable()
        {
            SetFeedback(string.Empty);
        }

        private void SignIn()
        {
            // Настоящего подключения к Сбер ID нет: это локальный демовход
            if (app == null || app.Auth == null || !app.Auth.Login("demo@sber.ru", "demo"))
            {
                SetFeedback("Не удалось войти. Попробуйте ещё раз.");
                return;
            }

            navigator?.Show(ScreenIds.Main);
        }

        private void Create()
        {
            navigator?.Show(ScreenIds.Register);
        }

        private void OpenEmail() => navigator?.Show(ScreenIds.EmailLogin);
        private void GoBack() => navigator?.Show(ScreenIds.HowItWorks);

        private static void Wire(Button button, UnityEngine.Events.UnityAction action, bool attach)
        {
            if (button == null)
            {
                return;
            }
            if (attach)
            {
                button.onClick.AddListener(action);
            }
            else
            {
                button.onClick.RemoveListener(action);
            }
        }

        private void SetFeedback(string message)
        {
            if (feedbackText != null) feedbackText.text = message;
        }
    }
}
