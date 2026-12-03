using System;
using DeloUlybki.UI.Navigation;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DeloUlybki.UI.Screens
{
    /// <summary>
    /// Приветственные слайды после регистрации: что это за игра и что даёт улыбка.
    /// Листаются кнопкой "Дальше" или свайпом. Логики игры не знает:
    /// о завершении сообщает событием Completed (на него можно подписать бонус или аналитику).
    /// </summary>
    public class OnboardingScreenController : MonoBehaviour, IDragHandler, IEndDragHandler
    {
        // Ключ в PlayerPrefs: слайды уже показывали
        public const string DoneKey = "delo_ulybki.onboarding_done";

        [SerializeField] private ScreenNavigator navigator;
        [SerializeField] private string mainScreenId = "Main";
        [SerializeField] private GameObject[] slides;
        [SerializeField] private Image[] dots;
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text nextLabel;
        [SerializeField] private Button skipButton;
        [SerializeField] private Color activeDot = new Color(0.13f, 0.65f, 0.40f, 1f);
        [SerializeField] private Color inactiveDot = new Color(0.56f, 0.81f, 0.67f, 0.45f);

        // Минимальная длина свайпа в пикселях экрана
        private const float SwipeDistance = 60f;

        private int index;

        public static bool IsDone => PlayerPrefs.GetInt(DoneKey, 0) == 1;

        public event Action Completed;

        private void Awake()
        {
            if (nextButton != null) nextButton.onClick.AddListener(Next);
            if (skipButton != null) skipButton.onClick.AddListener(Finish);
        }

        private void OnEnable()
        {
            Show(0);
        }

        public void Next()
        {
            if (index < LastIndex) Show(index + 1);
            else Finish();
        }

        public void Previous()
        {
            if (index > 0) Show(index - 1);
        }

        private int LastIndex => slides == null ? 0 : Mathf.Max(0, slides.Length - 1);

        private void Show(int target)
        {
            index = Mathf.Clamp(target, 0, LastIndex);

            if (slides != null)
            {
                for (int i = 0; i < slides.Length; i++)
                {
                    if (slides[i] != null) slides[i].SetActive(i == index);
                }
            }

            if (dots != null)
            {
                for (int i = 0; i < dots.Length; i++)
                {
                    if (dots[i] != null) dots[i].color = i == index ? activeDot : inactiveDot;
                }
            }

            if (nextLabel != null) nextLabel.text = index == LastIndex ? "Начать" : "Дальше";
            if (skipButton != null) skipButton.gameObject.SetActive(index != LastIndex);
        }

        private void Finish()
        {
            PlayerPrefs.SetInt(DoneKey, 1);
            PlayerPrefs.Save();

            Completed?.Invoke();
            if (navigator != null) navigator.Show(mainScreenId);
        }

        // Нужен, чтобы EventSystem начал перетаскивание; сама логика в OnEndDrag
        public void OnDrag(PointerEventData eventData) { }

        public void OnEndDrag(PointerEventData eventData)
        {
            float delta = eventData.position.x - eventData.pressPosition.x;
            // Свайпом можно листать, но завершает слайды только кнопка
            if (delta <= -SwipeDistance && index < LastIndex) Show(index + 1);
            else if (delta >= SwipeDistance) Previous();
        }
    }
}
