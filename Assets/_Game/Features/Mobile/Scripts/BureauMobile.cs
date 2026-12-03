using System;
using UnityEngine;

namespace Smiles.Mobile
{
    public enum BureauDestination
    {
        None,
        MissionOne,
        MissionTwo,
        Collection,
        Benefit,
        FreePuzzle,
        Case
    }

    public static class BureauMobile
    {
        private static BureauDestination pendingDestination;

        public static bool TryTakeDestination(out BureauDestination destination)
        {
            destination = pendingDestination;
            pendingDestination = BureauDestination.None;
            return destination != BureauDestination.None;
        }

        public static void UpdateWidget(string title, string detail, BureauDestination destination)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            CallNative("updateWidget", title, detail, RouteName(destination));
#endif
        }

        public static void PostNotification(string title, string message, BureauDestination destination)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            CallNative("postNotification", title, message, RouteName(destination));
#endif
        }

        public static void ScheduleWeekReminder(DateTimeOffset when)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            CallNative("scheduleWeekReminder", when.ToUnixTimeMilliseconds());
#endif
        }

        public static void CancelWeekReminder()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            CallNative("cancelWeekReminder");
#endif
        }

        public static void RequestNotificationPermission()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            CallNative("requestNotificationPermission");
#endif
        }

        public static bool RequestPinWidget()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return UseNative((plugin, activity) => plugin.CallStatic<bool>("requestPinWidget", activity));
#else
            return false;
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRoutes()
        {
            pendingDestination = BureauDestination.None;
            Application.deepLinkActivated -= ReadRoute;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ListenForRoutes()
        {
            Application.deepLinkActivated += ReadRoute;
            ReadRoute(Application.absoluteURL);
#if UNITY_ANDROID && !UNITY_EDITOR
            if (pendingDestination == BureauDestination.None)
                ReadRoute(UseNative((plugin, activity) => plugin.CallStatic<string>("launchUri", activity)));
#endif
        }

        private static void ReadRoute(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
                uri.Scheme != "bureau-smiles" || uri.Host != "open")
                return;

            var destination = uri.AbsolutePath switch
            {
                "/mission-one" => BureauDestination.MissionOne,
                "/mission-two" => BureauDestination.MissionTwo,
                "/collection" => BureauDestination.Collection,
                "/benefit" => BureauDestination.Benefit,
                "/free-puzzle" => BureauDestination.FreePuzzle,
                "/case" => BureauDestination.Case,
                _ => BureauDestination.None
            };

            if (destination != BureauDestination.None)
                pendingDestination = destination;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static string RouteName(BureauDestination destination)
        {
            return destination switch
            {
                BureauDestination.MissionOne => "mission-one",
                BureauDestination.MissionTwo => "mission-two",
                BureauDestination.Collection => "collection",
                BureauDestination.Benefit => "benefit",
                BureauDestination.FreePuzzle => "free-puzzle",
                _ => "case"
            };
        }

        private static void CallNative(string method, params object[] arguments)
        {
            UseNative((plugin, activity) =>
            {
                var parameters = new object[arguments.Length + 1];
                parameters[0] = activity;
                Array.Copy(arguments, 0, parameters, 1, arguments.Length);
                plugin.CallStatic(method, parameters);
                return true;
            });
        }

        private static T UseNative<T>(Func<AndroidJavaClass, AndroidJavaObject, T> call)
        {
            try
            {
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                if (activity == null)
                    return default;

                using var plugin = new AndroidJavaClass("ru.bureausmiles.mobile.BureauMobile");
                return call(plugin, activity);
            }
            catch (AndroidJavaException exception)
            {
                Debug.LogWarning($"Бюро улыбок: Android-функция недоступна. {exception.Message}");
                return default;
            }
        }
#endif
    }
}
