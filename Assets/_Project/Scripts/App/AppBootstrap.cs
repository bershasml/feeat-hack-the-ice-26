using System.Collections;
using DeloUlybki.Auth;
using DeloUlybki.City;
using DeloUlybki.UI.Components;
using UnityEngine.UI;
using TMPro;
using DeloUlybki.UI.Navigation;
using UnityEngine;

namespace DeloUlybki.App
{
    public class AppBootstrap : MonoBehaviour
    {
        [SerializeField] private ScreenNavigator navigator;
        [SerializeField] private string welcomeScreenId = "Welcome";
        [SerializeField] private string mainScreenId = "Main";

        private IAuthService auth;

        public IAuthService Auth => auth ??= new LocalAuthStub();

        private void Awake()
        {
            auth = new LocalAuthStub();
        }

        private void Start()
        {
            if (navigator == null)
            {
                Debug.LogError("AppBootstrap: ScreenNavigator is not assigned.");
                return;
            }

            var safeRoot = FindAnyObjectByType<ScreenSafeArea>();
            if (safeRoot != null)
            {
                foreach (string panel in new[] { "WelcomePanel", "HowItWorksPanel", "LoginPanel", "EmailLoginPanel" })
                {
                    var surface = safeRoot.transform.Find(panel)?.GetComponent<Image>();
                    if (surface != null)
                    {
                        surface.sprite = BureauStyle.Art("s3-paper");
                        surface.color = Color.white;
                    }
                }
                foreach (string blob in new[] { "BlobTop", "BlobBottom" })
                {
                    safeRoot.transform.Find("WelcomePanel/" + blob)?.gameObject.SetActive(false);
                }
            }
            bool returningFromArchive = Ulybograd.Core.GameManager.Instance?.ReturningFromArchive == true;
            if (!returningFromArchive)
            {
                var safeArea = FindAnyObjectByType<ScreenSafeArea>();
                var canvas = safeArea?.GetComponentInParent<Canvas>();
                if (canvas != null)
                {
                    var title = safeArea.transform.Find("WelcomePanel/LogoText")?.GetComponent<TMP_Text>();
                    StartCoroutine(ShowStartup(canvas.transform, title?.font));
                }
            }
            navigator.Show((Auth.IsAuthenticated || returningFromArchive) && navigator.HasScreen(mainScreenId)
                ? mainScreenId : welcomeScreenId);
        }

        private IEnumerator ShowStartup(Transform canvas, TMP_FontAsset titleFont)
        {
            var splash = CityUiKit.Rect("BureauSplash", canvas);
            CityUiKit.Stretch(splash);
            CityUiKit.Image(splash, Color.white, BureauStyle.Art("final-splash-paper"), true);
            var group = splash.gameObject.AddComponent<CanvasGroup>();
            if (titleFont != null)
            {
                var mark = StartupSlot(splash, "Logo", new Vector2(.34f, .50f), new Vector2(.66f, .65f));
                CityUiKit.Image(mark, Color.white, BureauStyle.Art("welcome-mark")).preserveAspect = true;
                var title = StartupSlot(splash, "Title", new Vector2(.22f, .427f), new Vector2(.78f, .502f))
                    .gameObject.AddComponent<TextMeshProUGUI>();
                title.font = titleFont;
                title.text = "БЮРО\nУЛЫБОК";
                title.alignment = TextAlignmentOptions.Center;
                title.color = BureauStyle.Ink;
                title.enableAutoSizing = true;
                title.fontSizeMin = 32f;
                title.fontSizeMax = 62f;
                title.raycastTarget = false;
            }
            else
            {
                var logo = StartupSlot(splash, "Logo", new Vector2(.27f, .43f), new Vector2(.73f, .64f));
                CityUiKit.Image(logo, Color.white, BureauStyle.Art("bureau-logo")).preserveAspect = true;
            }

            var spinner = CityUiKit.Rect("Loading", splash);
            spinner.anchorMin = spinner.anchorMax = new Vector2(.5f, .39f);
            spinner.sizeDelta = Vector2.one * 62f;
            var arc = CityUiKit.Image(spinner, BureauStyle.Accent, CityIcons.Circle);
            arc.type = Image.Type.Filled;
            arc.fillMethod = Image.FillMethod.Radial360;
            arc.fillAmount = .72f;
            var inner = CityUiKit.Rect("Cutout", spinner);
            CityUiKit.Stretch(inner, 8, 8, 8, 8);
            CityUiKit.Image(inner, BureauStyle.Cream, CityIcons.Circle);
            splash.SetAsLastSibling();

            float duration = PuzzleFeedback.ReducedMotion ? .20f : .65f;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                if (!PuzzleFeedback.ReducedMotion)
                {
                    spinner.localRotation = Quaternion.Euler(0, 0, -elapsed * 470f);
                    group.alpha = 1f - Mathf.InverseLerp(.42f, duration, elapsed);
                }
                yield return null;
            }
            Destroy(splash.gameObject);
        }

        private static RectTransform StartupSlot(RectTransform parent, string name, Vector2 min, Vector2 max)
        {
            var slot = CityUiKit.Rect(name, parent);
            slot.anchorMin = min;
            slot.anchorMax = max;
            slot.offsetMin = slot.offsetMax = Vector2.zero;
            return slot;
        }
    }
}
