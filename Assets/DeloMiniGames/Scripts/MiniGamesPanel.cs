using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeloMiniGames
{
    public enum MiniGameKind { HiddenObjects, Match3, Word }
    public sealed class MiniGameResult
    {
        public readonly MiniGameKind Kind;
        public readonly string TaskId;
        public readonly string CaseId;
        public MiniGameResult(MiniGameKind kind, string taskId, string caseId)
        { Kind = kind; TaskId = taskId; CaseId = caseId; }
    }

    // Attach to a RectTransform under the game's Canvas. No prefabs or third-party assets needed.
    public sealed class MiniGamesPanel : MonoBehaviour
    {
        [SerializeField] private Font font;
        [SerializeField] private string profileKey = "demo";
        public event Action<MiniGameResult> Completed;
        public event Action Closed;
        public event Action CloseRequested;

        private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private static readonly Color Ink = new Color32(33, 100, 69, 255);
        private static readonly Color Cream = new Color32(255, 249, 239, 255);
        private static readonly Color Green = new Color32(33, 166, 102, 255);
        private static readonly Color BoardGreen = new Color32(52, 99, 82, 255);
        private static readonly Color Pale = new Color32(227, 238, 222, 255);
        private static readonly Color Present = new Color32(254, 202, 80, 255);
        private static readonly Color Absent = new Color32(91, 107, 99, 255);

        private TMP_FontAsset cityFont;
        private Sprite buttonSprite;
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
        private bool citySession;
        private bool fixedPuzzle;
        private bool persistWord;
        private string wordProfile;
        private Graphic wordHintLabel;
        private Graphic[] wordInputLabels;

        public void Open(MiniGameKind game, string externalTaskId = "", int variant = 0)
        {
            citySession = false;
            cityFont = null;
            Open(game, externalTaskId, variant, null, profileKey);
        }

        public void OpenCity(MiniGameKind game, TMP_FontAsset cityFont, string puzzleId, string wordProfile,
            int variant = 0, Sprite buttonSprite = null)
        {
            citySession = true;
            this.cityFont = cityFont;
            this.buttonSprite = buttonSprite;
            Open(game, "", variant, puzzleId, wordProfile ?? profileKey);
        }

        private void Open(MiniGameKind game, string externalTaskId, int variant, string puzzleId, string wordProfile)
        {
            kind = game;
            taskId = externalTaskId;
            status = "";
            reported = false;
            fixedPuzzle = !string.IsNullOrEmpty(puzzleId);
            persistWord = !fixedPuzzle && !string.IsNullOrEmpty(wordProfile);
            this.wordProfile = wordProfile;
            if (kind == MiniGameKind.HiddenObjects)
            {
                HiddenContent content = Load<HiddenContent>("hidden_cases");
                hidden = new HiddenGame(content);
                int index = Math.Max(variant, 0) % content.cases.Length;
                if (fixedPuzzle)
                {
                    index = Array.FindIndex(content.cases, current => current.id == puzzleId);
                    if (index < 0) throw new ArgumentException("Unknown hidden-object case: " + puzzleId, nameof(puzzleId));
                }
                hidden.Open(index);
            }
            else if (kind == MiniGameKind.Match3)
            {
                if (fixedPuzzle && puzzleId != "match_shop" && puzzleId != "match_cafe")
                    throw new ArgumentException("Unknown Match3 case: " + puzzleId, nameof(puzzleId));
                shopOrder = fixedPuzzle ? puzzleId == "match_shop" : variant == 1;
                match = shopOrder ? new Match3Game(coffeeGoal: 4, bagGoal: 6) : new Match3Game();
            }
            else
            {
                DateTime today = DateTime.Today;
                wordDay = today.ToString("yyyy-MM-dd");
                WordContent content = Load<WordContent>("word_cases");
                word = new WordGame(content, today);
                if (persistWord)
                {
                    for (int i = 0; i < content.cases.Length; i++)
                    {
                        string saved = PlayerPrefs.GetString(WordKey(i), "");
                        if (saved.Length == 0) continue;
                        try { word.Restore(i, JsonUtility.FromJson<WordState>(saved)); }
                        catch (ArgumentException e) { Debug.LogWarning(e.Message); }
                    }
                }
                int index = word.DailyIndex;
                if (fixedPuzzle && puzzleId != "daily")
                {
                    index = Array.FindIndex(content.cases, current => current.id == puzzleId);
                    if (index < 0) throw new ArgumentException("Unknown word case: " + puzzleId, nameof(puzzleId));
                }
                word.Open(index);
            }
            highlighted = Array.Empty<int>();
            Draw();
            if (!citySession && kind == MiniGameKind.Word && word.Won && !string.IsNullOrEmpty(taskId))
                Report(word.Current.id);
        }

        private void RequestClose()
        {
            if (CloseRequested == null) Close();
            else CloseRequested.Invoke();
        }

        public void Close()
        {
            if (root == null) return;
            ClearRoot();
            if (kind == MiniGameKind.Word && persistWord) PlayerPrefs.Save();
            Closed?.Invoke();
        }

        private void Report(string caseId, bool redraw = false)
        {
            if (reported) return;
            reported = true;
            if (redraw) Draw();
            Completed?.Invoke(new MiniGameResult(kind, taskId, caseId));
        }

        private string WordKey(int index) =>
            "DeloMiniGames.Word." + wordProfile + "." + wordDay +
            "." + word.Content.cases[index].id;
        private void SaveWord()
        {
            if (!persistWord) return;
            PlayerPrefs.SetString(WordKey(word.Index), JsonUtility.ToJson(word.State));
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
        private Font GetFont()
        {
            if (font != null) return font;
            try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
            catch (ArgumentException) { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); }
            return font;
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
        private Graphic Label(RectTransform parent, string value, float x, float y, float w, float h,
            int size = 34, Color? color = null, TextAnchor align = TextAnchor.MiddleCenter)
        {
            RectTransform rect = Box(parent, "Text", x, y, w, h);
            if (cityFont != null)
            {
                var styled = rect.gameObject.AddComponent<TextMeshProUGUI>();
                styled.font = cityFont;
                styled.text = value;
                styled.fontSize = size / 2.5f;
                styled.fontSizeMin = 8f;
                styled.fontSizeMax = styled.fontSize;
                styled.enableAutoSizing = true;
                styled.color = color ?? Ink;
                styled.alignment = align == TextAnchor.MiddleLeft ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
                styled.raycastTarget = false;
                return styled;
            }
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = GetFont(); text.text = value; text.fontSize = size;
            text.resizeTextForBestFit = true; text.resizeTextMinSize = 8; text.resizeTextMaxSize = size;
            text.color = color ?? Ink; text.alignment = align; text.raycastTarget = false;
            return text;
        }

        private static void SetLabel(Graphic label, string value)
        {
            if (label is TMP_Text styled) styled.text = value;
            else ((Text)label).text = value;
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
            RectTransform button = Click(root, value, x, y, w, h, primary ? Ink : Pale, action);
            if (citySession && buttonSprite != null)
            {
                var image = button.GetComponent<Image>();
                image.sprite = buttonSprite;
                if (buttonSprite.border != Vector4.zero) image.type = Image.Type.Sliced;
            }
            Label(button, value, .025f, .03f, .95f, .94f, 33, primary ? Color.white : Ink);
        }
        private void ClearRoot()
        {
            if (root == null) return;
            root.gameObject.SetActive(false); Destroy(root.gameObject); root = null;
        }
        private void OnDestroy()
        {
            if (kind == MiniGameKind.Word && persistWord) PlayerPrefs.Save();
            foreach (Sprite sprite in sprites.Values) if (sprite != null) Destroy(sprite);
        }
        private void OnApplicationPause(bool paused)
        {
            if (paused && kind == MiniGameKind.Word && persistWord) PlayerPrefs.Save();
        }
        private void Draw()
        {
            ClearRoot();
            root = Box((RectTransform)transform, "MiniGame", 0, 0, 1, 1);
            var fitter = root.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 1080f / 1920f;
            Fill(root, Cream);
            Label(root, "Бюро улыбок", .04f, .015f, .61f, .045f, 43, Ink, TextAnchor.MiddleLeft);
            ButtonAt("Закрыть", .72f, .014f, .24f, .05f, RequestClose, false);
            if (kind == MiniGameKind.HiddenObjects) DrawHidden();
            else if (kind == MiniGameKind.Match3) DrawMatch();
            else DrawWord();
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
                Fill(tile, found ? Pale : Color.white);
                Picture(Box(tile, "Thumbnail", .13f, .035f, .74f, .64f), "find_" + id);
                Label(tile, (found ? "+ " : "") + hidden.Item(id).name, .03f, .68f, .94f, .31f, 27);
            }
            Label(root, status, .04f, .897f, .92f, .039f, 26);
            if (hidden.Returned && citySession)
            {
                ButtonAt("Продолжить", .18f, .94f, .64f, .048f, RequestClose);
                return;
            }
            string action = hidden.Returned ? "Следующий вызов" : hidden.Ready ? c.returnLabel : "Попросить подсказку";
            ButtonAt(action, .18f, .94f, .64f, .048f, HiddenAction);
        }

        private void HiddenAction()
        {
            if (hidden.Returned)
            {
                hidden.Next();
                reported = false;
                status = "";
                Draw();
                return;
            }
            if (!hidden.Ready)
            {
                status = hidden.Hint().tip;
                Draw();
                return;
            }
            if (hidden.Return())
            {
                status = "Вещи возвращены.";
                Draw();
                Report(hidden.Current.id);
            }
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
            Label(root, match.Coffee.ToString(), .23f, .315f, .15f, .055f, 42);
            Picture(Box(root, "Bag", .57f, .315f, .09f, .055f), "tile_bag");
            Label(root, match.Bags.ToString(), .67f, .315f, .15f, .055f, 42);
            RectTransform grid = Box(root, "Board", .04f, .378f, .92f, .5175f);
            Fill(grid, Green);
            string[] names = { "card", "wallet", "receipt", "coffee", "bag", "smile" };
            for (int i = 0; i < match.Board.Length; i++)
            {
                int cell = i;
                Color color = highlighted.Contains(cell) ? new Color32(210, 173, 89, 255) :
                    match.Selected == cell ? new Color32(130, 168, 83, 255) : BoardGreen;
                RectTransform tile = Click(grid, "Tile " + i, (i % 6) / 6f + .004f,
                    (i / 6) / 6f + .004f, 1f / 6 - .008f, 1f / 6 - .008f, color, () =>
                    {
                        if (match.Won) return;
                        highlighted = Array.Empty<int>(); status = match.Select(cell);
                        Draw();
                        if (match.Won) Report(shopOrder ? "match_shop" : "match_cafe");
                    });
                Picture(Box(tile, "Icon", .03f, .03f, .94f, .94f), "tile_" + names[match.Board[i]]);
            }
            Label(root, status.Length == 0 ? "Соберите три. Четыре создают «Улыбку»." : status,
                .04f, .897f, .92f, .04f, 29);
            if (match.Won && citySession)
            {
                ButtonAt("Продолжить", .18f, .94f, .64f, .048f, RequestClose);
                return;
            }
            ButtonAt("Подсказка", .04f, .94f, .43f, .047f, () =>
            {
                if (match.Won) return;
                highlighted = match.Hint(); status = highlighted.Length == 1 ?
                    "Нажмите на «Улыбку», чтобы собрать ряд." : "Поменяйте выделенные фишки."; Draw();
            }, false);
            ButtonAt("Новая игра", .53f, .94f, .43f, .047f, () =>
            { match.Reset(); reported = false; highlighted = Array.Empty<int>(); status = ""; Draw(); });
        }

        private Color MarkColor(LetterMark mark)
        {
            if (mark == LetterMark.Correct) return Ink;
            if (mark == LetterMark.Present) return Present;
            if (mark == LetterMark.Absent) return Absent;
            return Pale;
        }
        private void TypeWordLetter(string letter)
        {
            word.Input(letter);
            UpdateWordInput();
        }

        private void EraseWordLetter()
        {
            word.Backspace();
            UpdateWordInput();
        }

        private void UpdateWordInput()
        {
            status = "";
            SaveWord();
            SetLabel(wordHintLabel, WordHint());
            string input = word.State.input;
            for (int col = 0; col < wordInputLabels.Length; col++)
                SetLabel(wordInputLabels[col], col < input.Length ? input[col].ToString() : "");
        }

        private void RedrawWord()
        {
            status = "";
            SaveWord();
            Draw();
        }

        private void SubmitWord()
        {
            if (!word.Submit())
            {
                status = "Введите слово из " + word.Current.word.Length + " букв.";
                Draw();
                return;
            }
            if (word.Won)
            {
                status = "";
                SaveWord();
                Report(word.Current.id, redraw: true);
                return;
            }
            RedrawWord();
        }

        private void OpenWord(int index)
        {
            word.Open(index);
            reported = word.Won && string.IsNullOrEmpty(taskId) && !citySession;
            status = "";
            Draw();
            if (word.Won && !string.IsNullOrEmpty(taskId)) Report(word.Current.id);
        }

        private void DrawWord()
        {
            WordCase puzzle = word.Current;
            string mode = !fixedPuzzle && word.Index == word.DailyIndex ? "Дело дня" : "Шифр бюро";
            Label(root, mode, .04f, .075f, .92f, .043f, 44);
            Picture(Box(root, "Desk", .04f, .125f, .22f, .137f), "desk");
            Label(root, puzzle.title, .28f, .123f, .68f, .038f, 36, Ink, TextAnchor.MiddleLeft);
            string letter = word.Ended ? (word.Won ? "Шифр разгадан! " : "Ответ: " + puzzle.word + ". ") + puzzle.end : puzzle.letter;
            Label(root, letter, .28f, .166f, .68f, .122f, 31, Ink, TextAnchor.MiddleLeft);

            wordHintLabel = Label(root, WordHint(), .04f, .285f, .92f, .041f, 30);
            var known = DrawWordGrid(puzzle.word);
            Label(root, "+ на месте    ? в слове    - нет в слове", .04f, .715f, .92f, .035f, 27);
            if (!word.Ended)
            {
                DrawWordKeyboard(known);
                ButtonAt(word.State.hint ? "Скрыть" : "Подсказка", .03f, .893f, .3f, .047f, () =>
                {
                    word.State.hint = !word.State.hint;
                    RedrawWord();
                }, false);
                ButtonAt("Стереть", .35f, .893f, .3f, .047f, EraseWordLetter, false);
                ButtonAt("Проверить", .67f, .893f, .3f, .047f, SubmitWord);
            }

            DrawWordNavigation();
        }

        private string WordHint()
        {
            if (status.Length > 0) return status;
            return word.State.hint ? word.Current.hint : $"{word.Current.word.Length} букв, {WordGame.Attempts} попыток";
        }

        private Dictionary<char, LetterMark> DrawWordGrid(string answer)
        {
            int length = answer.Length;
            const float cellWidth = .135f;
            const float cellHeight = .064f;
            float startX = (1f - length * cellWidth) / 2f;
            var known = new Dictionary<char, LetterMark>();
            wordInputLabels = new Graphic[length];
            for (int row = 0; row < WordGame.Attempts; row++)
            {
                bool submitted = row < word.State.guesses.Count;
                bool editing = row == word.State.guesses.Count;
                string text = submitted ? word.State.guesses[row] : editing ? word.State.input : "";
                LetterMark[] marks = submitted ? WordGame.Grade(text, answer) : null;
                for (int col = 0; col < length; col++)
                {
                    LetterMark mark = submitted ? marks[col] : LetterMark.Unused;
                    string letter = col < text.Length ? text[col].ToString() : "";
                    RectTransform tile = Box(root, "Letter", startX + col * cellWidth, .327f + row * cellHeight,
                        cellWidth - .008f, cellHeight - .004f);
                    Color textColor = mark == LetterMark.Correct || mark == LetterMark.Absent ? Color.white : Ink;
                    Fill(tile, MarkColor(mark));
                    Graphic label = Label(tile, letter, 0, 0, 1, 1, 53, textColor);
                    if (editing) wordInputLabels[col] = label;
                    if (!submitted) continue;
                    string symbol = mark == LetterMark.Correct ? "+" : mark == LetterMark.Present ? "?" : "-";
                    Label(tile, symbol, .7f, .02f, .28f, .31f, 27, textColor);
                    char character = text[col];
                    if (!known.TryGetValue(character, out LetterMark old) || (int)mark > (int)old) known[character] = mark;
                }
            }
            return known;
        }

        private void DrawWordKeyboard(Dictionary<char, LetterMark> known)
        {
            string[] keys = { "ЙЦУКЕНГШЩЗХЪ", "ФЫВАПРОЛДЖЭ", "ЯЧСМИТЬБЮЁ" };
            for (int r = 0; r < keys.Length; r++)
            {
                const float width = .96f / 12f;
                float start = (1f - width * keys[r].Length) / 2f;
                for (int i = 0; i < keys[r].Length; i++)
                {
                    string letter = keys[r][i].ToString();
                    known.TryGetValue(WordGame.Normalize(letter)[0], out LetterMark mark);
                    RectTransform key = Click(root, "Key " + letter, start + i * width, .753f + r * .045f,
                        width - .003f, .043f, MarkColor(mark), () => TypeWordLetter(letter));
                    Color textColor = mark == LetterMark.Correct || mark == LetterMark.Absent ? Color.white : Ink;
                    Label(key, letter, 0, 0, 1, 1, 37, textColor);
                }
            }
        }

        private void DrawWordNavigation()
        {
            if (word.Won && citySession && (fixedPuzzle || reported))
            {
                ButtonAt("Продолжить", .18f, .94f, .64f, .048f, RequestClose);
                return;
            }
            if (fixedPuzzle)
            {
                if (word.Ended) ButtonAt("Попробовать снова", .18f, .94f, .64f, .048f, RetryWord);
                return;
            }
            ButtonAt("Другое письмо", .025f, .948f, .40f, .044f, () => OpenWord(word.Index + 1), false);
            ButtonAt("Дело дня", .44f, .948f, .29f, .044f, () => OpenWord(word.DailyIndex), false);
            ButtonAt("Заново", .745f, .948f, .23f, .044f, RetryWord, false);
        }

        private void RetryWord()
        {
            word.Reset();
            reported = false;
            RedrawWord();
        }
    }
}
