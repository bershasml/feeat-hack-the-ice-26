using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DeloUlybki.City
{
    /// <summary>
    /// Обучение для новичков: затемнение с «окном» вокруг нужного элемента и подсказка от Лупика.
    /// Показывается один раз (SettingsPrefs.TutorialDone), повтор — из настроек (StartTutorial).
    /// </summary>
    public sealed partial class UIManager
    {
        private const string MascotName = "Лупик";
        private static readonly Color TutorialDim = new Color(0.06f, 0.18f, 0.12f, 0.78f);

        private sealed class TutorialStep
        {
            public string Title;
            public string Text;
            public string Button;                 // null — кнопки нет (шаг закрывается нажатием на подсвеченный элемент)
            public Func<RectTransform> Target;    // что подсветить; null — без подсветки
            public bool Mascot;                   // показывать Лупика
            public bool PassThrough;              // нажатие на подсвеченный элемент проходит насквозь
        }

        private TutorialStep[] tutorialSteps;
        private RectTransform tutorialRoot;
        private Coroutine tutorialRoutine;
        private int tutorialIndex;
        private Button hookedButton;
        private UnityAction tutorialHook;

        private TutorialStep[] BuildTutorialSteps() => new[]
        {
            new TutorialStep
            {
                Title = "Привет! Я " + MascotName + "!",
                Text = "Добро пожаловать в «Бюро улыбок»! Давай я покажу, как тут всё работает?",
                Button = "Конечно!", Mascot = true
            },
            new TutorialStep
            {
                Title = "Здесь находится главное меню!",
                Text = "С помощью этих кнопок ты можешь переходить между разделами игры: главная, дела, карта, команда и профиль.",
                Button = "Понятно!", Target = () => nav
            },
            new TutorialStep
            {
                Title = "Это карта города!",
                Text = "Здесь ты найдёшь новые расследования и интересные места. Выбирай, куда отправиться дальше!",
                Button = "Отлично!", Target = () => nav.Find("Tab_2") as RectTransform
            },
            new TutorialStep
            {
                Title = "Твой уровень и прогресс!",
                Text = "Здесь отображается твой уровень и количество опыта. За прохождение расследований и решение головоломок ты будешь получать XP и развиваться как детектив.",
                Button = "Давай начнём!", Target = () => page.Find("Level") as RectTransform
            },
            new TutorialStep
            {
                Title = "Готово!",
                Text = "Теперь ты знаешь самое главное. Давай начнём твоё первое расследование!",
                Button = null, Mascot = true, PassThrough = true,
                Target = () => page.Find("DailyCase/Go") as RectTransform
            }
        };

        // Запуск при первом входе на главную
        private void TryStartTutorial(bool force = false)
        {
            if (SettingsPrefs.TutorialDone || tutorialRoutine != null || tutorialRoot != null) return;
            if (!isActiveAndEnabled || view == ScreenView.Onboarding) return;
            tutorialRoutine = StartCoroutine(TutorialRoutine(force));
        }

        // Повторный показ (кнопка в настройках)
        private void StartTutorial()
        {
            SettingsPrefs.TutorialDone = false;
            TryStartTutorial(true);
        }

        private IEnumerator TutorialRoutine(bool force)
        {
            yield return null;
            for (int i = 0; i < 90 && !CanNavigate; i++) yield return null;
            // Без запроса из настроек показываем обучение только если игрок всё ещё на главной
            if (view == ScreenView.Onboarding || (!force && view != ScreenView.Home))
            {
                tutorialRoutine = null;
                yield break;
            }
            if (view != ScreenView.Home) SetView(ScreenView.Home);
            yield return null;
            Canvas.ForceUpdateCanvases();
            page.anchoredPosition = Vector2.zero;
            tutorialIndex = 0;
            ShowTutorialStep();
            tutorialRoutine = null;
        }

        private void StopTutorial()
        {
            tutorialRoutine = null;
            UnhookTutorialButton();
            if (tutorialRoot != null) Destroy(tutorialRoot.gameObject);
            tutorialRoot = null;
        }

        private void FinishTutorial()
        {
            SettingsPrefs.TutorialDone = true;
            StopTutorial();
        }

        private void NextTutorialStep()
        {
            tutorialIndex++;
            ShowTutorialStep();
        }

        private void UnhookTutorialButton()
        {
            if (hookedButton != null && tutorialHook != null) hookedButton.onClick.RemoveListener(tutorialHook);
            hookedButton = null;
            tutorialHook = null;
        }

        private void ShowTutorialStep()
        {
            UnhookTutorialButton();
            if (tutorialSteps == null) tutorialSteps = BuildTutorialSteps();
            if (tutorialIndex >= tutorialSteps.Length) { FinishTutorial(); return; }
            var step = tutorialSteps[tutorialIndex];
            bool last = tutorialIndex == tutorialSteps.Length - 1;

            if (tutorialRoot == null)
            {
                tutorialRoot = CityUiKit.Rect("Tutorial", root);
                CityUiKit.Stretch(tutorialRoot);
            }
            for (int i = tutorialRoot.childCount - 1; i >= 0; i--)
            {
                var child = tutorialRoot.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            tutorialRoot.SetAsLastSibling();
            Canvas.ForceUpdateCanvases();

            float width = tutorialRoot.rect.width;
            float height = tutorialRoot.rect.height;

            // «Окно» вокруг подсвеченного элемента (в координатах от левого верхнего угла)
            RectTransform target = step.Target != null ? step.Target() : null;
            bool hasHole = target != null && target.gameObject.activeInHierarchy;
            Rect hole = default;
            if (hasHole) hole = HoleOf(target, 6f, width, height);

            if (!hasHole)
            {
                Dim(0, 0, width, height);
            }
            else
            {
                Dim(0, 0, width, hole.yMin);
                Dim(0, hole.yMax, width, height - hole.yMax);
                Dim(0, hole.yMin, hole.xMin, hole.height);
                Dim(hole.xMax, hole.yMin, width - hole.xMax, hole.height);
                if (!step.PassThrough)
                {
                    var blocker = At(tutorialRoot, "Blocker", hole.xMin, hole.yMin, hole.width, hole.height);
                    CityUiKit.Image(blocker, new Color(1, 1, 1, 0), null, true);
                }
                var frame = At(tutorialRoot, "Frame", hole.xMin, hole.yMin, hole.width, hole.height);
                kit.Box(frame, new Color(1, 1, 1, 0), true);
            }

            // Последний шаг закрывается нажатием на подсвеченную кнопку; если её нет — показываем свою
            Button passButton = null;
            if (step.PassThrough && hasHole)
            {
                passButton = target.GetComponent<Button>();
                if (passButton == null) passButton = target.GetComponentInChildren<Button>();
            }
            string buttonLabel = step.Button ?? (step.PassThrough && passButton == null ? "Начать!" : null);

            // Размеры карточки с текстом
            float cardWidth = Mathf.Min(width - 40f, 350f);
            float textWidth = cardWidth - 40f;
            float scale = CityUiKit.TextScale;
            int titleLines = Mathf.Max(1, Mathf.CeilToInt(step.Title.Length * 11f * scale / textWidth));
            float titleHeight = titleLines * 26f * scale;
            float bodyHeight = TextHeight(step.Text, 14, textWidth);
            float cardHeight = 18 + titleHeight + 6 + bodyHeight + (buttonLabel != null ? 14 + 44 : 0) + 18;

            float cardY;
            if (step.Mascot || !hasHole)
                cardY = height - cardHeight - 28f;
            else if (hole.center.y > height / 2f)
                cardY = hole.yMin - 16f - cardHeight;
            else
                cardY = hole.yMax + 16f;
            cardY = Mathf.Clamp(cardY, 90f, Mathf.Max(90f, height - cardHeight - 16f));

            // Лупик над карточкой
            if (step.Mascot)
            {
                Sprite mascot = CityIcons.Art(tutorialIndex == 0 ? "lupik-transparent-onboarding" : LupikArt(LupikMood.Happy))
                    ?? CityIcons.Art(LupikArt(LupikMood.Confident));
                if (mascot != null)
                {
                    float mascotHeight = Mathf.Min(tutorialIndex == 0 ? 300f : 230f, cardY + 24f - 50f);
                    if (mascotHeight > 60f)
                    {
                        float mascotWidth = mascotHeight * mascot.rect.width / Mathf.Max(1f, mascot.rect.height);
                        Pic(At(tutorialRoot, "Mascot", (width - mascotWidth) / 2f, cardY - mascotHeight + 24f,
                            mascotWidth, mascotHeight), mascot, Color.white);
                    }
                }
            }

            var card = At(tutorialRoot, "Card", (width - cardWidth) / 2f, cardY, cardWidth, cardHeight);
            kit.Box(card, Color.white, false, true);
            SayAt(card, 20, 18, textWidth, titleHeight, step.Title, 20, true, kit.Ink);
            SayAt(card, 20, 18 + titleHeight + 6, textWidth, bodyHeight, step.Text, 14, false, BodyText);
            if (buttonLabel != null)
            {
                var next = At(card, "Next", 16, cardHeight - 16 - 44, cardWidth - 32, 44);
                kit.Button(next, buttonLabel, step.Button != null ? (Action)NextTutorialStep : FinishTutorial, true, 16);
                Pic(AtRight(next, "Arrow", 16, 14, 16, 16), CityIcons.Get("icon_chevron"), Color.white);
            }
            if (passButton != null)
            {
                hookedButton = passButton;
                tutorialHook = FinishTutorial;
                hookedButton.onClick.AddListener(tutorialHook);
            }

            if (!last)
            {
                var skip = AtRight(tutorialRoot, "Skip", 16, 54, 112, 34);
                kit.Button(skip, "Пропустить", FinishTutorial, false, 12);
            }
        }

        private void Dim(float x, float y, float w, float h)
        {
            if (w <= 0.5f || h <= 0.5f) return;
            CityUiKit.Image(At(tutorialRoot, "Dim", x, y, w, h), TutorialDim, null, true);
        }

        // Прямоугольник элемента в координатах оверлея от левого верхнего угла
        private Rect HoleOf(RectTransform target, float pad, float width, float height)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Rect bounds = tutorialRoot.rect;
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (Vector3 corner in corners)
            {
                Vector3 local = tutorialRoot.InverseTransformPoint(corner);
                float x = local.x - bounds.xMin;
                float y = bounds.yMax - local.y;
                minX = Mathf.Min(minX, x);
                maxX = Mathf.Max(maxX, x);
                minY = Mathf.Min(minY, y);
                maxY = Mathf.Max(maxY, y);
            }
            minX = Mathf.Clamp(minX - pad, 0, width);
            maxX = Mathf.Clamp(maxX + pad, 0, width);
            minY = Mathf.Clamp(minY - pad, 0, height);
            maxY = Mathf.Clamp(maxY + pad, 0, height);
            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }
    }
}
