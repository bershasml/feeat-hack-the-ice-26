
using System.Collections;
using DeloUlybki.City;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Ulybograd.Core;
using UnityEngine.SceneManagement;
using DeloUlybki.UI.Components;

namespace Ulybograd.Features.MiniGames.Memory
{
    public partial class MemoryController : MonoBehaviour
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
        private GameObject rulesOverlay;

        private static readonly Color ClosedColor = new Color32(29, 85, 65, 255);
        private static readonly Color OpenColor = ArchiveWhite;
        private static readonly Color MatchedColor = new Color32(174, 222, 186, 255);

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
            ConfigureArchive(safe);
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

            Guide("Запоминай, где лежат улики.", "thinking");
            resultText.rectTransform.localScale = Vector3.one;
            lupik.rectTransform.localScale = Vector3.one;
            progressAnimation = null;
            PuzzleFeedback.For(this).Stop();
            Refresh(false);
        }

        private void CreateBoard()
        {
            buttons = new Button[game.CardCount];
            cardIcons = new Image[game.CardCount];
            backMedals = new Image[game.CardCount];
            pairBadges = new Image[game.CardCount];
            pairFlashes = new Image[game.CardCount];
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
                var card = (RectTransform)button.transform;
                backMedals[i] = ArchiveImage(ArchiveBox(card, "ArchiveSeal", .18f, .18f, .64f, .64f), ArchiveWhite, CityIcons.Circle);
                backMedals[i].preserveAspect = true;
                pairFlashes[i] = ArchiveImage(ArchiveBox(card, "PairFlash", 0, 0, 1, 1), Color.clear, cardPrefab.image.sprite, true);
                var icon = new GameObject("Item", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                icon.rectTransform.SetParent(button.transform, false);
                icon.rectTransform.anchorMin = new Vector2(.14f, .14f);
                icon.rectTransform.anchorMax = new Vector2(.86f, .86f);
                icon.rectTransform.offsetMin = icon.rectTransform.offsetMax = Vector2.zero;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                cardIcons[i] = icon;
                var badge = ArchiveBox(card, "PairBadge", .735f, .075f, .205f, .205f);
                pairBadges[i] = ArchiveImage(badge, ArchiveGreen, CityIcons.Circle);
                pairBadges[i].preserveAspect = true;
                ArchiveArt(badge, "Star", BureauStyle.Art("bonus-star"), .25f, .24f, .50f, .50f);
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
            PuzzleFeedback.For(this).Play(game.IsWon ? 4 : found ? 2 : 0, PuzzleAudioGroup.Memory);
            if (found)
            {
                Guide("Пара найдена! Продолжай искать улики.", "happy");
                PuzzleFeedback.Buzz();
            }

            if (game.IsWon)
            {
                HandleVictory();
            }
            else if (game.IsWaiting)
            {
                Guide("Улики разные. Запомни, где они лежат.", "surprised");
                StartCoroutine(CloseCards());
            }
        }

        // Закрытие несовпавших карточек
        private IEnumerator CloseCards()
        {
            yield return new WaitForSecondsRealtime(closeDelay);

            game.CloseUnmatched();
            Guide("Попробуй найти следующую пару.", "confident");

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

            progressText.text = $"{game.FoundPairs} / {game.PairCount}";
            attemptsText.text = game.Attempts.ToString();
            float target = game.FoundPairs / (float)game.PairCount;
            float start = progressFill.rectTransform.anchorMax.x;
            if (progressAnimation != null)
            {
                StopCoroutine(progressAnimation);
                progressAnimation = null;
            }
            if (animate && start != target && !PuzzleFeedback.ReducedMotion)
            {
                progressAnimation = StartCoroutine(PuzzleFeedback.Tween(.24f, t =>
                    progressFill.rectTransform.anchorMax = new Vector2(Mathf.Lerp(start, target, t), 1)));
            }
            else
            {
                progressFill.rectTransform.anchorMax = new Vector2(target, 1);
            }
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
            float inset = open ? .095f : .245f;
            cardIcons[index].rectTransform.anchorMin = Vector2.one * inset;
            cardIcons[index].rectTransform.anchorMax = Vector2.one * (1 - inset);
            backMedals[index].enabled = !open;
            pairBadges[index].gameObject.SetActive(matched);
            pairFlashes[index].color = Color.clear;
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
                    buttons[index].image.color = Color.Lerp(MatchedColor, ArchiveGold, pulse * .60f);
                    pairFlashes[index].color = new Color(1, .85f, .45f, pulse * .44f);
                });
            }
            cardAnimations[index] = null;
        }

        private void HandleVictory()
        {
            if (victoryHandled)
            {
                return;
            }
            victoryHandled = true;
            Guide("Все пары найдены!", "happy");
            StartCoroutine(PuzzleFeedback.Tween(.42f, t =>
            {
                resultText.rectTransform.localScale = Vector3.one * (.85f + t * .15f);
                lupik.rectTransform.localScale = Vector3.one * (1 + .16f * Mathf.Sin(t * Mathf.PI));
            }));

            GameManager manager = GameManager.Instance;

            if (manager == null)
            {
                return;
            }

            int beforeCoins = manager.Wallet.Balance;
            int beforeXp = manager.XP;
            string receipt = "";
            if (manager.TryRewardMiniGame())
            {
                receipt = $"+{manager.Wallet.Balance - beforeCoins} монет · +{manager.XP - beforeXp} XP";
                resultText.text += "\n" + receipt;
            }
            else
            {
                resultText.text += "\nНет энергии";
            }
            PuzzleRules.Victory(archive, resultText.font, cardPrefab.image.sprite, "Все пары найдены!", receipt);
        }
    }
}
