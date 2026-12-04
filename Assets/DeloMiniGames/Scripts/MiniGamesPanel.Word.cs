using System.Collections;
using System.Collections.Generic;
using DeloUlybki.UI.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeloMiniGames
{
    public sealed partial class MiniGamesPanel
    {
        private readonly Dictionary<string, (Image Image, TMP_Text Label)> wordKeys = new();
        private Image[,] wordFaces;
        private TMP_Text[,] wordLetters, wordMarks;
        private RectTransform[] wordRows;
        private TMP_Text wordCaption, wordReaction;
        private Image wordLupik;
        private Coroutine wordKeyPulse, wordShake;
        private RectTransform pulsingKey;
        private bool wordRevealing;

        private Color MarkColor(LetterMark mark) => mark switch
        {
            LetterMark.Correct => green,
            LetterMark.Present => new Color32(218, 179, 95, 255),
            LetterMark.Absent => new Color32(109, 128, 120, 255),
            _ => SoftGreen
        };

        private Color MarkInk(LetterMark mark) =>
            mark == LetterMark.Correct || mark == LetterMark.Absent ? Color.white : ink;

        private void Key(string key)
        {
            if (word.Ended || wordRevealing || RulesOpen)
            {
                return;
            }
            if (wordKeys.TryGetValue(key, out var visual))
            {
                PulseWordKey(visual.Image.rectTransform);
            }
            if (key == "ВВОД")
            {
                if (!word.Submit())
                {
                    WordInputError("Введи " + word.Current.word.Length + " букв.");
                    return;
                }
                SaveWord();
                int row = word.State.guesses.Count - 1;
                wordRevealing = true;
                SetWordControls(false);
                if (word.Won)
                {
                    Report(word.Current.id);
                }
                StartCoroutine(RevealWord(row, WordGame.Grade(word.State.guesses[row], word.Current.word)));
                return;
            }

            int before = word.State.input.Length;
            if (key == "СТЕР")
            {
                word.Backspace();
            }
            else
            {
                word.Input(key);
                if (word.State.input.Length == before)
                {
                    WordInputError("Строка заполнена. Проверь слово или сотри букву.");
                    return;
                }
            }
            PuzzleFeedback.For(this).Play(0, PuzzleAudioGroup.Words);
            PaintWordDraft();
            RefreshWordText();
            SaveWord();
        }

        private void PulseWordKey(RectTransform target)
        {
            if (wordKeyPulse != null)
            {
                StopCoroutine(wordKeyPulse);
            }
            if (pulsingKey != null)
            {
                pulsingKey.localScale = Vector3.one;
            }
            pulsingKey = target;
            wordKeyPulse = StartCoroutine(Pop(target, .91f, .13f));
        }

        private void WordInputError(string message)
        {
            wordReaction.text = message;
            SetMood(wordLupik, "surprised");
            PuzzleFeedback.For(this).Play(1, PuzzleAudioGroup.Words);
            PuzzleFeedback.Buzz();
            var row = wordRows[word.State.guesses.Count];
            if (wordShake != null)
            {
                StopCoroutine(wordShake);
            }
            wordShake = StartCoroutine(PuzzleFeedback.Tween(.23f, t =>
                row.anchoredPosition = Vector2.right * (Mathf.Sin(t * Mathf.PI * 5) * (1 - t) * 17)));
        }

        private IEnumerator RevealWord(int row, LetterMark[] marks)
        {
            if (wordShake != null)
            {
                StopCoroutine(wordShake);
            }
            wordRows[row].anchoredPosition = Vector2.zero;
            bool reduced = PuzzleFeedback.ReducedMotion;
            for (int col = 0; col < marks.Length; col++)
            {
                var tile = wordFaces[row, col].rectTransform;
                if (!reduced)
                {
                    yield return PuzzleFeedback.Tween(.047f, t => tile.localScale = new Vector3(1, Mathf.Lerp(1, .08f, t), 1));
                }
                PaintWordCell(row, col, word.State.guesses[row][col].ToString(), marks[col]);
                if (!reduced)
                {
                    yield return PuzzleFeedback.Tween(.06f, t => tile.localScale = new Vector3(1, Mathf.Lerp(.08f, 1, t), 1));
                }
            }
            wordRevealing = false;
            RefreshWordKeys();
            SetWordControls(true);
            RefreshWordText();
            PuzzleFeedback.For(this).Play(word.Won ? 4 : 2, PuzzleAudioGroup.Words);
            if (word.Won)
            {
                PuzzleFeedback.Buzz();
                PuzzleRules.Victory(root, regularFont, buttonShape, "Шифр раскрыт!", victoryReceipt);
            }
        }

        private void OpenWord(int index)
        {
            word.Open(index);
            reported = word.Won && string.IsNullOrEmpty(taskId);
            Draw();
            if (word.Won && !string.IsNullOrEmpty(taskId))
            {
                Report(word.Current.id);
            }
        }

        private void DrawWord()
        {
            var c = word.Current;
            wordRevealing = false;
            pulsingKey = null;
            wordKeyPulse = wordShake = null;
            wordKeys.Clear();
            Label(root, word.Index == word.DailyIndex ? "ДЕЛО ДНЯ · ЗАПИСКА СВИДЕТЕЛЯ" : "АРХИВ · ЗАПИСКА СВИДЕТЕЛЯ",
                .055f, .084f, .89f, .022f, 24, Muted, TextAnchor.MiddleLeft);
            Label(root, "Словесный шифр", .055f, .107f, .89f, .055f, 58, ink, TextAnchor.MiddleLeft);
            var theme = PaperCard(root, "WordTheme", .05f, .168f, .90f, .138f, Card);
            Label(theme, c.title, .04f, .06f, .92f, .26f, 31, green, TextAnchor.MiddleLeft);
            wordCaption = Label(theme, "", .04f, .34f, .92f, .57f, 30, ink, TextAnchor.MiddleLeft);

            var board = PaperCard(root, "WordBoard", .05f, .319f, .90f, .335f, Card);
            Label(board, c.word.Length + " букв · 6 попыток", .05f, .018f, .90f, .095f, 25, green, TextAnchor.MiddleLeft);
            int length = c.word.Length;
            wordFaces = new Image[WordGame.Attempts, length];
            wordLetters = new TMP_Text[WordGame.Attempts, length];
            wordMarks = new TMP_Text[WordGame.Attempts, length];
            wordRows = new RectTransform[WordGame.Attempts];
            for (int row = 0; row < WordGame.Attempts; row++)
            {
                var line = Box(board, "WordRow " + row, .06f, .13f + row * .139f, .88f, .125f);
                wordRows[row] = line;
                bool submitted = row < word.State.guesses.Count;
                string value = submitted ? word.State.guesses[row] : row == word.State.guesses.Count ? word.State.input : "";
                var marks = submitted ? WordGame.Grade(value, c.word) : new LetterMark[length];
                float tile = Mathf.Min(.19f, .94f / length);
                for (int col = 0; col < length; col++)
                {
                    var cell = Box(line, "Letter", (1 - tile * length) * .5f + col * tile, 0, tile - .012f, 1);
                    wordFaces[row, col] = Rounded(cell, SoftGreen);
                    wordLetters[row, col] = Label(cell, "", 0, 0, 1, 1, 46);
                    wordMarks[row, col] = Label(cell, "", .70f, .03f, .27f, .33f, 23);
                    PaintWordCell(row, col, col < value.Length ? value[col].ToString() : "", marks[col]);
                }
            }

            string[] keys = { "ЙЦУКЕНГШЩ", "ЗХЪФЫВАП", "РОЛДЖЭЯЧ", "СМИТЬБЮЁ" };
            for (int row = 0; row < keys.Length; row++)
            {
                float width = .96f / keys[row].Length;
                for (int col = 0; col < keys[row].Length; col++)
                {
                    string k = keys[row][col].ToString();
                    var button = Click(root, "Key " + k, .02f + col * width, .664f + row * .049f, width - .005f, .045f,
                        SoftGreen, () => Key(k));
                    var image = button.GetComponent<Image>();
                    if (buttonShape != null)
                    {
                        image.sprite = buttonShape;
                        image.type = Image.Type.Sliced;
                    }
                    wordKeys[k] = (image, Label(button, k, 0, 0, 1, 1, 36));
                }
            }
            var submit = ButtonAt("Ввод", .04f, .864f, .43f, .049f, () => Key("ВВОД"));
            var erase = ButtonAt("Стереть", .49f, .864f, .24f, .049f, () => Key("СТЕР"), false);
            wordKeys["ВВОД"] = (submit.image, submit.GetComponentInChildren<TMP_Text>());
            wordKeys["СТЕР"] = (erase.image, erase.GetComponentInChildren<TMP_Text>());
            ButtonAt(word.State.hint ? "Скрыть" : "Подсказка", .75f, .864f, .21f, .049f, () =>
            {
                word.State.hint = !word.State.hint;
                SaveWord();
                Draw();
            }, false);
            wordLupik = Lupik(root, .045f, .914f, .10f, .038f, "thinking");
            wordReaction = Label(root, "", .155f, .913f, .805f, .037f, 24, Muted, TextAnchor.MiddleLeft);
            ButtonAt("Другое письмо", .04f, .953f, .32f, .044f, () => OpenWord(word.Index + 1), false);
            ButtonAt("Дело дня", .37f, .953f, .27f, .044f, () => OpenWord(word.DailyIndex), false);
            ButtonAt("Новая партия", .65f, .953f, .31f, .044f, () =>
            {
                word.Reset();
                PlayerPrefs.DeleteKey(WordKey(word.Index));
                PlayerPrefs.Save();
                reported = false;
                Draw();
            }, false);
            RefreshWordKeys();
            RefreshWordText();
            SetWordControls(true);
        }

        private void SetWordControls(bool ready)
        {
            foreach (Transform child in root)
            {
                if (child.name != "Закрыть" && child.TryGetComponent(out Button button))
                {
                    button.interactable = ready;
                }
            }
            foreach (var key in wordKeys.Values)
            {
                key.Image.GetComponent<Button>().interactable = ready && !word.Ended;
            }
        }

        private void PaintWordDraft()
        {
            int row = word.State.guesses.Count;
            for (int col = 0; col < word.Current.word.Length; col++)
            {
                PaintWordCell(row, col, col < word.State.input.Length ? word.State.input[col].ToString() : "", LetterMark.Unused);
            }
        }

        private void PaintWordCell(int row, int col, string letter, LetterMark mark)
        {
            wordFaces[row, col].color = letter.Length > 0 && mark == LetterMark.Unused ? pale : MarkColor(mark);
            wordLetters[row, col].text = letter;
            wordLetters[row, col].color = MarkInk(mark);
            wordMarks[row, col].text = mark == LetterMark.Correct ? "+" :
                mark == LetterMark.Present ? "~" : mark == LetterMark.Absent ? "·" : "";
            wordMarks[row, col].color = MarkInk(mark);
        }

        private void RefreshWordKeys()
        {
            var known = new Dictionary<char, LetterMark>();
            foreach (string guess in word.State.guesses)
            {
                var marks = WordGame.Grade(guess, word.Current.word);
                for (int i = 0; i < marks.Length; i++)
                {
                    if (!known.TryGetValue(guess[i], out var previous) || marks[i] > previous)
                    {
                        known[guess[i]] = marks[i];
                    }
                }
            }
            foreach (var pair in wordKeys)
            {
                if (pair.Key.Length == 1)
                {
                    known.TryGetValue(WordGame.Normalize(pair.Key)[0], out LetterMark mark);
                    pair.Value.Image.color = MarkColor(mark);
                    pair.Value.Label.color = MarkInk(mark);
                }
            }
        }

        private void RefreshWordText()
        {
            wordCaption.text = word.Ended ? word.Current.end : word.Current.letter;
            wordReaction.text = word.Won ? "Шифр раскрыт!" : word.Ended ? "Ответ: " + word.Current.word :
                word.State.hint ? word.Current.hint : "Лупик: обрати внимание на подсказку в письме.";
            SetMood(wordLupik, word.Won ? "happy" : word.Ended ? "surprised" : word.State.hint ? "confident" : "thinking");
        }
    }
}
