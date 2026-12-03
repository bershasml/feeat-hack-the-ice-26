using System;
using System.Collections.Generic;
using System.Linq;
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
        private readonly Color cream = BureauStyle.Cream;
        private readonly Color green = BureauStyle.Button;
        private readonly Color boardGreen = new Color32(52, 99, 82, 255);
        private readonly Color pale = BureauStyle.Mint;
        private RectTransform root;
        private MiniGameKind kind;
        private string taskId;
        private HiddenGame hidden;
        private Match3Game match;
        private WordGame word;
        private int[] highlighted = new int[0];
        private string status = "";
        private bool reported;
        private string wordDay;
        private bool shopOrder;

        public void Open(MiniGameKind game, string externalTaskId = "", int variant = 0, DateTime? day = null)
        {
            kind = game; taskId = externalTaskId; status = ""; reported = false;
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
            highlighted = new int[0];
            Draw();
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
            ClearRoot();
            Closed?.Invoke();
        }

        private void Report(string caseId)
        {
            if (reported) return;
            reported = true;
            Completed?.Invoke(new MiniGameResult(kind, taskId, caseId));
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
            button.onClick.AddListener(() => action());
            return rect;
        }
        private void ButtonAt(string value, float x, float y, float w, float h, Action action, bool primary = true)
        {
            RectTransform button = Click(root, value, x, y, w, h, primary ? green : pale, action);
            if (buttonShape != null)
            {
                var image = button.GetComponent<Image>();
                image.sprite = buttonShape;
                image.type = Image.Type.Sliced;
            }
            Label(button, value, .035f, .03f, .93f, .94f, 33, primary ? Color.white : ink);
        }
        private void ClearRoot()
        {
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
            var fitter = root.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 1080f / 1920f;
            Fill(root, cream);
            var logo = Fill(Box(root, "BureauLogo", .04f, .009f, .34f, .06f), Color.white);
            logo.sprite = BureauStyle.Art("bureau-logo");
            logo.preserveAspect = true;
            ButtonAt("Закрыть", .72f, .014f, .24f, .05f, RequestClose, false);
            switch (kind)
            {
                case MiniGameKind.HiddenObjects: DrawHidden(); break;
                case MiniGameKind.Match3: DrawMatch(); break;
                case MiniGameKind.Quiz: DrawQuiz(); break;
                default: DrawWord(); break;
            }
        }

        private void DrawHidden()
        {
            var c = hidden.Current;
            Label(root, c.title, .04f, .073f, .92f, .048f, 47);
            Label(root, hidden.Returned ? c.ending : c.request, .04f, .125f, .92f, .115f, 34);
            // 0.92 * 1080 = 0.5175 * 1920: exact square, no letterboxing.
            RectTransform scene = Box(root, "Cafe", .04f, .245f, .92f, .5175f);
            Picture(scene, "cafe");
            foreach (string id in c.targets)
            {
                HiddenItem item = hidden.Item(id);
                bool found = hidden.Found.Contains(id);
                bool hint = hidden.HintCount > 1 && hidden.NextTarget == id;
                Color tint = found ? new Color(0.7f, 1f, .4f, .24f) :
                    hint ? new Color(1f, .9f, .4f, .5f) : Color.clear;
                RectTransform target = Click(scene, item.id, (item.x - item.w / 2) / 100f,
                    (item.y - item.h / 2) / 100f, item.w / 100f, item.h / 100f, tint, () =>
                    {
                        if (hidden.Find(id)) { status = hidden.Ready ? "Все вещи найдены!" : "Найдено: " + item.name; Draw(); }
                    });
                if (found) Label(target, "+", .05f, 0, .9f, 1, 38, Color.white);
            }
            Label(root, "Найдено " + hidden.Found.Count + " / " + c.targets.Length, .04f, .768f, .92f, .027f, 29);
            for (int i = 0; i < c.targets.Length; i++)
            {
                string id = c.targets[i]; bool found = hidden.Found.Contains(id);
                float x = .04f + i * .31f;
                RectTransform tile = Box(root, "Target " + id, x, .798f, .29f, .095f);
                Fill(tile, found ? pale : Color.white);
                Picture(Box(tile, "Thumbnail", .13f, .035f, .74f, .64f), "find_" + id);
                Label(tile, (found ? "+ " : "") + hidden.Item(id).name, 0, .68f, 1, .31f, 24);
            }
            Label(root, status, .04f, .897f, .92f, .039f, 26);
            string action = hidden.Returned ? "Следующий вызов" : hidden.Ready ? c.returnLabel : "Попросить подсказку";
            ButtonAt(action, .18f, .94f, .64f, .047f, () =>
            {
                if (hidden.Returned)
                { hidden.Next(); reported = false; status = ""; }
                else if (hidden.Ready)
                {
                    if (hidden.Return()) { status = "Дело закрыто. Вещи возвращены."; Draw(); Report(c.id); return; }
                }
                else { HiddenItem item = hidden.Hint(); status = item.tip; }
                Draw();
            });
        }

        private void DrawMatch()
        {
            Label(root, "Витрина", .04f, .08f, .92f, .06f, 56);
            Picture(Box(root, "Cafe", .04f, .145f, .29f, .16f), "cafe");
            string message = shopOrder
                ? (match.Won ? "Заказ для витрины собран. Спасибо за помощь!" : "Соберите кофе и пакеты для витрины магазина.")
                : (match.Won ? "Кафе открыто! Спасибо за помощь. На поддерживающей кассе можно платить улыбкой, если сервис подключён."
                    : "Скоро открываемся! Соберите кофе и пакеты для гостей.");
            Label(root, message, .36f, .15f, .60f, .15f, 34);
            Picture(Box(root, "Coffee", .13f, .315f, .09f, .055f), "tile_coffee");
            Label(root, match.Coffee == 0 ? "+" : match.Coffee.ToString(), .23f, .315f, .15f, .055f, 42);
            Picture(Box(root, "Bag", .57f, .315f, .09f, .055f), "tile_bag");
            Label(root, match.Bags == 0 ? "+" : match.Bags.ToString(), .67f, .315f, .15f, .055f, 42);
            RectTransform grid = Box(root, "Board", .04f, .378f, .92f, .5175f);
            Fill(grid, green);
            string[] names = { "card", "wallet", "receipt", "coffee", "bag", "smile" };
            for (int i = 0; i < match.Board.Length; i++)
            {
                int cell = i;
                Color color = highlighted.Contains(cell) ? new Color32(210, 173, 89, 255) :
                    match.Selected == cell ? new Color32(130, 168, 83, 255) : boardGreen;
                RectTransform tile = Click(grid, "Tile " + i, (i % 6) / 6f + .004f,
                    (i / 6) / 6f + .004f, 1f / 6 - .008f, 1f / 6 - .008f, color, () =>
                    {
                        if (match.Won) return;
                        highlighted = new int[0]; status = match.Select(cell);
                        Draw();
                        if (match.Won) Report(shopOrder ? "match_shop" : "match_cafe");
                    });
                Picture(Box(tile, "Icon", .03f, .03f, .94f, .94f), "tile_" + names[match.Board[i]]);
            }
            Label(root, status.Length == 0 ? "Соберите три. Четыре создают «Улыбку»." : status,
                .04f, .897f, .92f, .04f, 29);
            ButtonAt("Подсказка", .04f, .94f, .43f, .047f, () =>
            {
                if (match.Won) return;
                highlighted = match.Hint(); status = highlighted.Length == 1 ?
                    "Нажмите на «Улыбку», чтобы собрать ряд." : "Поменяйте выделенные фишки."; Draw();
            }, false);
            ButtonAt("Новая игра", .53f, .94f, .43f, .047f, () =>
            { match.Reset(); reported = false; highlighted = new int[0]; status = ""; Draw(); });
        }

        private Color MarkColor(LetterMark mark)
        {
            if (mark == LetterMark.Correct) return green;
            if (mark == LetterMark.Present) return new Color32(213, 171, 75, 255);
            if (mark == LetterMark.Absent) return new Color32(131, 145, 138, 255);
            return pale;
        }
        private void Key(string key)
        {
            if (word.Ended) return;
            if (key == "СТЕР") word.Backspace();
            else if (key == "ВВОД")
            {
                if (!word.Submit()) { status = "Нужно ввести " + word.Current.word.Length + " букв."; Draw(); return; }
            }
            else word.Input(key);
            status = ""; SaveWord(); Draw();
            if (word.Won) Report(word.Current.id);
        }
        private void OpenWord(int index)
        {
            word.Open(index); reported = word.Won && string.IsNullOrEmpty(taskId); status = ""; Draw();
            if (word.Won && !string.IsNullOrEmpty(taskId)) Report(word.Current.id);
        }
        private void DrawWord()
        {
            var c = word.Current;
            Label(root, "Шифр бюро · " + (word.Index == word.DailyIndex ? "Дело дня" : "Письмо"), .04f, .078f, .92f, .044f, 40);
            Picture(Box(root, "Desk", .04f, .13f, .22f, .115f), "desk");
            Label(root, c.title, .28f, .125f, .68f, .045f, 34, ink, TextAnchor.MiddleLeft);
            Label(root, word.Ended ? (word.Won ? "Дело раскрыто! " : "Ответ: " + c.word + ". ") + c.end :
                c.letter, .28f, .167f, .68f, .112f, 31, ink, TextAnchor.MiddleLeft);
            ButtonAt(word.State.hint ? "Скрыть" : "Подсказка", .04f, .246f, .22f, .045f, () =>
            { word.State.hint = !word.State.hint; SaveWord(); Draw(); }, false);
            Label(root, status.Length > 0 ? status : word.State.hint ? c.hint : c.word.Length + " букв · 6 попыток", .04f, .304f, .92f, .038f, 28);
            int len = c.word.Length;
            float cellW = .128f, cellH = .054f, startX = (1f - len * cellW) / 2f;
            var known = new Dictionary<char, LetterMark>();
            for (int row = 0; row < 6; row++)
            {
                bool submitted = row < word.State.guesses.Count;
                string text = submitted ? word.State.guesses[row] : row == word.State.guesses.Count ? word.State.input : "";
                LetterMark[] marks = submitted ? WordGame.Grade(text, c.word) : new LetterMark[len];
                for (int col = 0; col < len; col++)
                {
                    LetterMark mark = marks[col];
                    string letter = col < text.Length ? text[col].ToString() : "";
                    RectTransform tile = Box(root, "Letter", startX + col * cellW, .35f + row * cellH,
                        cellW - .008f, cellH - .004f);
                    Fill(tile, MarkColor(mark));
                    Label(tile, letter, 0, 0, 1, 1, 48, mark == LetterMark.Correct || mark == LetterMark.Absent ? Color.white : ink);
                    if (mark != LetterMark.Unused)
                    {
                        Label(tile, mark == LetterMark.Correct ? "+" : mark == LetterMark.Present ? "~" : "·", .7f, 0, .28f, .25f, 21);
                        char ch = text[col]; if (!known.TryGetValue(ch, out LetterMark old) || (int)mark > (int)old) known[ch] = mark;
                    }
                }
            }
            string[][] keys =
            {
                "Й Ц У К Е Н Г Ш Щ".Split(' '),
                "З Х Ъ Ф Ы В А П".Split(' '),
                "Р О Л Д Ж Э Я Ч".Split(' '),
                "С М И Т Ь Б Ю Ё".Split(' ')
            };
            for (int r = 0; r < keys.Length; r++)
            {
                float width = .96f / keys[r].Length;
                for (int i = 0; i < keys[r].Length; i++)
                {
                    string k = keys[r][i], normalized = WordGame.Normalize(k);
                    LetterMark mark = normalized.Length == 1 && known.TryGetValue(normalized[0], out LetterMark km) ? km : LetterMark.Unused;
                    RectTransform key = Click(root, "Key " + k, .02f + i * width, .681f + r * .053f, width - .003f, .05f, MarkColor(mark), () => Key(k));
                    TMP_Text keyLabel = Label(key, k, 0, 0, 1, 1, k.Length > 1 ? 21 : 28,
                        mark == LetterMark.Correct || mark == LetterMark.Absent ? Color.white : ink);
                    keyLabel.textWrappingMode = TextWrappingModes.NoWrap;
                    keyLabel.fontSizeMin = 9;
                }
            }
            ButtonAt("Ввод", .02f, .891f, .45f, .055f, () => Key("ВВОД"));
            ButtonAt("Стереть", .53f, .891f, .45f, .055f, () => Key("СТЕР"), false);
            ButtonAt("Другое письмо", .025f, .95f, .40f, .047f, () => OpenWord(word.Index + 1));
            ButtonAt("Дело дня", .44f, .95f, .29f, .047f, () => OpenWord(word.DailyIndex), false);
            ButtonAt("Новая партия", .745f, .95f, .23f, .047f, () =>
            { word.Reset(); PlayerPrefs.DeleteKey(WordKey(word.Index)); PlayerPrefs.Save(); reported = false; status = ""; Draw(); }, false);
        }
    }
}
