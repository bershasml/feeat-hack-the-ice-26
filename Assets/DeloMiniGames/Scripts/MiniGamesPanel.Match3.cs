using System;
using DeloUlybki.UI.Components;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Ulybograd.Core;

namespace DeloMiniGames
{
    public sealed partial class MiniGamesPanel
    {
        private const int Side = Match3Game.Size;
        private static readonly string[] MatchArt = { "card", "wallet", "receipt", "coffee", "bag", "smile", "smile" };
        private static readonly Color HintColor = new Color32(190, 151, 64, 255);
        private static readonly Color SelectedColor = new Color32(112, 152, 82, 255);
        private static readonly Color CrossColor = new Color32(42, 116, 116, 255);

        private RectTransform matchGrid, matchLayer, matchEffects;
        private Image[] matchTiles;
        private Image[] matchSlots;
        private Button[] matchHits;
        private int[] matchHint = Array.Empty<int>();
        private TMP_Text matchStatus, matchScore, matchMoves, matchCoffee, matchBags, matchSoundLabel, matchHapticsLabel;
        private Image matchProgress, matchLupik;
        private Button matchHelp, matchRestart;
        private Coroutine matchAnimation;
        private bool matchBusy;
        private float matchLastInput;
        private void DrawMatch()
        {
            Label(root, shopOrder ? "ЗАДАНИЕ МАГАЗИНА" : "ЗАДАНИЕ КАФЕ", .055f, .086f, .89f, .024f, 24, Muted, TextAnchor.MiddleLeft);
            Label(root, "Витрина", .055f, .111f, .89f, .05f, 58, ink, TextAnchor.MiddleLeft);
            Label(root, shopOrder ? "Собери заказ для витрины" : "Собери кофе и пакеты для гостей",
                .055f, .16f, .89f, .043f, 29, Muted, TextAnchor.MiddleLeft);
            PaperCard(root, "OrderGoals", .05f, .21f, .90f, .107f, Card);
            Label(root, "ОСТАЛОСЬ СОБРАТЬ", .085f, .218f, .50f, .025f, 23, green, TextAnchor.MiddleLeft);
            Rounded(Box(root, "MovesPill", .665f, .225f, .25f, .078f), SoftGreen);
            Label(root, "ХОДЫ", .69f, .23f, .20f, .022f, 23, Muted);
            matchSoundLabel = ButtonAt("", .054f, .323f, .27f, .036f, () =>
            {
                PlayerPrefs.SetInt(PuzzleFeedback.SoundKey, PuzzleFeedback.Sound ? 0 : 1);
                PlayerPrefs.Save();
                MatchPreferences();
            }, false).GetComponentInChildren<TMP_Text>();
#if UNITY_ANDROID && !UNITY_EDITOR
            matchHapticsLabel = ButtonAt("", .340f, .323f, .28f, .036f, () =>
            {
                PlayerPrefs.SetInt(PuzzleFeedback.HapticsKey, PuzzleFeedback.Haptics ? 0 : 1);
                PlayerPrefs.Save();
                MatchPreferences();
            }, false).GetComponentInChildren<TMP_Text>();
#endif
            MatchPreferences();
            Picture(Box(root, "Coffee", .085f, .250f, .11f, .054f), "tile_coffee");
            matchCoffee = Label(root, "", .20f, .252f, .11f, .049f, 37);
            Picture(Box(root, "Bag", .34f, .250f, .11f, .054f), "tile_bag");
            matchBags = Label(root, "", .46f, .252f, .11f, .049f, 37);
            matchMoves = Label(root, "", .70f, .252f, .18f, .047f, 48);
            matchScore = Label(root, "", .65f, .323f, .30f, .036f, 27);

            RectTransform progress = Box(root, "OrderProgress", .33f, .891f, .60f, .012f);
            Label(root, "Прогресс заказа", .065f, .879f, .255f, .035f, 25, green, TextAnchor.MiddleLeft);
            Rounded(progress, SoftGreen);
            matchProgress = Fill(Box(progress, "Fill", 0, 0, 1, 1), green);
            PaperCard(root, "BoardBorder", .05f, .366f, .90f, .509f, new Color32(232, 230, 218, 255));
            matchGrid = Box(root, "Board", .07f, .378f, .86f, .48375f);
            matchGrid.gameObject.AddComponent<RectMask2D>();
            matchSlots = new Image[Side * Side];
            matchTiles = new Image[Side * Side];
            matchHits = new Button[Side * Side];
            for (int i = 0; i < matchSlots.Length; i++)
            {
                RectTransform slot = Box(matchGrid, "Slot " + i, 0, 0, 0, 0);
                SetCell(slot, i % Side, i / Side, .035f);
                matchSlots[i] = Rounded(slot, boardGreen);
            }
            matchLayer = Box(matchGrid, "Pieces", 0, 0, 1, 1);
            for (int i = 0; i < matchTiles.Length; i++)
            {
                matchTiles[i] = MakeMatchTile(i, match.Board[i]);
            }
            matchEffects = Box(matchGrid, "Effects", 0, 0, 1, 1);
            for (int i = 0; i < matchHits.Length; i++)
            {
                int cell = i;
                RectTransform target = Click(matchGrid, "Tile " + i, 0, 0, 0, 0, Color.clear, () => PressMatchTile(cell));
                SetCell(target, i % Side, i / Side, 0);
                matchHits[i] = target.GetComponent<Button>();
                matchHits[i].transition = Selectable.Transition.None;
                target.gameObject.AddComponent<Match3Swipe>().Bind(matchGrid, MatchCanPlay, delta => SwipeMatchTile(cell, delta));
            }
            matchLupik = Lupik(root, .05f, .908f, .084f, .047f, "thinking");
            matchStatus = Label(root, "Смахни фишку или нажми две соседние", .15f, .911f, .80f, .038f, 25, ink, TextAnchor.MiddleLeft);
            matchHelp = ButtonAt("Подсказка", .05f, .954f, .43f, .044f, ShowMatchHint, false);
            matchRestart = ButtonAt("Новая игра", .52f, .954f, .43f, .044f, RestartMatch);
            matchHint = Array.Empty<int>();
            matchLastInput = Time.unscaledTime;
            UpdateMatchCounters(match.Coffee, match.Bags, match.Score, (match.Goal - match.Coffee - match.Bags) / (float)match.Goal);
            SetMatchInput(true);
        }

        private static void SetCell(RectTransform rect, float col, float row, float inset)
        {
            rect.anchorMin = new Vector2((col + inset) / Side, 1 - (row + 1 - inset) / Side);
            rect.anchorMax = new Vector2((col + 1 - inset) / Side, 1 - (row + inset) / Side);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private Image MakeMatchTile(int cell, int type)
        {
            var rect = Box(matchLayer, "Piece", 0, 0, 0, 0);
            SetCell(rect, cell % Side, cell / Side, .085f);
            var image = Fill(rect, type == Match3Game.CrossSmile ? new Color32(172, 253, 239, 255) : Color.white);
            image.preserveAspect = true;
            image.sprite = Art("tile_" + MatchArt[type]);
            if (type == Match3Game.CrossSmile)
            {
                Label(rect, "+", .69f, .03f, .3f, .3f, 35, Color.white);
            }
            return image;
        }

        private void MatchPreferences()
        {
            matchSoundLabel.text = PuzzleFeedback.Sound ? "Звук: вкл." : "Звук: выкл.";
            if (matchHapticsLabel != null)
            {
                matchHapticsLabel.text = PuzzleFeedback.Haptics ? "Вибро: вкл." : "Вибро: выкл.";
            }
        }

        private void Update()
        {
            if (!MatchCanPlay() || matchHint.Length != 0 || Time.unscaledTime - matchLastInput < 5f)
            {
                return;
            }
            ShowMatchHint();
        }

        private bool MatchCanPlay() =>
            isActiveAndEnabled && kind == MiniGameKind.Match3 && !RulesOpen && matchGrid != null && !matchBusy && !match.Won && !match.Lost;

        private void PressMatchTile(int cell)
        {
            if (MatchCanPlay())
            {
                StartMatchMove(match.Select(cell));
            }
        }

        private void SwipeMatchTile(int cell, Vector2 delta)
        {
            if (!MatchCanPlay())
            {
                return;
            }
            int col = cell % Side, row = cell / Side;
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                col += delta.x > 0 ? 1 : -1;
            }
            else
            {
                row += delta.y > 0 ? -1 : 1;
            }
            if (col >= 0 && col < Side && row >= 0 && row < Side)
            {
                StartMatchMove(match.Exchange(cell, row * Side + col));
            }
        }

        private void StartMatchMove(string message)
        {
            matchLastInput = Time.unscaledTime;
            matchHint = Array.Empty<int>();
            PaintMatchSlots();
            MatchTone(0);
            var move = match.LastMove;
            matchStatus.text = move?.Accepted == true ? "" : message;
            if (move == null)
            {
                return;
            }

            SetMatchInput(false);
            string reward = match.Won ? RememberMatchReward() : "";
            matchAnimation = StartCoroutine(AnimateMatchMove(move, message, reward));
        }

        private string RememberMatchReward()
        {
            var game = GameManager.Instance;
            int coins = game?.Wallet.Balance ?? 0;
            int xp = game?.XP ?? 0;
            var investigation = game?.Investigations.ActiveInvestigation;
            bool alreadyHasClue = investigation?.collectedClues.Contains("match3_clue") == true;
            Report(shopOrder ? "match_shop" : "match_cafe");

            int gainedCoins = (game?.Wallet.Balance ?? coins) - coins;
            int gainedXp = (game?.XP ?? xp) - xp;
            string receipt = gainedCoins > 0 || gainedXp > 0 ? $"+{gainedCoins} монет · +{gainedXp} XP" : "";
            if (!alreadyHasClue && investigation?.collectedClues.Contains("match3_clue") == true)
            {
                receipt += receipt.Length > 0 ? " · Улика найдена" : "Улика найдена";
            }
            return receipt;
        }

        private IEnumerator AnimateMatchMove(Match3Game.Move move, string message, string reward)
        {
            if (move.From >= 0)
            {
                yield return SwapMatchTiles(move.From, move.To, .115f);
                if (!move.Accepted)
                {
                    MatchTone(1);
                    yield return SwapMatchTiles(move.From, move.To, .105f);
                }
            }

            for (int i = 0; i < move.Cascades.Count; i++)
            {
                yield return AnimateCascade(move.Cascades[i], i + 1);
            }
            if (move.Shuffled)
            {
                matchStatus.text = "Витрина перемешивается";
                yield return AnimateMatchShuffle();
            }
            matchStatus.text = message.Length > 0 ? message : "Собирай фишки для заказа";
            SetMood(matchLupik, match.Won ? "happy" : match.Lost ? "thinking" : move.Accepted ? "confident" : "surprised");
            matchMoves.text = match.MovesLeft.ToString();
            matchMoves.color = match.MovesLeft <= 4 ? ErrorColor : green;
            if (match.Won || match.Lost)
            {
                yield return ShowMatchResult(reward);
            }
            matchAnimation = null;
            matchLastInput = Time.unscaledTime;
            SetMatchInput(true);
        }

        private IEnumerator SwapMatchTiles(int from, int to, float seconds)
        {
            Image first = matchTiles[from], second = matchTiles[to];
            yield return MatchTween(seconds, t =>
            {
                MoveMatchTile(first, from, to, t);
                MoveMatchTile(second, to, from, t);
            });
            matchTiles[from] = second;
            matchTiles[to] = first;
        }

        private static void MoveMatchTile(Image tile, int from, int to, float t)
        {
            SetCell(tile.rectTransform, Mathf.Lerp(from % Side, to % Side, t), Mathf.Lerp(from / Side, to / Side, t), .085f);
        }

        private IEnumerator AnimateCascade(Match3Game.Cascade cascade, int combo)
        {
            TMP_Text points = Label(matchEffects, combo > 1 ? $"Комбо ×{combo}   +{cascade.Points}" : $"+{cascade.Points}",
                .08f, .44f, .84f, .13f, 47, Color.white);
            points.outlineWidth = .2f;
            points.outlineColor = ink;
            points.alpha = 0;
            foreach (int cell in cascade.Removed)
            {
                matchSlots[cell].color = HintColor;
            }
            MatchTone(combo > 1 ? 3 : 2);
            if (combo == 1)
            {
                MatchBuzz();
            }
            yield return MatchTween(.085f, t => points.alpha = t);

            var particles = SpawnMatchParticles(cascade.Removed);
            yield return MatchTween(.10f, t =>
            {
                foreach (int cell in cascade.Removed)
                {
                    matchTiles[cell].rectTransform.localScale = Vector3.one * (1 - t * .8f);
                    matchTiles[cell].color = new Color(1, 1, 1, 1 - t);
                }
                PaintMatchParticles(particles, t);
            });
            foreach (var particle in particles)
            {
                Destroy(particle.Image.gameObject);
            }
            foreach (int cell in cascade.Removed)
            {
                matchTiles[cell].gameObject.SetActive(false);
                Destroy(matchTiles[cell].gameObject);
                matchTiles[cell] = cascade.Specials.TryGetValue(cell, out int special) ? MakeMatchTile(cell, special) : null;
                matchSlots[cell].color = boardGreen;
            }
            var old = (Image[])matchTiles.Clone();
            foreach (var fall in cascade.Falls)
            {
                if (fall.SourceRow >= 0)
                {
                    matchTiles[fall.SourceRow * Side + fall.Destination % Side] = null;
                }
            }
            foreach (var fall in cascade.Falls)
            {
                int col = fall.Destination % Side;
                matchTiles[fall.Destination] = fall.SourceRow >= 0 ? old[fall.SourceRow * Side + col] :
                    MakeMatchTile(fall.Destination, fall.Type);
                SetCell(matchTiles[fall.Destination].rectTransform, col, fall.SourceRow, .085f);
            }
            int startScore = cascade.Score - cascade.Points;
            float startProgress = matchProgress.rectTransform.anchorMax.x;
            float goal = (match.Goal - cascade.Coffee - cascade.Bags) / (float)match.Goal;
            yield return MatchTween(.185f, t =>
            {
                foreach (var fall in cascade.Falls)
                {
                    SetCell(matchTiles[fall.Destination].rectTransform, fall.Destination % Side,
                        Mathf.Lerp(fall.SourceRow, fall.Destination / Side, t), .085f);
                }
                points.rectTransform.anchoredPosition = Vector2.up * (t * 48);
                points.alpha = 1 - t;
                UpdateMatchCounters(cascade.Coffee, cascade.Bags,
                    Mathf.RoundToInt(Mathf.Lerp(startScore, cascade.Score, t)), Mathf.Lerp(startProgress, goal, t));
            });
            Destroy(points.gameObject);
        }

        private IEnumerator AnimateMatchShuffle()
        {
            yield return MatchTween(.10f, t =>
            {
                foreach (Image piece in matchTiles)
                {
                    piece.rectTransform.localScale = Vector3.one * (1 - t * .55f);
                }
            });
            for (int i = 0; i < matchTiles.Length; i++)
            {
                matchTiles[i].gameObject.SetActive(false);
                Destroy(matchTiles[i].gameObject);
                matchTiles[i] = MakeMatchTile(i, match.Board[i]);
            }
            yield return MatchTween(.14f, t =>
            {
                foreach (Image piece in matchTiles)
                {
                    piece.rectTransform.localScale = Vector3.one * (.45f + .55f * t);
                }
            });
        }

        private IEnumerator ShowMatchResult(string reward)
        {
            var banner = Box(matchEffects, "MatchResult", .10f, .37f, .80f, .26f);
            Fill(banner, match.Won ? green : ink);
            var group = banner.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Label(banner, match.Won ? "Заказ собран!" : "Ходы закончились", .04f, .07f, .92f, .46f, 50, Color.white);
            Label(banner, match.Won ? (reward.Length > 0 ? reward : "Витрина готова") : "Попробуй ещё раз",
                .04f, .52f, .92f, .38f, 28, Color.white);
            MatchTone(match.Won ? 4 : 1);
            yield return MatchTween(.23f, t =>
            {
                group.alpha = t;
                banner.localScale = Vector3.one * (.8f + t * .2f);
            });
        }

        private void UpdateMatchCounters(int coffee, int bags, int score, float progress)
        {
            matchCoffee.text = coffee.ToString();
            matchBags.text = bags.ToString();
            matchMoves.text = match.MovesLeft.ToString();
            matchMoves.color = match.MovesLeft <= 4 ? ErrorColor : green;
            matchScore.text = "Очки: " + score;
            matchProgress.rectTransform.anchorMax = new Vector2(progress, 1);
        }

        private void SetMatchInput(bool ready)
        {
            matchBusy = !ready;
            bool canPlay = ready && !match.Won && !match.Lost;
            foreach (Button hit in matchHits)
            {
                hit.interactable = canPlay;
            }
            matchHelp.interactable = canPlay;
            matchRestart.interactable = ready;
        }

        private void PaintMatchSlots()
        {
            for (int i = 0; i < matchSlots.Length; i++)
            {
                matchSlots[i].color = Array.IndexOf(matchHint, i) >= 0 ? HintColor :
                    i == match.Selected ? SelectedColor : boardGreen;
                matchTiles[i].rectTransform.localScale = Vector3.one * (i == match.Selected ? .86f : 1);
            }
        }

        private void ShowMatchHint()
        {
            if (!MatchCanPlay())
            {
                return;
            }

            SetMood(matchLupik, "confident");
            matchHint = match.Hint();
            if (matchHint.Length == 0 && match.ShuffleIfStuck())
            {
                SetMatchInput(false);
                var shuffle = new Match3Game.Move { Shuffled = true };
                matchAnimation = StartCoroutine(AnimateMatchMove(shuffle, "Витрина перемешалась", ""));
                return;
            }
            PaintMatchSlots();
            matchStatus.text = matchHint.Length == 1 ? "Нажми на «Улыбку»" : "Поменяй местами выделенные фишки";
        }

        private void RestartMatch()
        {
            if (!matchBusy)
            {
                match.Reset();
                Draw();
            }
        }

        private void OnDisable() => StopMatchView();

        private void StopMatchView()
        {
            if (matchAnimation != null)
            {
                StopCoroutine(matchAnimation);
                matchAnimation = null;
            }
            matchBusy = false;
            matchGrid = null;
            GetComponent<PuzzleFeedback>()?.Stop();
        }
    }
}
