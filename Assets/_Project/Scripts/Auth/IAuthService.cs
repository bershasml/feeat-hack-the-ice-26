using System;

namespace DeloUlybki.Auth
{
    public interface IAuthService
    {
        bool IsAuthenticated { get; }
        string CurrentEmail { get; }

        event Action<bool> OnAuthChanged;

        bool Register(string email, string password);
        bool Login(string email, string password);
        void Logout();
    }
}
