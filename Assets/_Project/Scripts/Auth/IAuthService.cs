using System;

namespace DeloUlybki.Auth
{
    public interface IAuthService
    {
        bool IsAuthenticated { get; }
        string CurrentEmail { get; }

        event Action<bool> OnAuthChanged;

        // Регистрация по номеру телефона и паролю (телефон — идентификатор).
        bool Register(string phone, string password);

        // Вход по email (оставлен для экрана входа).
        bool Login(string email, string password);

        // Демо-вход по биометрии. Реальная реализация подставит платформенный API.
        bool LoginWithBiometrics();

        void Logout();
    }
}
