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
        [SerializeField] private TMP_Text feedbackText;

        private void Awake()
        {
            if (signInButton != null) signInButton.onClick.AddListener(SignIn);
            if (createButton != null) createButton.onClick.AddListener(Create);
        }

        private void OnDestroy()
        {
            if (signInButton != null) signInButton.onClick.RemoveListener(SignIn);
            if (createButton != null) createButton.onClick.RemoveListener(Create);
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

        private void SetFeedback(string message)
        {
            if (feedbackText != null) feedbackText.text = message;
        }
    }
}
