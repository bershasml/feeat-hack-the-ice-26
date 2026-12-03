using System;
using UnityEngine;

namespace DeloUlybki.Auth
{
    /// <summary>
    /// Local auth stub for UI flow integration.
    /// It intentionally does not perform real credential verification.
    /// Replace with a real implementation behind IAuthService.
    /// </summary>
    public class LocalAuthStub : IAuthService
    {
        private const string AuthKey = "delo_ulybki.auth.is_authenticated";
        private const string EmailKey = "delo_ulybki.auth.email";

        public bool IsAuthenticated => PlayerPrefs.GetInt(AuthKey, 0) == 1;
        public string CurrentEmail => PlayerPrefs.GetString(EmailKey, string.Empty);

        public event Action<bool> OnAuthChanged;

        public bool Register(string phone, string password)
        {
            if (string.IsNullOrWhiteSpace(phone) || string.IsNullOrWhiteSpace(password))
            {
                return false;
            }

            // Заглушка: реальной проверки нет, телефон становится идентификатором.
            SetSession(phone.Trim(), true);
            return true;
        }

        public bool LoginWithBiometrics()
        {
            // Демо-заглушка: биометрия всегда «успешна», чтобы показать переход.
            SetSession("biometric", true);
            return true;
        }

        public bool Login(string email, string password)
        {
            if (!IsValidInput(email, password))
            {
                return false;
            }

            SetSession(NormalizeEmail(email), true);
            return true;
        }

        public void Logout()
        {
            PlayerPrefs.SetInt(AuthKey, 0);
            PlayerPrefs.DeleteKey(EmailKey);
            PlayerPrefs.Save();
            OnAuthChanged?.Invoke(false);
        }

        private static bool IsValidInput(string email, string password)
        {
            return !string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(password);
        }

        private static string NormalizeEmail(string email)
        {
            return email.Trim();
        }

        private void SetSession(string email, bool isAuthenticated)
        {
            PlayerPrefs.SetString(EmailKey, email);
            PlayerPrefs.SetInt(AuthKey, isAuthenticated ? 1 : 0);
            PlayerPrefs.Save();
            OnAuthChanged?.Invoke(isAuthenticated);
        }
    }
}
