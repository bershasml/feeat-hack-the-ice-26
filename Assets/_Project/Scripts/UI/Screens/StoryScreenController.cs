using DeloUlybki.UI.Navigation;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.UI.Screens
{
    /// <summary>
    /// Вводный экран истории (оплата улыбкой): кнопка «дальше» и «позже».
    /// Позволяет переиспользовать один контроллер для нескольких слайдов.
    /// </summary>
    public class StoryScreenController : MonoBehaviour
    {
        [SerializeField] private ScreenNavigator navigator;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button skipButton;
        [SerializeField] private Button backButton;
        [SerializeField] private string nextScreenId = "";
        [SerializeField] private string skipScreenId = "Register";
        [SerializeField] private string backScreenId = "Welcome";

        private void Awake()
        {
            if (nextButton != null) nextButton.onClick.AddListener(GoNext);
            if (skipButton != null) skipButton.onClick.AddListener(Skip);
            if (backButton != null) backButton.onClick.AddListener(GoBack);
        }

        private void OnDestroy()
        {
            if (nextButton != null) nextButton.onClick.RemoveListener(GoNext);
            if (skipButton != null) skipButton.onClick.RemoveListener(Skip);
            if (backButton != null) backButton.onClick.RemoveListener(GoBack);
        }

        private void GoNext()
        {
            if (!string.IsNullOrEmpty(nextScreenId)) navigator?.Show(nextScreenId);
        }

        private void Skip()
        {
            if (!string.IsNullOrEmpty(skipScreenId)) navigator?.Show(skipScreenId);
        }

        private void GoBack()
        {
            if (!string.IsNullOrEmpty(backScreenId)) navigator?.Show(backScreenId);
        }
    }
}
