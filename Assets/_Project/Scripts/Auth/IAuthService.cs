using System;

namespace DeloUlybki.Auth
{
    public interface IAuthService
    {
        bool IsAuthenticated { get; }
        string CurrentEmail { get; }

        event Action<bool> OnAuthChanged;

        // Регистрация по телефону (как в новом макете)
        bool Register(string phone, string displayName);

        // Вход пока по email (экран входа не менялся)
        bool Login(string email, string password);
        void Logout();
    }
}