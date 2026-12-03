
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Ulybograd.Core;
using UnityEngine.SceneManagement;
using DeloUlybki.UI.Components;

namespace Ulybograd.Features.MiniGames.Memory
{
    public class MemoryController : MonoBehaviour
    {
        [SerializeField] private GridLayoutGroup grid;
        [SerializeField] private Button cardPrefab;

        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text attemptsText;
        [SerializeField] private TMP_Text resultText;

        [SerializeField] private float closeDelay = 0.8f;

        private MemoryGame game;
        private Button[] buttons;

        [SerializeField] private Sprite[] itemSprites;
        [SerializeField] private Sprite cardBack;
        private Image[] cardIcons;
        private bool victoryHandled;

        private static readonly Color ClosedColor = BureauStyle.Mint;
        private static readonly Color OpenColor = BureauStyle.Cream;
        private static readonly Color MatchedColor = new Color32(168, 223, 191, 255);

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                ReturnToCity();
            }
#endif
        }

        public void ReturnToCity()
        {
            SceneManager.LoadScene(GameManager.Instance?.ReturningFromArchive == true ? "App" : "Main");
        }

        private void Start()
        {
            var canvas = grid.GetComponentInParent<Canvas>().transform;
            int children = canvas.childCount;
            var safe = new GameObject("SafeArea", typeof(RectTransform), typeof(ScreenSafeArea)).GetComponent<RectTransform>();
            safe.SetParent(canvas, false);
            ScreenSafeArea.Apply(safe, Screen.safeArea, new Vector2Int(Screen.width, Screen.height));
            for (int i = children - 1; i >= 0; i--)
            {
                Transform child = canvas.GetChild(i);
                if (child.name != "Background")
                {
                    child.SetParent(safe, false);
                    child.SetAsFirstSibling();
                }
            }
            NewGame();
        }

        public void NewGame()
        {
            StopAllCoroutines();

            game = new MemoryGame(6);
            victoryHandled = false;

            if (buttons == null)
            {
                CreateBoard();
            }

            resultText.text = "";

            Refresh();
        }

        private void CreateBoard()
        {
            buttons = new Button[game.CardCount];
            cardIcons = new Image[game.CardCount];

            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;

                Button button = Instantiate(
                    cardPrefab, grid.transform);

                button.transition =
                    Selectable.Transition.None;

                button.onClick.AddListener(
                    () => SelectCard(index));

                buttons[i] = button;
                button.name = "Card " + index;
                var icon = new GameObject("Item", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                icon.rectTransform.SetParent(button.transform, false);
                icon.rectTransform.anchorMin = new Vector2(.14f, .14f);
                icon.rectTransform.anchorMax = new Vector2(.86f, .86f);
                icon.rectTransform.offsetMin = icon.rectTransform.offsetMax = Vector2.zero;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                cardIcons[i] = icon;
            }
        }

        private void SelectCard(int index)
        {
            if (!game.TryOpen(index))
            {
                return;
            }

            Refresh();

            if (game.IsWon)
            {
                HandleVictory();
            }
            else if (game.IsWaiting)
            {
                StartCoroutine(CloseCards());
            }
        }

        // Закрытие несовпавших карточек
        private IEnumerator CloseCards()
        {
            yield return new WaitForSecondsRealtime(closeDelay);

            game.CloseUnmatched();

            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];

                TMP_Text text =
                    button.GetComponentInChildren<TMP_Text>();

                bool open = game.IsOpen(i);
                bool matched = game.IsMatched(i);

                Sprite sprite = open
                    ? itemSprites != null && game.GetCard(i) < itemSprites.Length ? itemSprites[game.GetCard(i)] : null
                    : cardBack;
                cardIcons[i].sprite = sprite;
                cardIcons[i].enabled = sprite != null;
                text.text = sprite != null ? "" : open ? (game.GetCard(i) + 1).ToString() : "?";
                text.color = BureauStyle.Ink;
                button.image.color = matched ? MatchedColor : open ? OpenColor : ClosedColor;

                button.interactable =
                    !open && !game.IsWaiting && !game.IsWon;
            }

            progressText.text =
                $"Пары  {game.FoundPairs}/{game.PairCount}";

            attemptsText.text = $"Попытки  {game.Attempts}";
        }

        private void HandleVictory()
        {
            if (victoryHandled)
            {
                return;
            }
            victoryHandled = true;
            resultText.text = "Все пары найдены!";

            GameManager manager = GameManager.Instance;

            if (manager == null)
            {
                return;
            }

            if (manager.TryRewardMiniGame())
            {
                resultText.text += "\n+20 монет, +10 XP";
            }
            else
            {
                resultText.text += "\nНет энергии";
            }
        }
    }
}
