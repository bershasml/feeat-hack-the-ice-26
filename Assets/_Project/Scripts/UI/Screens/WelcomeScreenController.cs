using DeloUlybki.App;
using DeloUlybki.City;
using DeloUlybki.UI.Navigation;
using TMPro;
using Ulybograd.Features.Case;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.UI.Screens
{
    public class WelcomeScreenController : MonoBehaviour
    {
        [SerializeField] private ScreenNavigator navigator;
        [SerializeField] private Button loginButton;
        [SerializeField] private Button registerButton;
        [SerializeField] private Button skipButton;
        [SerializeField] private string loginScreenId = "Login";
        [SerializeField] private string registerScreenId = "Register";
        [SerializeField] private string mainScreenId = "Main";

        private void Awake()
        {
            if (loginButton != null)
            {
                loginButton.onClick.AddListener(OpenLogin);
            }

            if (registerButton != null)
            {
                registerButton.onClick.AddListener(OpenRegister);
            }

            if (skipButton != null)
            {
                skipButton.onClick.AddListener(ContinueWithoutAccount);
            }
            else if (loginButton != null && registerButton != null)
            {
                BuildInvitation();
            }
        }

        private void OnDestroy()
        {
            if (loginButton != null)
            {
                loginButton.onClick.RemoveListener(OpenLogin);
            }

            if (registerButton != null)
            {
                registerButton.onClick.RemoveListener(OpenRegister);
            }

            if (skipButton != null)
            {
                skipButton.onClick.RemoveListener(ContinueWithoutAccount);
            }
        }

        private void OpenLogin()
        {
            navigator?.Show(loginScreenId);
        }

        private void OpenRegister()
        {
            navigator?.Show(registerScreenId);
        }

        private void ContinueWithoutAccount()
        {
            PlayerPrefs.SetInt(AppBootstrap.GuestSessionKey, 1);
            PlayerPrefs.Save();
            navigator?.Show(mainScreenId);
        }

        private void BuildInvitation()
        {
            var loginText = loginButton.GetComponentInChildren<TMP_Text>();
            var registerText = registerButton.GetComponentInChildren<TMP_Text>();
            var title = transform.Find("LogoText")?.GetComponent<TMP_Text>();
            var background = GetComponent<Image>();
            if (loginText == null || registerText == null || title == null || background == null) return;

            var buttonImage = loginButton.GetComponent<Image>();
            var border = registerButton.transform.Find("Outline")?.GetComponent<Image>() ?? registerButton.GetComponent<Image>();
            if (buttonImage == null || border == null) return;
            var kit = new CityUiKit(background, buttonImage, border, title, registerText, registerText);
            Sprite logo = CityIcons.Art("logo");
            if (logo != null)
            {
                title.gameObject.SetActive(false);
                transform.Find("LogoImage")?.gameObject.SetActive(false);
                var brand = Region(transform, "Brand", .17f, .73f, .83f, .91f);
                CityUiKit.SpriteIcon(brand, logo, 0);
            }
            else
            {
                title.fontSize = 40;
                Place(title.rectTransform, .08f, .73f, .92f, .91f);
            }
            transform.Find("Slogan")?.gameObject.SetActive(false);

            var invitation = Region(transform, "CheckoutInvitation", .05f, .30f, .95f, .72f);
            kit.Box(invitation, new Color32(221, 238, 223, 255));
            kit.Text(Region(invitation, "InvitationTitle", .05f, .85f, .95f, .99f), "Приглашение на кассе", 16, true, kit.Ink);
            kit.Text(Region(invitation, "InvitationValue", .04f, .70f, .96f, .85f),
                $"{BureauCaseService.BonusAmount} тестовых бонусов", 26, true, kit.Ink);
            kit.Text(Region(invitation, "InvitationTerms", .06f, .48f, .94f, .70f), CaseOfferCopy.Terms, 16, false, kit.Ink);
            kit.Text(Region(invitation, "InvitationRedeem", .06f, .23f, .94f, .48f), CaseOfferCopy.Redeem, 14, false, kit.Ink);
            skipButton = kit.Button(Region(invitation, "GuestEntry", .05f, .035f, .95f, .205f),
                "Открыть приглашение", ContinueWithoutAccount, true, 16);
            Place((RectTransform)loginButton.transform, .08f, .177f, .92f, .255f);
            Place((RectTransform)registerButton.transform, .08f, .079f, .92f, .157f);
        }

        private static RectTransform Region(Transform parent, string name, float left, float bottom, float right, float top)
        {
            var rect = CityUiKit.Rect(name, parent);
            Place(rect, left, bottom, right, top);
            return rect;
        }

        private static void Place(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
