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
        private static readonly string[] MatchArt = { "green", "gold", "blue", "rose", "purple", "smile", "smile" };
        private static readonly Color StoneSlot = new Color32(216, 220, 207, 255);
        private static readonly Color StoneBoard = new Color32(232, 230, 218, 255);
        private static readonly Color StoneButton = new Color32(32, 151, 68, 255);
        private static readonly Color StoneBorder = new Color32(142, 171, 151, 255);
        private static readonly Color HintColor = new Color32(235, 193, 102, 255);
        private static readonly Color SelectedColor = new Color32(102, 143, 99, 255);

        [SerializeField] private Sprite matchPill;
        [SerializeField] private Sprite matchPillOutline;

        private RectTransform matchGrid, matchLayer, matchEffects;
        private Image[] matchTiles;
        private Image[] matchSlots;
        private Button[] matchHits;
        private int[] matchHint = Array.Empty<int>();
        private TMP_Text matchStatus, matchScore, matchMoves, matchRose, matchPurple, matchCollected;
        private TMP_Text matchHapticsLabel;
        private Image matchSoundIcon;
        private Sprite matchSoundOn, matchSoundOff;
        private Image matchProgress, matchLupik;
        private Button matchHelp, matchRestart;
        private Coroutine matchAnimation;
        private bool matchBusy;
        private float matchLastInput;

        private void DrawMatch()
        {
            Label(root, shopOrder ? "ДЕЛО № 002 · МАГАЗИН" : "ДЕЛО № 002 · КАБИНЕТ АРХИВАРИУСА",
                .055f, .086f, .89f, .026f, 25, Muted, TextAnchor.MiddleLeft).font = boldFont;
            Label(root, "Каменная загадка", .055f, .116f, .89f, .055f, 65, ink, TextAnchor.MiddleLeft);
            Label(root, "Собери нужные камни, пока есть ходы.",
                .055f, .167f, .89f, .030f, 30, Muted, TextAnchor.MiddleLeft);

            var goals = PaperCard(root, "StoneGoals", .05f, .201f, .90f, .093f, Card);
            Label(goals, "ЦЕЛЬ РАССЛЕДОВАНИЯ", .046f, .09f, .59f, .22f, 25, green, TextAnchor.MiddleLeft).font = boldFont;
            StonePicture(goals, "RoseGoal", 3, .052f, .36f, .11f, .50f);
            matchRose = Label(goals, "", .176f, .37f, .10f, .48f, 45, ink, TextAnchor.MiddleLeft);
            StonePicture(goals, "PurpleGoal", 4, .319f, .36f, .11f, .50f);
            matchPurple = Label(goals, "", .442f, .37f, .10f, .48f, 45, ink, TextAnchor.MiddleLeft);
            var moves = Box(goals, "MovesPill", .685f, .18f, .266f, .64f);
            Rounded(moves, SoftGreen);
            Label(moves, "ХОДЫ", .115f, .08f, .78f, .34f, 23, Muted, TextAnchor.MiddleLeft).font = boldFont;
            matchMoves = Label(moves, "", .115f, .40f, .78f, .52f, 53, green, TextAnchor.MiddleLeft);

            var board = PaperCard(root, "BoardBorder", .05f, .306f, .90f, .514f, StoneBoard);
            var rule = Label(board, "Три одинаковых камня в ряд", .044f, .014f, .625f, .060f, 25, green, TextAnchor.MiddleLeft);
            rule.font = boldFont;
            rule.fontSizeMin = 11;
            rule.textWrappingMode = TextWrappingModes.NoWrap;
            matchScore = Label(board, "", .722f, .014f, .232f, .060f, 24, Muted);
            matchScore.alignment = TextAlignmentOptions.MidlineRight;
            var space = Box(root, "BoardSpace", .063f, .346f, .874f, .463f);
            matchGrid = Box(space, "Board", 0, 0, 1, 1);
            var square = matchGrid.gameObject.AddComponent<AspectRatioFitter>();
            square.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            square.aspectRatio = 1;
            matchGrid.gameObject.AddComponent<RectMask2D>();
            matchSlots = new Image[Side * Side];
            matchTiles = new Image[Side * Side];
            matchHits = new Button[Side * Side];
            for (int i = 0; i < matchSlots.Length; i++)
            {
                RectTransform slot = Box(matchGrid, "Slot " + i, 0, 0, 0, 0);
                SetCell(slot, i % Side, i / Side, .035f);
                matchSlots[i] = Rounded(slot, StoneSlot);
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
            Label(root, "Камни", .054f, .824f, .156f, .035f, 29, ink, TextAnchor.MiddleLeft).font = boldFont;
            RectTransform progress = Box(root, "StoneProgress", .227f, .836f, .54f, .012f);
            Rounded(progress, StoneSlot);
            matchProgress = Fill(Box(progress, "Fill", 0, 0, 1, 1), StoneButton);
            matchProgress.sprite = matchPill;
            if (matchPill != null)
            {
                matchProgress.type = Image.Type.Sliced;
            }
            matchCollected = Label(root, "", .80f, .825f, .15f, .033f, 29, green, TextAnchor.MiddleLeft);
            matchCollected.font = boldFont;

            matchHelp = DrawStoneButton("Подсказка", "Подсказка", .05f, .865f, .428f, .060f, ShowMatchHint, false);
            matchRestart = DrawStoneButton("Новая игра", "Новая партия", .514f, .865f, .436f, .060f, RestartMatch, true);
            var portraitFrame = Box(root, "LupikFrame", .05f, .938f, .107f, .060f);
            var portraitDisc = Fill(portraitFrame, SoftGreen);
            portraitDisc.sprite = DeloUlybki.City.CityIcons.Circle;
            portraitDisc.preserveAspect = true;
            matchLupik = Lupik(portraitFrame, .1f, .06f, .8f, .88f, "thinking");
            matchStatus = Label(root, "Лупик: собери три одинаковых камня в ряд!", .184f, .947f, .764f, .040f,
                28, Muted, TextAnchor.MiddleLeft);
            matchHint = Array.Empty<int>();
            matchLastInput = Time.unscaledTime;
            UpdateMatchCounters(match.Coffee, match.Bags, match.Score, (match.Goal - match.Coffee - match.Bags) / (float)match.Goal);
            SetMatchInput(true);
        }

        private void DrawStoneHeader()
        {
            var logo = Fill(Box(root, "BureauLogo", .05f, .012f, .322f, .052f), Color.white);
            logo.sprite = BureauStyle.Art("catalog-logo");
            logo.preserveAspect = true;
            Fill(Box(root, "Divider", .05f, .076f, .90f, .0016f), CardLine);

            var soundButton = DrawStoneButton("MatchSound", "", .504f, .021f, .171f, .039f, () =>
            {
                PuzzleFeedback.SetSound(!PuzzleFeedback.Sound);
                MatchPreferences();
            }, false, 24);
            matchSoundOn ??= BureauStyle.Icon("speaker-on");
            matchSoundOff ??= BureauStyle.Icon("speaker-off");
            matchSoundIcon = Fill(Box((RectTransform)soundButton.transform, "Speaker", .22f, .16f, .56f, .68f), green);
            matchSoundIcon.preserveAspect = true;
            matchSoundIcon.raycastTarget = false;
#if UNITY_ANDROID && !UNITY_EDITOR
            matchHapticsLabel = DrawStoneButton("MatchVibration", "", .683f, .021f, .178f, .039f, () =>
            {
                PuzzleFeedback.SetHaptics(!PuzzleFeedback.Haptics);
                MatchPreferences();
            }, false, 24).GetComponentInChildren<TMP_Text>();
#endif
            MatchPreferences();

            var close = Click(root, "Закрыть", .87f, .016f, .080f, .045f, Card, RequestClose);
            var closeImage = close.GetComponent<Image>();
            closeImage.sprite = DeloUlybki.City.CityIcons.Circle;
            closeImage.preserveAspect = true;
            Label(close, "×", 0, 0, 1, 1, 55, ink);
        }

        private Button DrawStoneButton(string name, string text, float x, float y, float w, float h,
            Action action, bool primary, int fontSize = 32)
        {
            var rect = Click(root, name, x, y, w, h, primary ? StoneButton : Card, action);
            var image = rect.GetComponent<Image>();
            image.sprite = matchPill != null ? matchPill : buttonShape;
            if (image.sprite != null)
            {
                image.type = Image.Type.Sliced;
            }
            if (!primary && matchPillOutline != null)
            {
                var outline = Fill(Box(rect, "Border", 0, 0, 1, 1), StoneBorder);
                outline.sprite = matchPillOutline;
                outline.type = Image.Type.Sliced;
            }

            var label = Label(rect, text, .055f, 0, .89f, 1, fontSize, primary ? Color.white : green);
            label.font = boldFont;
            label.fontSizeMin = 10;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return rect.GetComponent<Button>();
        }

        private void StonePicture(RectTransform parent, string name, int type, float x, float y, float w, float h)
        {
            var icon = Fill(Box(parent, name, x, y, w, h), Color.white);
            icon.sprite = StoneSprite(type);
            icon.preserveAspect = true;
        }

        private static Sprite StoneSprite(int type) => BureauStyle.Art("stone-" + MatchArt[type]);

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
            image.sprite = StoneSprite(type);
            if (type == Match3Game.CrossSmile)
            {
                Label(rect, "+", .69f, .03f, .3f, .3f, 35, Color.white);
            }
            return image;
        }

        private void MatchPreferences()
        {
            matchSoundIcon.sprite = PuzzleFeedback.Sound ? matchSoundOn : matchSoundOff;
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
            Report(shopOrder ? "match_shop" : "match_cafe");
            return victoryReceipt;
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
                matchStatus.text = "Лупик: перемешиваю камни";
                yield return AnimateMatchShuffle();
            }
            matchStatus.text = message.Length > 0 ? message : "Лупик: продолжай собирать нужные камни";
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
            MatchTone(combo >= 3 ? 3 : combo == 2 ? 5 : 2);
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
                matchSlots[cell].color = StoneSlot;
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
            if (match.Won)
            {
                MatchTone(4);
                PuzzleRules.Victory(root, regularFont, buttonShape, "Камни собраны!", reward);
                yield break;
            }
            var banner = Box(matchEffects, "MatchResult", .10f, .37f, .80f, .26f);
            Fill(banner, match.Won ? green : ink);
            var group = banner.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Label(banner, match.Won ? "Камни собраны!" : "Ходы закончились", .04f, .07f, .92f, .46f, 50, Color.white);
            Label(banner, match.Won ? (reward.Length > 0 ? reward : "Все нужные камни собраны") : "Попробуй ещё раз",
                .04f, .52f, .92f, .38f, 28, Color.white);
            MatchTone(match.Won ? 4 : 6);
            yield return MatchTween(.23f, t =>
            {
                group.alpha = t;
                banner.localScale = Vector3.one * (.8f + t * .2f);
            });
        }

        private void UpdateMatchCounters(int coffee, int bags, int score, float progress)
        {
            matchRose.text = coffee.ToString();
            matchPurple.text = bags.ToString();
            matchCollected.text = $"{Mathf.RoundToInt(progress * match.Goal)} / {match.Goal}";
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
                    i == match.Selected ? SelectedColor : StoneSlot;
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
                matchAnimation = StartCoroutine(AnimateMatchMove(shuffle, "Поле перемешалось", ""));
                return;
            }
            PaintMatchSlots();
            matchStatus.text = matchHint.Length == 1 ? "Нажми на «Улыбку»" : "Лупик: поменяй местами выделенные камни";
        }

        private void RestartMatch()
        {
            if (!matchBusy)
            {
                match.Reset();
                Draw();
            }
        }

        private void OnDisable()
        {
            BureauAudio.ClosePuzzle(this);
            StopMatchView();
        }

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
