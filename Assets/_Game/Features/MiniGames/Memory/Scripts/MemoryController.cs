
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Ulybograd.Core;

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

        private readonly string[] symbols =
        {
            "A", "B", "C", "D", "E", "F"
        };

        private readonly Color closedColor =
            new Color32(37, 75, 86, 255);

        private readonly Color openColor =
            new Color32(230, 235, 240, 255);

        private readonly Color matchedColor =
            new Color32(22, 163, 74, 255);

        private void Start()
        {
            NewGame();
        }

        public void NewGame()
        {
            StopAllCoroutines();

            game = new MemoryGame(6);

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

                text.text = open
                    ? symbols[game.GetCard(i)]
                    : "?";

                text.color = open && !matched
                    ? Color.black
                    : Color.white;

                button.image.color = matched
                    ? matchedColor
                    : open ? openColor : closedColor;

                button.interactable =
                    !open && !game.IsWaiting && !game.IsWon;
            }

            progressText.text =
                $"{game.FoundPairs}/{game.PairCount}";

            attemptsText.text =
                game.Attempts.ToString();
        }

        private void HandleVictory()
        {
            resultText.text = "Победа!";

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
