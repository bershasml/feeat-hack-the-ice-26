using DeloMiniGames;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.UI.MiniGames
{
    /// <summary>
    /// Меню мини-игр: кнопка "Головоломки" открывает меню из трёх игр,
    /// выбранная игра открывается в MiniGamesPanel. Вешается на MainPanel (он всегда активен).
    /// </summary>
    public class MiniGamesHub : MonoBehaviour
    {
        [SerializeField] private Button openButton;
        [SerializeField] private GameObject root;
        [SerializeField] private GameObject menuRoot;
        [SerializeField] private MiniGamesPanel gamePanel;
        [SerializeField] private Button hiddenButton;
        [SerializeField] private Button matchButton;
        [SerializeField] private Button wordButton;
        [SerializeField] private Button backButton;

        private void Awake()
        {
            if (openButton != null) openButton.onClick.AddListener(Open);
            if (backButton != null) backButton.onClick.AddListener(Close);
            if (hiddenButton != null) hiddenButton.onClick.AddListener(() => StartGame(MiniGameKind.HiddenObjects));
            if (matchButton != null) matchButton.onClick.AddListener(() => StartGame(MiniGameKind.Match3));
            if (wordButton != null) wordButton.onClick.AddListener(() => StartGame(MiniGameKind.Word));

            if (gamePanel != null)
            {
                gamePanel.Closed += ShowMenu;
                gamePanel.Completed += OnCompleted;
            }
        }

        public void Open()
        {
            if (root != null) root.SetActive(true);
            ShowMenu();
        }

        public void Close()
        {
            if (root != null) root.SetActive(false);
        }

        private void ShowMenu()
        {
            if (gamePanel != null) gamePanel.gameObject.SetActive(false);
            if (menuRoot != null) menuRoot.SetActive(true);
        }

        private void StartGame(MiniGameKind kind)
        {
            if (menuRoot != null) menuRoot.SetActive(false);
            if (gamePanel == null) return;

            gamePanel.gameObject.SetActive(true);
            gamePanel.Open(kind);
        }

        private void OnCompleted(MiniGameResult result)
        {
            // TODO: начисление награды и закрытие задания, подключим к логике напарника
            Debug.Log("Мини-игра пройдена: " + result.Kind + " / " + result.CaseId);
        }
    }
}