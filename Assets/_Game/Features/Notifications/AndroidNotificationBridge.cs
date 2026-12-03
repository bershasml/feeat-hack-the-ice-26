using UnityEngine;

namespace Ulybograd.Features.Notifications
{
    internal interface INotificationBridge
    {
        bool Available { get; }
        bool NeedsPermission { get; }
        bool Allowed { get; }
        void Publish(string json, bool enabled, bool activity);
        void Disable();
        bool Post(string key, string text, string route);
        bool Test();
        string PeekRoute();
        void AcknowledgeRoute(string ticket);
        bool RequestPinWidget();
        void OpenSystemSettings();
    }

    internal sealed class AndroidNotificationBridge : INotificationBridge
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private const string NativeClass = "ru.bureausmiles.notifications.BureauAndroid";

        public bool Available => true;
        public bool NeedsPermission => Call<bool>("needsRuntimePermission", false);
        public bool Allowed => Call<bool>("canPost", true);
        public void Publish(string json, bool enabled, bool activity) =>
            Call("publishState", json, enabled, activity);
        public void Disable() => Call("disable");
        public bool Post(string key, string text, string route) => Call<bool>("post", true, key, text, route);
        public bool Test() => Call<bool>("testNotification", true);
        public string PeekRoute() => Call<string>("peekRoute", true);
        public void AcknowledgeRoute(string ticket) => Call("acknowledgeRoute", ticket);
        public bool RequestPinWidget() => Call<bool>("requestPinWidget", true);
        public void OpenSystemSettings() => Call("openSystemSettings");

        private static T Call<T>(string method, bool withContext, params object[] values)
        {
            using var api = new AndroidJavaClass(NativeClass);
            if (!withContext)
            {
                return api.CallStatic<T>(method, values);
            }

            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            return api.CallStatic<T>(method, Arguments(activity, values));
        }

        private static void Call(string method, params object[] values)
        {
            using var api = new AndroidJavaClass(NativeClass);
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            api.CallStatic(method, Arguments(activity, values));
        }

        private static object[] Arguments(AndroidJavaObject activity, object[] values)
        {
            var args = new object[values.Length + 1];
            args[0] = activity;
            values.CopyTo(args, 1);
            return args;
        }
#else
        public bool Available => false;
        public bool NeedsPermission => false;
        public bool Allowed => false;
        public void Publish(string json, bool enabled, bool activity) {}
        public void Disable() {}
        public bool Post(string key, string text, string route) => false;
        public bool Test() => false;
        public string PeekRoute() => "";
        public void AcknowledgeRoute(string ticket) {}
        public bool RequestPinWidget() => false;
        public void OpenSystemSettings() {}
#endif
    }
}
