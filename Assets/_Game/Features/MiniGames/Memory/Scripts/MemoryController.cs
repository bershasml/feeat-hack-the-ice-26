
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
        private bool[] openFaces, matchedFaces;
        private Coroutine[] cardAnimations;
        private Image victoryLupik;
        private GameObject rulesOverlay;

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
            CreateVictoryPortrait();
            NewGame();
            rulesOverlay = PuzzleRules.Show(safe, resultText.font, cardPrefab.image.sprite, "Memory", "Архив улик",
                "Открой две карточки. Одинаковые предметы остаются на поле. Найди все шесть пар.");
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
            resultText.rectTransform.localScale = Vector3.one;
            victoryLupik.gameObject.SetActive(false);
            PuzzleFeedback.For(this).Stop();
            Refresh(false);
        }

        private void CreateBoard()
        {
            buttons = new Button[game.CardCount];
            cardIcons = new Image[game.CardCount];
            openFaces = new bool[game.CardCount];
            matchedFaces = new bool[game.CardCount];
            cardAnimations = new Coroutine[game.CardCount];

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
            int previousPairs = game.FoundPairs;
            if ((rulesOverlay != null && rulesOverlay.activeSelf) || !game.TryOpen(index))
            {
                return;
            }

            Refresh(true);
            bool found = game.FoundPairs > previousPairs;
            PuzzleFeedback.For(this).Play(game.IsWon ? 4 : found ? 2 : 0);
            if (found)
            {
                PuzzleFeedback.Buzz();
            }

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

            Refresh(true);
        }

        private void Refresh(bool animate)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                bool open = game.IsOpen(i);
                bool matched = game.IsMatched(i);
                buttons[i].interactable = !open && !game.IsWaiting && !game.IsWon;
                bool flip = openFaces[i] != open;
                bool celebrate = matched && !matchedFaces[i];
                openFaces[i] = open;
                matchedFaces[i] = matched;
                if (animate && !PuzzleFeedback.ReducedMotion && (flip || celebrate))
                {
                    if (cardAnimations[i] != null)
                    {
                        StopCoroutine(cardAnimations[i]);
                    }
                    cardAnimations[i] = StartCoroutine(AnimateCard(i, flip, celebrate));
                }
                else if (!animate || PuzzleFeedback.ReducedMotion)
                {
                    PaintCard(i);
                    buttons[i].transform.localScale = Vector3.one;
                    cardAnimations[i] = null;
                }
            }

            progressText.text =
                $"Пары  {game.FoundPairs}/{game.PairCount}";

            attemptsText.text = $"Попытки  {game.Attempts}";
        }

        private void PaintCard(int index)
        {
            Button button = buttons[index];
            bool open = game.IsOpen(index), matched = game.IsMatched(index);
            Sprite sprite = open
                ? itemSprites != null && game.GetCard(index) < itemSprites.Length ? itemSprites[game.GetCard(index)] : null
                : cardBack;
            cardIcons[index].sprite = sprite;
            cardIcons[index].enabled = sprite != null;
            var text = button.GetComponentInChildren<TMP_Text>();
            text.text = sprite != null ? "" : open ? (game.GetCard(index) + 1).ToString() : "?";
            text.color = BureauStyle.Ink;
            button.image.color = matched ? MatchedColor : open ? OpenColor : ClosedColor;
        }

        private IEnumerator AnimateCard(int index, bool flip, bool celebrate)
        {
            var rect = buttons[index].transform;
            if (flip)
            {
                float start = rect.localScale.x;
                yield return PuzzleFeedback.Tween(.075f, t => rect.localScale = new Vector3(Mathf.Lerp(start, .06f, t), 1, 1));
            }
            PaintCard(index);
            if (flip)
            {
                yield return PuzzleFeedback.Tween(.09f, t => rect.localScale = new Vector3(Mathf.Lerp(.06f, 1, t), 1, 1));
            }
            if (celebrate)
            {
                yield return PuzzleFeedback.Tween(.24f, t =>
                {
                    float pulse = Mathf.Sin(t * Mathf.PI);
                    rect.localScale = Vector3.one * (1 + pulse * .12f);
                    buttons[index].image.color = Color.Lerp(MatchedColor, Color.white, pulse * .62f);
                });
            }
            cardAnimations[index] = null;
        }

        private void CreateVictoryPortrait()
        {
            victoryLupik = new GameObject("VictoryLupik", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var rect = victoryLupik.rectTransform;
            rect.SetParent(resultText.rectTransform, false);
            rect.anchorMin = new Vector2(0, 0);
            rect.anchorMax = new Vector2(.18f, 1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            victoryLupik.sprite = BureauStyle.Art("lupik-happy");
            victoryLupik.preserveAspect = true;
            victoryLupik.raycastTarget = false;
        }

        private void HandleVictory()
        {
            if (victoryHandled)
            {
                return;
            }
            victoryHandled = true;
            resultText.text = "Все пары найдены!";
            victoryLupik.gameObject.SetActive(true);
            StartCoroutine(PuzzleFeedback.Tween(.42f, t =>
            {
                resultText.rectTransform.localScale = Vector3.one * (.85f + t * .15f);
                victoryLupik.color = new Color(1, 1, 1, t);
            }));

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
