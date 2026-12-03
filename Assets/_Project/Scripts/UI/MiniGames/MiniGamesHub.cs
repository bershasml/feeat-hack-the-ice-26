using System;
using DeloMiniGames;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.UI.MiniGames
{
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

        private bool cityGame;
        public bool IsOpen => root != null && root.activeSelf;
        public RectTransform PanelRoot => (RectTransform)root.transform;
        public event Action<MiniGameResult> CityCompleted;
        public event Action CityCloseRequested;
        public event Action OnFreeClosed;

        public void PlayFree(MiniGameKind kind)
        {
            root.SetActive(true);
            StartGame(kind);
        }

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
                gamePanel.CloseRequested += HandleClose;
                gamePanel.Completed += OnCompleted;
            }
        }

        private void OnDestroy()
        {
            if (gamePanel == null) return;
            gamePanel.Closed -= ShowMenu;
            gamePanel.CloseRequested -= HandleClose;
            gamePanel.Completed -= OnCompleted;
        }

        public void Open()
        {
            if (root != null) root.SetActive(true);
            ShowMenu();
        }

        public void Close()
        {
            if (cityGame)
            {
                CityCloseRequested?.Invoke();
                return;
            }
            if (root != null)
            {
                root.SetActive(false);
            }
            OnFreeClosed?.Invoke();
        }

        public void BeginCityGame(MiniGameKind kind, string taskId, int variant, DateTime? day = null)
        {
            if (root == null || gamePanel == null) throw new InvalidOperationException("Mini-games panel is not assigned.");
            cityGame = true;
            root.SetActive(true);
            StartGame(kind, taskId, variant, day);
        }

        public void EndCityGame()
        {
            if (!cityGame) return;
            if (gamePanel != null)
            {
                gamePanel.Close();
                gamePanel.gameObject.SetActive(false);
            }
            if (root != null) root.SetActive(false);
            cityGame = false;
        }

        private void HandleClose()
        {
            if (cityGame) CityCloseRequested?.Invoke();
            else
            {
                gamePanel.Close();
                Close();
            }
        }

        private void ShowMenu()
        {
            if (cityGame) return;
            if (gamePanel != null) gamePanel.gameObject.SetActive(false);
            if (menuRoot != null) menuRoot.SetActive(true);
        }

        private void StartGame(MiniGameKind kind, string taskId = "", int variant = 0, DateTime? day = null)
        {
            if (menuRoot != null) menuRoot.SetActive(false);
            if (gamePanel == null) return;
            gamePanel.gameObject.SetActive(true);
            gamePanel.Open(kind, taskId, variant, day);
        }

        private void OnCompleted(MiniGameResult result)
        {
            if (cityGame) CityCompleted?.Invoke(result);
            else Debug.Log("Мини-игра пройдена: " + result.Kind + " / " + result.CaseId);
        }
    }
}
