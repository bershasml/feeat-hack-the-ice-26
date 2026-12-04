using DeloUlybki.UI.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.City
{
    public sealed partial class UIManager
    {
        private enum OnboardingStep { None, Welcome, Navigation, Map, Level, Case }

        private static readonly Color TutorialPaper = new Color32(255, 248, 230, 255);
        private static readonly Color TutorialGreen = new Color32(33, 160, 56, 255);
        private static readonly Color TutorialArrowInk = new Color32(255, 234, 174, 255);
        private readonly Vector3[] tutorialCorners = new Vector3[4];

        private OnboardingStep onboardingStep;
        private bool replayingOnboarding;
        private RectTransform tutorialRoot, tutorialContent, tutorialCard;
        private RectTransform homeLevelCard;
        private Button homeCaseButton;
        private OnboardingSpotlight tutorialShade;
        private OnboardingArrow tutorialArrow;
        private CanvasGroup tutorialFade;
        private TMP_Text tutorialSaveError;
        private float tutorialStartedAt;

#if UNITY_EDITOR
        public const string TutorialReplayKey = "delo_ulybki.editor.replay_tutorial";
#endif

        private static bool ConsumeTutorialReplay()
        {
#if UNITY_EDITOR
            if (PlayerPrefs.GetInt(TutorialReplayKey) != 0)
            {
                PlayerPrefs.DeleteKey(TutorialReplayKey);
                PlayerPrefs.Save();
                return true;
            }
#endif
            return false;
        }

        private bool OnboardingActive => onboardingStep != OnboardingStep.None;

        private void EndOnboarding(bool openCase)
        {
            if (!OnboardingActive)
            {
                return;
            }
            if (!game.FinishOnboarding())
            {
                tutorialSaveError.text = "Не удалось сохранить обучение. Попробуй ещё раз.";
                return;
            }

            bool wasReplay = replayingOnboarding;
            replayingOnboarding = false;
            onboardingStep = OnboardingStep.None;
            scroll.enabled = true;
            tutorialRoot.gameObject.SetActive(false);
            Destroy(tutorialRoot.gameObject);
            tutorialRoot = null;
            if (openCase)
            {
                OpenCase();
            }
            else
            {
                if (!wasReplay)
                {
                    SkipGuide();
                }
                Refresh();
            }
        }

        private void DrawOnboardingStep()
        {
            BureauAudio.Play(BureauCue.Dialogue);
            if (tutorialRoot == null)
            {
                tutorialRoot = CityUiKit.Rect("FirstRunTutorial", root);
                CityUiKit.Stretch(tutorialRoot);
                tutorialShade = tutorialRoot.gameObject.AddComponent<OnboardingSpotlight>();
            }
            if (tutorialContent != null)
            {
                tutorialContent.gameObject.SetActive(false);
                Destroy(tutorialContent.gameObject);
            }

            tutorialContent = CityUiKit.Rect("TutorialContent", tutorialRoot);
            CityUiKit.Stretch(tutorialContent);
            tutorialFade = tutorialContent.gameObject.AddComponent<CanvasGroup>();
            tutorialArrow = null;
            tutorialShade.color = new Color(.055f, .22f, .16f,
                onboardingStep <= OnboardingStep.Navigation ? .84f : .879f);

            if (onboardingStep != OnboardingStep.Case)
            {
                var badge = TourBox(tutorialContent, "TutorialStep", .060f, .025f, .135f, .030f);
                kit.Box(badge, TutorialPaper);
                kit.Text(badge, $"{(int)onboardingStep}/5", 12, true, kit.Ink);
            }
            var skip = TourBox(tutorialContent, "SkipIntro", .650f, .025f, .285f, .038f);
            var skipButton = kit.Button(skip, "Пропустить", () => EndOnboarding(false), false, 12);
            skipButton.image.color = TutorialPaper;

            switch (onboardingStep)
            {
                case OnboardingStep.Welcome:
                    DrawTutorialLupik(.10f, .20f, .76f, .59f, .64f);
                    tutorialCard = DrawTourCard("Добро пожаловать в\n«Бюро улыбок»!",
                        "Давай я покажу, как тут всё работает?", .06f, .573f, .88f, .244f, true, true);
                    TourNext(tutorialCard, "Конечно!", .055f, .670f, .89f, .25f);
                    break;
                case OnboardingStep.Navigation:
                    tutorialCard = DrawTourCard("Здесь находится\nглавное меню!",
                        "Внизу можно открыть главную, дела, карту, «Бонусы» и профиль.", .335f, .51f, .61f, .224f);
                    CreateTutorialArrow();
                    TourNext(tutorialContent, "Понятно!", .280f, .807f, .44f, .063f);
                    break;
                case OnboardingStep.Map:
                    tutorialCard = DrawTourCard("Это карта города!",
                        "На карте отмечены локации с заданиями и уликами. Выбирай, куда отправиться дальше!",
                        .335f, .617f, .61f, .171f);
                    TourNext(tutorialContent, "Отлично!", .275f, .81f, .45f, .062f);
                    break;
                case OnboardingStep.Level:
                    tutorialCard = DrawTourCard("Твой уровень и\nпрогресс!",
                        "Здесь видны твой уровень и опыт. Решай головоломки и раскрывай дела, чтобы получать XP и повышать уровень.",
                        .325f, .18f, .61f, .270f);
                    TourNext(tutorialContent, "Давай начнём!", .18f, .81f, .64f, .062f);
                    break;
                case OnboardingStep.Case:
                    DrawTutorialLupik(.095f, .499f, .76f, .58f, .86f);
                    tutorialCard = DrawTourCard("Готово!",
                        "Теперь ты знаешь самое главное. Давай начнём твоё первое расследование!",
                        .065f, .800f, .88f, .166f, true);
                    CreateTutorialArrow();
                    break;
            }

            tutorialSaveError = kit.Text(TourBox(tutorialContent, "TutorialSaveError", .08f, .071f, .84f, .059f),
                "", 14, true, TutorialPaper);
            tutorialStartedAt = Time.unscaledTime;
            tutorialFade.alpha = PuzzleFeedback.ReducedMotion ? 1 : 0;
        }

        private RectTransform DrawTourCard(string title, string body, float x, float y, float width, float height,
            bool centered = false, bool withButton = false)
        {
            var card = TourBox(tutorialContent, "TutorialCard", x, y, width, height);
            kit.Box(card, TutorialPaper, true, true);
            var alignment = centered ? TextAlignmentOptions.Center : TextAlignmentOptions.TopLeft;
            bool titleTwoLines = title.Contains('\n');
            float titleHeight = titleTwoLines ? .32f : .25f;
            kit.Text(TourBox(card, "TutorialTitle", .045f, .085f, .910f, titleHeight),
                title, centered ? 24 : 20, true, kit.Ink, alignment).fontStyle = FontStyles.Bold;
            float bodyY = .095f + titleHeight;
            kit.Text(TourBox(card, "TutorialText", .045f, bodyY, .910f, (withButton ? .635f : .92f) - bodyY),
                body, 15, false, kit.Ink, centered ? alignment : TextAlignmentOptions.TopLeft);
            return card;
        }

        private void TourNext(RectTransform parent, string label, float x, float y, float w, float h)
        {
            var step = onboardingStep;
            var rect = TourBox(parent, "IntroNext", x, y, w, h);
            var button = kit.Button(rect, label, () =>
            {
                if (onboardingStep != step)
                {
                    return;
                }
                onboardingStep++;
                DrawOnboardingStep();
            }, true, 16);
            button.image.color = TutorialGreen;
            button.GetComponentInChildren<TMP_Text>().fontStyle = FontStyles.Bold;
            Pic(TourBox(rect, "NextArrow", .85f, .28f, .10f, .44f),
                CityIcons.Get("icon_chevron"), Color.white);
        }

        private void DrawTutorialLupik(float x, float y, float w, float h, float trimAt)
        {
            float visibleHeight = trimAt - y;
            var frame = TourBox(tutorialContent, "TourLupik", x, y, w, visibleHeight);
            frame.gameObject.AddComponent<RectMask2D>();
            Pic(TourBox(frame, "Portrait", 0, 0, 1, h / visibleHeight),
                CityIcons.Art("lupik-transparent-onboarding"), Color.white);
        }

        private void CreateTutorialArrow()
        {
            var rect = TourBox(tutorialContent, "TutorialArrow", 0, 0, 1, 1);
            tutorialArrow = rect.gameObject.AddComponent<OnboardingArrow>();
            tutorialArrow.color = TutorialArrowInk;
            tutorialArrow.raycastTarget = false;
        }

        private static RectTransform TourBox(RectTransform parent, string name, float x, float y, float w, float h)
        {
            var rect = CityUiKit.Rect(name, parent);
            rect.anchorMin = new Vector2(x, 1 - y - h);
            rect.anchorMax = new Vector2(x + w, 1 - y);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private void LateUpdate()
        {
            if (!OnboardingActive || tutorialRoot == null)
            {
                return;
            }

            RectTransform target = onboardingStep switch
            {
                OnboardingStep.Navigation => nav,
                OnboardingStep.Map => (RectTransform)nav.Find("Tab_2"),
                OnboardingStep.Level => homeLevelCard,
                OnboardingStep.Case => (RectTransform)homeCaseButton.transform,
                _ => null
            };
            Rect outer = tutorialRoot.rect;
            Rect hole = default;
            if (target != null)
            {
                target.GetWorldCorners(tutorialCorners);
                Vector2 min = tutorialRoot.InverseTransformPoint(tutorialCorners[0]);
                Vector2 max = tutorialRoot.InverseTransformPoint(tutorialCorners[2]);
                float padding = onboardingStep == OnboardingStep.Navigation ? 0 : 3;
                min = Vector2.Max(outer.min, min - Vector2.one * padding);
                max = Vector2.Min(outer.max, max + Vector2.one * padding);
                hole = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }
            tutorialShade.SetOpening(hole, onboardingStep == OnboardingStep.Case ? 10 : 16,
                onboardingStep == OnboardingStep.Case);

            bool reduced = PuzzleFeedback.ReducedMotion;
            float elapsed = Time.unscaledTime - tutorialStartedAt;
            float fade = reduced ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / .23f));
            tutorialFade.alpha = fade;
            tutorialCard.anchoredPosition = Vector2.down * (8 * (1 - fade));
            if (onboardingStep == OnboardingStep.Level && hole.height > 0)
            {
                float top = Mathf.Clamp((outer.yMax - hole.yMax) / outer.height - .285f, .08f, .18f);
                tutorialCard.anchorMin = new Vector2(.325f, 1 - top - .270f);
                tutorialCard.anchorMax = new Vector2(.935f, 1 - top);
            }

            if (tutorialArrow != null && hole.width > 0)
            {
                float bob = reduced ? 0 : Mathf.Sin(elapsed * 4) * 3;
                if (onboardingStep == OnboardingStep.Navigation)
                {
                    tutorialArrow.Aim(TourPoint(outer, .312f, .725f), new Vector2(
                        Mathf.Lerp(hole.xMin, hole.xMax, .16f), hole.yMax + 12 + bob));
                }
                else
                {
                    tutorialArrow.Aim(new Vector2(hole.xMin + 40, hole.yMin - 80),
                        new Vector2(hole.xMin + 1, hole.yMin - 12 + bob));
                }
            }
        }

        private static Vector2 TourPoint(Rect rect, float x, float y) =>
            new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, x), Mathf.Lerp(rect.yMax, rect.yMin, y));
    }
}
