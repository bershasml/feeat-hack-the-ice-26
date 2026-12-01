using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Ulybograd.Core;

namespace Ulybograd.Features.MiniGames.Match3
{
    public class Match3Controller : MonoBehaviour
    {
        [SerializeField] private GridLayoutGroup grid;
        [SerializeField] private Button tilePrefab;

        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text movesText;
        [SerializeField] private TMP_Text resultText;

        private Match3Game match;
        private Button[,] tiles;

        private Vector2Int selected = new Vector2Int(-1, -1);

        private readonly Color[] colors =
        {
            new Color32(230, 95, 104, 255),
            new Color32(85, 171, 222, 255),
            new Color32(81, 184, 123, 255),
            new Color32(232, 184, 73, 255),
            new Color32(164, 123, 218, 255)
        };

        private void Start()
        {
            NewGame();
        }

        public void NewGame()
        {
            match = new Match3Game();

            selected = new Vector2Int(-1, -1);

            match.OnWon += HandleVictory;
            match.OnLost += HandleDefeat;

            if (tiles == null)
            {
                CreateBoard();
            }

            resultText.text = "";
            Refresh();
        }

        // Создание кнопок игрового поля
        private void CreateBoard()
        {
            tiles = new Button[match.Width, match.Height];

            for (int y = match.Height - 1; y >= 0; y--)
            {
                for (int x = 0; x < match.Width; x++)
                {
                    Button tile = Instantiate(
                        tilePrefab, grid.transform);

                    int tx = x;
                    int ty = y;

                    tile.name = $"Tile_{x}_{y}";
                    tile.transition = Selectable.Transition.None;

                    tile.onClick.AddListener(
                        () => SelectTile(tx, ty));

                    tiles[x, y] = tile;
                }
            }
        }

        private void SelectTile(int x, int y)
        {
            if (match.State != Match3State.Playing)
            {
                return;
            }

            Vector2Int current = new Vector2Int(x, y);

            if (selected.x == -1)
            {
                selected = current;
            }
            else if (selected == current)
            {
                selected = new Vector2Int(-1, -1);
            }
            else if (Mathf.Abs(selected.x - x) +
                     Mathf.Abs(selected.y - y) == 1)
            {
                Vector2Int previous = selected;
                selected = new Vector2Int(-1, -1);

                resultText.text = "";

                bool success = match.TrySwap(
                    previous.x, previous.y,
                    x, y, out _, out _);

                if (!success)
                {
                    resultText.text = "Нет совпадений";
                }
            }
            else
            {
                selected = current;
            }

            Refresh();
        }

        // Обновление игрового поля
        private void Refresh()
        {
            for (int x = 0; x < match.Width; x++)
            {
                for (int y = 0; y < match.Height; y++)
                {
                    Button tile = tiles[x, y];

                    tile.image.color =
                        colors[match.GetTile(x, y)];

                    tile.transform.localScale =
                        selected == new Vector2Int(x, y)
                        ? Vector3.one * 0.8f
                        : Vector3.one;

                    tile.interactable =
                        match.State == Match3State.Playing;
                }
            }

            scoreText.text =
                $"{match.Score}/{match.TargetScore}";

            movesText.text =
                match.MovesLeft.ToString();
        }

        private void HandleVictory()
        {
            resultText.text = "Победа!";

            GameManager game = GameManager.Instance;

            if (game == null)
            {
                return;
            }

            if (game.TryRewardMiniGame())
            {
                resultText.text += "\n+20 монет, +10 XP";
            }
            else
            {
                resultText.text += "\nНет энергии";
            }

            if (game.Investigations.TryCollectClue("match3_clue"))
            {
                resultText.text += "\nУлика получена!";
            }
        }

        private void HandleDefeat()
        {
            resultText.text = "Ходы закончились";
        }
    }
}
