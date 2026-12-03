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

        [SerializeField] private Sprite[] tileSprites;

        private Image[,] tileIcons;

        private readonly Color normalColor =
            new Color32(54, 100, 87, 255);

        private readonly Color alternateColor =
            new Color32(49, 95, 83, 255);

        private readonly Color selectedColor =
            new Color32(96, 136, 88, 255);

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
            tileIcons = new Image[match.Width, match.Height];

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
                    tileIcons[x, y] = tile.transform
                        .Find("Icon").GetComponent<Image>();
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

                    int type = match.GetTile(x, y);

                    bool isSelected =
                        selected == new Vector2Int(x, y);

                    tileIcons[x, y].sprite = tileSprites[type];

                    tile.image.color = isSelected
                        ? selectedColor
                        : (x + y) % 2 == 0
                            ? normalColor
                            : alternateColor;

                    tile.transform.localScale = isSelected
                        ? Vector3.one * 0.9f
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
