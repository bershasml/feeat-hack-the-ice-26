using DeloUlybki.App;
using DeloUlybki.City;
using DeloUlybki.UI.Components;
using DeloUlybki.UI.Navigation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.UI.Screens
{
    /// <summary>
    /// Подтверждение входа по СМС: шесть ячеек кода, таймер повторной отправки
    /// и возврат к смене номера. Демо-режим принимает любой шестизначный код.
    /// </summary>
    public class SmsScreenController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private AppBootstrap app;
        [SerializeField] private ScreenNavigator navigator;

        [Header("Code")]
        [SerializeField] private TMP_InputField codeInput;
        [SerializeField] private TMP_Text[] codeDigits = new TMP_Text[6];
        [SerializeField] private Image[] codeBoxes = new Image[6];
        [SerializeField] private TMP_Text phoneText;
        [SerializeField] private TMP_Text feedbackText;

        [Header("Buttons")]
        [SerializeField] private Button submitButton;
        [SerializeField] private Button resendButton;
        [SerializeField] private Button changeNumberButton;
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text resendLabel;

        [Header("Navigation")]
        [SerializeField] private string registerScreenId = "Register";
        [SerializeField] private string mainScreenId = "Main";

        private readonly Color emptyBox = Color.white;
        private readonly Color filledBox = new Color32(221, 245, 233, 255);

        private int resendSeconds = -1;
        private float nextResendTick;

        private void Awake()
        {
            if (codeInput != null) codeInput.onValueChanged.AddListener(OnCodeChanged);
            if (submitButton != null) submitButton.onClick.AddListener(Submit);
            if (resendButton != null) resendButton.onClick.AddListener(Resend);
            if (changeNumberButton != null) changeNumberButton.onClick.AddListener(ChangeNumber);
            if (backButton != null) backButton.onClick.AddListener(ChangeNumber);
        }

        private void OnDestroy()
        {
            if (codeInput != null) codeInput.onValueChanged.RemoveListener(OnCodeChanged);
            if (submitButton != null) submitButton.onClick.RemoveListener(Submit);
            if (resendButton != null) resendButton.onClick.RemoveListener(Resend);
            if (changeNumberButton != null) changeNumberButton.onClick.RemoveListener(ChangeNumber);
            if (backButton != null) backButton.onClick.RemoveListener(ChangeNumber);
        }

        private void OnEnable()
        {
            if (phoneText != null)
            {
                string digits = PlayerPrefs.GetString(RegisterScreenController.PendingPhoneKey, string.Empty);
                phoneText.text = string.IsNullOrEmpty(digits)
                    ? "Демо: СМС не отправляется"
                    : "Демо · " + PhoneMaskInput.Format(digits);
            }

            if (codeInput != null) codeInput.SetTextWithoutNotify(string.Empty);
            RenderCode(string.Empty);
            StartResendTimer();
            SetFeedback("Подойдут любые шесть цифр. СМС не отправляется.");
        }

        private void Update()
        {
            if (resendSeconds <= 0) return;
            if (Time.unscaledTime < nextResendTick) return;

            nextResendTick = Time.unscaledTime + 1f;
            resendSeconds--;
            if (resendSeconds < 0) resendSeconds = 0;
            ApplyResendLabel();
        }

        private void OnCodeChanged(string value)
        {
            RenderCode(Digits(value));
        }

        private void Submit()
        {
            string code = Digits(codeInput != null ? codeInput.text : string.Empty);
            if (code.Length != 6)
            {
                SetFeedback("Введите все шесть цифр кода.");
                return;
            }

            if (app == null || app.Auth == null)
            {
                SetFeedback("Сервис входа недоступен. Попробуйте ещё раз.");
                return;
            }

            string phone = PlayerPrefs.GetString(RegisterScreenController.PendingPhoneKey, string.Empty);
            if (phone.Length != 11 || phone[1] != '9')
            {
                ChangeNumber();
                return;
            }
            string password = "smile-" + phone.Substring(Mathf.Max(0, phone.Length - 4));

            if (!app.Auth.Register(phone, password))
            {
                SetFeedback("Не удалось создать профиль. Попробуйте ещё раз.");
                return;
            }

            SettingsPrefs.PlayerName = PlayerPrefs.GetString(RegisterScreenController.PendingNameKey, SettingsPrefs.PlayerName);
            PlayerPrefs.DeleteKey(RegisterScreenController.PendingNameKey);
            PlayerPrefs.DeleteKey(RegisterScreenController.PendingPhoneKey);
            PlayerPrefs.Save();
            SetFeedback(string.Empty);
            navigator?.Show(mainScreenId);
        }

        private void Resend()
        {
            if (resendSeconds > 0) return;
            if (codeInput != null) codeInput.SetTextWithoutNotify(string.Empty);
            RenderCode(string.Empty);
            SetFeedback("Демо-код обновлён. СМС не отправляется.");
            StartResendTimer();
        }

        private void ChangeNumber()
        {
            navigator?.Show(registerScreenId);
        }

        private void StartResendTimer()
        {
            resendSeconds = 59;
            nextResendTick = Time.unscaledTime + 1f;
            ApplyResendLabel();
        }

        private void ApplyResendLabel()
        {
            if (resendButton != null) resendButton.interactable = resendSeconds <= 0;
            if (resendLabel == null) return;
            resendLabel.text = resendSeconds > 0
                ? "Отправить новый код 00:" + resendSeconds.ToString("00")
                : "Отправить новый код";
        }

        private void RenderCode(string code)
        {
            int length = code.Length;
            for (int i = 0; i < codeDigits.Length; i++)
            {
                if (codeDigits[i] != null)
                {
                    codeDigits[i].text = i < length ? code[i].ToString() : string.Empty;
                }

                if (codeBoxes[i] != null)
                {
                    codeBoxes[i].color = i == length ? filledBox : emptyBox;
                }
            }

            if (submitButton != null)
            {
                submitButton.interactable = length == 6;
            }
        }

        private void SetFeedback(string message)
        {
            if (feedbackText != null) feedbackText.text = message;
        }

        private static string Digits(string value)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in value ?? string.Empty)
            {
                if (char.IsDigit(c)) sb.Append(c);
            }

            if (sb.Length > 6) sb.Length = 6;
            return sb.ToString();
        }
    }
}
