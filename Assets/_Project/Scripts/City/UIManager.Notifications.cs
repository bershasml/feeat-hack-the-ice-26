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

        private float DrawNotificationSettings(float y)
        {
            var notifications = game.Notifications;
            if (!notifications.Available)
            {
                return y;
            }

            Label("Уведомления Лупика", y, 34, 19, true);
            y += 39;
            bool enabled = notifications.Enabled;
            bool allowed = notifications.Allowed;
            kit.Button(Row("ToggleNotifications", y, 48), enabled ? "Отключить уведомления" : "Включить уведомления", () =>
            {
                notificationMessage = "";
                notifications.SetEnabled(!enabled);
            }, !enabled);
            y += 54;

            if (enabled && !allowed)
            {
                Label("Разреши уведомления Бюро улыбок в настройках Android", y, 44, 14);
                y += 49;
                kit.Button(Row("SystemNotificationSettings", y, 46), "Настройки уведомлений Android", notifications.OpenSystemSettings);
                y += 52;
            }

            kit.Button(Row("TestNotification", y, 50), "Отправить тестовое уведомление", () =>
            {
                notificationMessage = notifications.SendTest()
                    ? "Загляни в шторку и нажми на сообщение Лупика."
                    : "Включи уведомления и проверь разрешение Android.";
                RenderPage();
            }, enabled && allowed);
            y += 56;
            if (notificationMessage.Length > 0)
            {
                Label(notificationMessage, y, 40, 14);
                y += 46;
            }
            kit.Button(Row("PinWidget", y, 50), "Добавить виджет", () =>
            {
                notificationMessage = notifications.RequestPinWidget()
                    ? "Подтверди добавление виджета на домашнем экране."
                    : "На домашнем экране удерживай пустое место. Выбери «Виджеты» → «Бюро улыбок».";
                RenderPage();
            });
            return y + 56;
        }

        private void ApplyNotificationRoute()
        {
            var notifications = game.Notifications;
            if (notifications.PendingRoute == NotificationRoute.None ||
                view == ScreenView.Onboarding || transitions.Busy || unsavedResult != null)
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
                case NotificationRoute.Case: Navigate(ScreenView.Tasks); break;
                case NotificationRoute.Benefit: Navigate(ScreenView.Benefit); break;
                case NotificationRoute.Puzzles: Navigate(ScreenView.Puzzles); break;
                case NotificationRoute.Cabinet: OpenCabinet(); break;
            }
        }
    }
}
