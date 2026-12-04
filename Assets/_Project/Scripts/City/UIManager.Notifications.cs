using Ulybograd.Features.Notifications;

namespace DeloUlybki.City
{
    public sealed partial class UIManager
    {
        private string notificationMessage = "";

        private void RefreshNotificationSettings()
        {
            if (initialized && isActiveAndEnabled && view == ScreenView.Settings)
            {
                RenderPage();
            }
        }

        private void ApplyNotificationRoute()
        {
            var notifications = game.Notifications;
            if (notifications.PendingRoute == NotificationRoute.None ||
                OnboardingActive || transitions.Busy || unsavedResult != null || caseCelebration != null)
            {
                return;
            }
            if (miniGames.IsOpen)
            {
                miniGames.Close();
                return;
            }

            switch (notifications.TakeRoute())
            {
                case NotificationRoute.Home: Navigate(ScreenView.Home); break;
                case NotificationRoute.Case:
                    if (game.Investigations.GetProgress(CaseId) == null)
                    {
                        OpenCaseList();
                    }
                    else
                    {
                        OpenCase();
                    }
                    break;
                case NotificationRoute.Benefit: OpenSmilePayOffer(); break;
                case NotificationRoute.Puzzles: Navigate(ScreenView.Puzzles); break;
                case NotificationRoute.Cabinet: OpenCabinet(); break;
            }
        }
    }
}
