using System;
using System.Collections.Generic;
using DeloUlybki.UI.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeloMiniGames
{
    public enum MiniGameKind { HiddenObjects, Match3, Word, Quiz }
    public sealed class MiniGameResult
    {
        public readonly MiniGameKind Kind;
        public readonly string TaskId;
        public readonly string CaseId;
        public MiniGameResult(MiniGameKind kind, string taskId, string caseId)
        { Kind = kind; TaskId = taskId; CaseId = caseId; }
    }

    // Attach to a RectTransform under the game's Canvas. No prefabs or third-party assets needed.
    public sealed partial class MiniGamesPanel : MonoBehaviour
    {
        [SerializeField] private TMP_FontAsset regularFont;
        [SerializeField] private TMP_FontAsset boldFont;
        [SerializeField] private Sprite buttonShape;
        [SerializeField] private string profileKey = "demo";
        public event Action<MiniGameResult> Completed;
        public event Action Closed;
        public event Action CloseRequested;

        private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private readonly Color ink = BureauStyle.Ink;
        private readonly Color green = BureauStyle.Button;
        private readonly Color pale = BureauStyle.Mint;
        private RectTransform root;
        private MiniGameKind kind;
        private string taskId;
        private HiddenGame hidden;
        private Match3Game match;
        private WordGame word;
        private string status = "";
        private bool reported;
        private string wordDay;
        private bool shopOrder;

        public void Open(MiniGameKind game, string externalTaskId = "", int variant = 0, DateTime? day = null)
        {
            kind = game; taskId = externalTaskId; status = ""; reported = false;
            var viewport = (RectTransform)transform;
            var legacyFit = GetComponent<AspectRatioFitter>();
            if (legacyFit != null)
            {
                legacyFit.enabled = false;
            }
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = viewport.offsetMax = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            if (kind == MiniGameKind.HiddenObjects)
            {
                hidden = new HiddenGame(Load<HiddenContent>("hidden_cases"));
                if (variant == 1) hidden.Next();
            }
            else if (kind == MiniGameKind.Match3)
            {
                shopOrder = variant == 1;
                match = shopOrder ? new Match3Game(coffeeGoal: 4, bagGoal: 6) : new Match3Game();
            }
            else if (kind == MiniGameKind.Quiz)
            {
                ResetQuiz();
            }
            else
            {
                DateTime today = day ?? DateTime.Today;
                wordDay = today.ToString("yyyy-MM-dd");
                word = new WordGame(Load<WordContent>("word_cases"), today);
                for (int i = 0; i < word.Content.cases.Length; i++)
                {
                    string saved = PlayerPrefs.GetString(WordKey(i), "");
                    if (saved.Length > 0)
                    {
                        try
                        {
                            var restored = JsonUtility.FromJson<WordState>(saved);
                            bool cleaned = StripOldBonusTestInput(word.Content.cases[i], restored);
                            word.Restore(i, restored);
                            if (cleaned && ReferenceEquals(word.State, restored))
                            {
                                SaveWord();
                            }
                        }
                        catch (ArgumentException)
                        {
                            Debug.LogWarning("Не удалось восстановить партию словесной игры");
                        }
                    }
                }
                word.Open(word.DailyIndex);
            }
            BureauAudio.OpenPuzzle(this);
            Draw();
            ShowPuzzleRules();
            if (kind == MiniGameKind.Word && word.Won && !string.IsNullOrEmpty(taskId))
                Report(word.Current.id);
        }

        private void RequestClose()
        {
            if (CloseRequested == null) Close();
            else CloseRequested.Invoke();
        }

        public void Close()
        {
            BureauAudio.ClosePuzzle(this);
            ClearRoot();
            Closed?.Invoke();
        }

        private string victoryReceipt;

        private void Report(string caseId)
        {
            if (reported) return;
            reported = true;
            var manager = Ulybograd.Core.GameManager.Instance;
            int coins = manager?.Wallet.Balance ?? 0;
            int xp = manager?.XP ?? 0;
            var caseProgress = manager?.Investigations.ActiveInvestigation;
            int clues = caseProgress?.collectedClues.Count ?? 0;
            Completed?.Invoke(new MiniGameResult(kind, taskId, caseId));
            var lines = new List<string>();
            int addedCoins = (manager?.Wallet.Balance ?? coins) - coins;
            int addedXp = (manager?.XP ?? xp) - xp;
            if (addedCoins > 0) { lines.Add($"+{addedCoins} монет"); }
            if (addedXp > 0) { lines.Add($"+{addedXp} XP"); }
            if ((caseProgress?.collectedClues.Count ?? 0) > clues) { lines.Add("Новая улика"); }
            victoryReceipt = string.Join("   ·   ", lines);
        }

        private static bool StripOldBonusTestInput(WordCase puzzle, WordState state)
        {
            // Убираем известную тестовую попытку из старых сохранений письма «БОНУС»
            if (puzzle.id != "word_3" || puzzle.word != "БОНУС" || state == null)
            {
                return false;
            }

            const string testInput = "\u0413\u041E\u0412\u041D\u041E";
            bool changed = state.guesses?.RemoveAll(guess => guess == testInput) > 0;
            if (state.input == testInput)
            {
                state.input = "";
                changed = true;
            }
            return changed;
        }

        private string WordKey(int index) =>
            "DeloMiniGames.Word." + profileKey + "." + wordDay +
            "." + word.Content.cases[index].id;
        private void SaveWord()
        {
            PlayerPrefs.SetString(WordKey(word.Index), JsonUtility.ToJson(word.State));
            PlayerPrefs.Save();
        }
        private static T Load<T>(string resource)
        {
            TextAsset data = Resources.Load<TextAsset>("DeloMiniGames/" + resource);
            if (data == null) throw new InvalidOperationException("Missing content: " + resource);
            return JsonUtility.FromJson<T>(data.text);
        }
        private Sprite Art(string name)
        {
            if (sprites.TryGetValue(name, out Sprite sprite)) return sprite;
            Texture2D texture = Resources.Load<Texture2D>("DeloMiniGames/" + name);
            if (texture == null) throw new InvalidOperationException("Missing sprite: " + name);
            sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f));
            sprites.Add(name, sprite);
            return sprite;
        }
        // x/y/w/h are normalized in the parent, origin at top left.
        private static RectTransform Box(RectTransform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(x, 1f - y - h);
            rect.anchorMax = new Vector2(x + w, 1f - y);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }
        private Image Fill(RectTransform rect, Color color)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color; image.raycastTarget = false; return image;
        }
        private void Picture(RectTransform rect, string name)
        {
            Image image = Fill(rect, Color.white);
            image.sprite = Art(name); image.preserveAspect = true;
        }
        private TMP_Text Label(RectTransform parent, string value, float x, float y, float w, float h,
            int size = 34, Color? color = null, TextAnchor align = TextAnchor.MiddleCenter)
        {
            RectTransform rect = Box(parent, "Text", x, y, w, h);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = (size >= 40 ? boldFont : regularFont) ?? TMP_Settings.defaultFontAsset;
            text.text = value;
            text.fontSize = size * .9f;
            text.fontSizeMin = 15;
            text.fontSizeMax = text.fontSize;
            text.enableAutoSizing = true;
            text.color = color ?? ink;
            text.alignment = align == TextAnchor.MiddleLeft ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }
        private RectTransform Click(RectTransform parent, string name, float x, float y, float w, float h,
            Color color, Action action)
        {
            RectTransform rect = Box(parent, name, x, y, w, h);
            Image image = Fill(rect, color); image.raycastTarget = true;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() =>
            {
                action();
                BureauAudio.Play(BureauCue.Button);
            });
            return rect;
        }
        private Button ButtonAt(string value, float x, float y, float w, float h, Action action, bool primary = true)
        {
            RectTransform button = Click(root, value, x, y, w, h, primary ? green : pale, action);
            if (buttonShape != null)
            {
                var image = button.GetComponent<Image>();
                image.sprite = buttonShape;
                image.type = Image.Type.Sliced;
            }
            Label(button, value, .035f, .03f, .93f, .94f, 33, primary ? Color.white : ink);
            return button.GetComponent<Button>();
        }
        private void ClearRoot()
        {
            StopAllCoroutines();
            StopMatchView();
            rulesOverlay = null;
            if (root == null) return;
            root.gameObject.SetActive(false); Destroy(root.gameObject); root = null;
        }
        private void OnDestroy()
        {
            foreach (Sprite sprite in sprites.Values) if (sprite != null) Destroy(sprite);
        }
        private void Draw()
        {
            ClearRoot();
            root = Box((RectTransform)transform, "MiniGame", 0, 0, 1, 1);
            Fill(root, Color.white).sprite = BureauStyle.Art("s3-paper");
            if (kind == MiniGameKind.Match3)
            {
                DrawStoneHeader();
            }
            else
            {
                DrawPuzzleHeader();
                ButtonAt("Закрыть", .72f, .014f, .24f, .05f, RequestClose, false);
            }
            switch (kind)
            {
                case MiniGameKind.HiddenObjects: DrawHidden(); break;
                case MiniGameKind.Match3: DrawMatch(); break;
                case MiniGameKind.Quiz: DrawQuiz(); break;
                default: DrawWord(); break;
            }
        }

    }
}
