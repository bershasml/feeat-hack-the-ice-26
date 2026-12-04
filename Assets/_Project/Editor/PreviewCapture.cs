using System;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.Editor
{
    /// <summary>
    /// Temporary QA helper: enters Play Mode, opens the requested screen,
    /// captures the Game view and closes the editor.
    /// Triggered by Library/preview_capture.request; screen name in Library/preview_capture.screen.
    /// </summary>
    [InitializeOnLoad]
    public static class PreviewCapture
    {
        private const string RequestPath = "Library/preview_capture.request";
        private const string ScreenPath = "Library/preview_capture.screen";
        private const string LogPath = "Library/preview_capture.log";

        private static double captureAt;
        private static double capturedAt = -1;
        private static bool captureRequested;
        private static bool screenApplied;
        private static bool playPending;
        private static bool tickRegistered;
        private static double playReadyAt;

        private static string ScreenName
        {
            get
            {
                if (!File.Exists(ScreenPath)) return "Main";
                string value = File.ReadAllText(ScreenPath).Trim();
                return string.IsNullOrEmpty(value) ? "Main" : value;
            }
        }

        private static string OutputPath => "Preview" + ScreenName + ".png";

        /// <summary>Entry point for -executeMethod: skips the delayCall dance.</summary>
        public static void Run()
        {
            Log("run: start");
            Setup();
        }

        static PreviewCapture()
        {
            if (!File.Exists(RequestPath)) return;
            Log("static ctor: request found, playing=" + EditorApplication.isPlaying + ", screen=" + ScreenName);
            EditorApplication.delayCall += Setup;
        }

        private static void Setup()
        {
            if (!File.Exists(RequestPath)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                Log("setup: waiting for compile/import");
                EditorApplication.delayCall += Setup;
                return;
            }

            Log("setup: playing=" + EditorApplication.isPlaying + ", screen=" + ScreenName);
            if (EditorApplication.isPlaying)
            {
                ResetCapture();
                EnsureTick();
                Log("setup: tick ready");
                return;
            }

            if (playPending) return;

            EditorApplication.ExecuteMenuItem("Window/General/Game");
            bool signedIn = ScreenName == "Main" ||
                (ScreenName != "Register" && ScreenName != "Login" && ScreenName != "Welcome" &&
                 ScreenName != "PayIntro" && ScreenName != "HowItWorks" && ScreenName != "Confirm" &&
                 ScreenName != "FlowTest");
            PlayerPrefs.SetInt("delo_ulybki.auth.is_authenticated", signedIn ? 1 : 0);
            PlayerPrefs.Save();
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/App.unity");
            AssetDatabase.DisallowAutoRefresh();
            playPending = true;
            playReadyAt = EditorApplication.timeSinceStartup + 4.0;
            EditorApplication.update += WaitForPlay;
            Log("setup: scene opened, waiting to enter play mode");
        }

        private static void ResetCapture()
        {
            screenApplied = false;
            captureRequested = false;
            capturedAt = -1;
            captureAt = EditorApplication.timeSinceStartup + 12.0;
        }

        private static void EnsureTick()
        {
            if (tickRegistered) return;
            tickRegistered = true;
            EditorApplication.update += Tick;
        }

        private static void WaitForPlay()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                playReadyAt = EditorApplication.timeSinceStartup + 2.0;
                return;
            }

            if (EditorApplication.timeSinceStartup < playReadyAt) return;

            EditorApplication.update -= WaitForPlay;
            playPending = false;
            Log("setup: entering play mode");
            ResetCapture();
            EnsureTick();
            EditorApplication.isPlaying = true;
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying) return;

            if (!screenApplied && EditorApplication.timeSinceStartup >= captureAt - 2f)
            {
                try
                {
                    ApplyScreen(ScreenName);
                }
                catch (Exception e)
                {
                    Log("apply failed: " + e.GetType().Name + ": " + e.Message);
                }
                finally
                {
                    screenApplied = true;
                }
            }

            if (!captureRequested)
            {
                if (EditorApplication.timeSinceStartup < captureAt) return;
                captureRequested = true;
                LogState();
                string full = Path.GetFullPath(OutputPath);
                Log("capturing to " + full);
                ScreenCapture.CaptureScreenshot(full);
                capturedAt = EditorApplication.timeSinceStartup;
                return;
            }

            if (EditorApplication.timeSinceStartup - capturedAt < 1.5) return;
            if (!File.Exists(OutputPath)) { Log("waiting: file missing"); return; }
            if (new FileInfo(OutputPath).Length < 1000) { Log("waiting: file small"); return; }

            Log("captured " + new FileInfo(OutputPath).Length + " bytes, exiting");
            EditorApplication.update -= Tick;
            tickRegistered = false;
            AssetDatabase.AllowAutoRefresh();
            File.Delete(RequestPath);
            PlayerPrefs.SetInt("delo_ulybki.auth.is_authenticated", 0);
            PlayerPrefs.Save();
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += () => EditorApplication.Exit(0);
        }

        private static void LogState()
        {
            Log("screen=" + Screen.width + "x" + Screen.height + " safe=" + Screen.safeArea);
            var navigator = UnityEngine.Object.FindAnyObjectByType<DeloUlybki.UI.Navigation.ScreenNavigator>();
            if (navigator != null)
            {
                Log("navigator current=" + navigator.CurrentScreenId);
            }
            else
            {
                Log("navigator not found");
            }

            var safe = UnityEngine.Object.FindAnyObjectByType<DeloUlybki.UI.Components.ScreenSafeArea>();
            if (safe != null)
            {
                var rt = (RectTransform)safe.transform;
                Log("safearea size=" + rt.rect.size + " anchors=" + rt.anchorMin + ".." + rt.anchorMax);
                for (int i = 0; i < safe.transform.childCount; i++)
                {
                    Transform child = safe.transform.GetChild(i);
                    var crt = child as RectTransform;
                    Log("panel " + child.name + " active=" + child.gameObject.activeSelf +
                        (crt != null ? " size=" + crt.rect.size : string.Empty));
                }
            }
            else
            {
                Log("safearea not found");
            }

            foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                var rt = (RectTransform)canvas.transform;
                Log("canvas " + canvas.name + " enabled=" + canvas.enabled + " size=" + rt.rect.size +
                    " scale=" + rt.localScale + " mode=" + canvas.renderMode);
            }
        }

        private static void RunFlowTest()
        {
            var nav = UnityEngine.Object.FindAnyObjectByType<DeloUlybki.UI.Navigation.ScreenNavigator>();
            if (nav == null)
            {
                Log("flow: navigator missing");
                return;
            }

            Log("flow: start current=" + nav.CurrentScreenId);

            var welcome = UnityEngine.Object.FindAnyObjectByType<DeloUlybki.UI.Screens.WelcomeScreenController>();
            Log("flow: welcome controller=" + (welcome != null));
            if (welcome != null)
            {
                FieldInfo navField = typeof(DeloUlybki.UI.Screens.WelcomeScreenController)
                    .GetField("navigator", BindingFlags.NonPublic | BindingFlags.Instance);
                object wired = navField?.GetValue(welcome);
                Log("flow: welcome.navigator=" + (wired != null));
            }

            nav.Show("Welcome");
            Click("StartButton");
            Log("flow: after start=" + nav.CurrentScreenId);

            if (nav.CurrentScreenId == "Welcome" && welcome != null)
            {
                Log("flow: invoking OpenStart directly");
                typeof(DeloUlybki.UI.Screens.WelcomeScreenController)
                    .GetMethod("OpenStart", BindingFlags.NonPublic | BindingFlags.Instance)
                    ?.Invoke(welcome, null);
                Log("flow: after direct start=" + nav.CurrentScreenId);
            }

            Click("NextButton");
            Log("flow: after pay=" + nav.CurrentScreenId);

            Click("DoneButton");
            Log("flow: after how=" + nav.CurrentScreenId);

            Click("CreateButton");
            Log("flow: after sber entry=" + nav.CurrentScreenId);

            GameObject registerPanel = GameObject.Find("RegisterPanel");
            if (registerPanel != null)
            {
                var nameIn = registerPanel.transform.Find("NameInput")?.GetComponent<TMP_InputField>();
                var phoneIn = registerPanel.transform.Find("PhoneInput")?.GetComponent<TMP_InputField>();
                if (nameIn != null) nameIn.SetTextWithoutNotify("Тест");
                if (phoneIn != null) phoneIn.SetTextWithoutNotify("+7 999 123-45-67");
                Click("SubmitButton");
                Log("flow: after register=" + nav.CurrentScreenId);
            }

            GameObject confirmPanel = GameObject.Find("ConfirmPanel");
            if (confirmPanel != null)
            {
                var code = confirmPanel.transform.Find("CodeInput")?.GetComponent<TMP_InputField>();
                if (code != null)
                {
                    code.SetTextWithoutNotify("123456");
                    code.onValueChanged.Invoke("123456");
                    Log("flow: code len=" + code.text.Length);
                }

                Click("SubmitButton");
                Log("flow: after sms=" + nav.CurrentScreenId);

                if (nav.CurrentScreenId == "Confirm")
                {
                    var sms = UnityEngine.Object.FindAnyObjectByType<DeloUlybki.UI.Screens.SmsScreenController>();
                    Log("flow: sms controller=" + (sms != null) + ", invoking Submit");
                    typeof(DeloUlybki.UI.Screens.SmsScreenController)
                        .GetMethod("Submit", BindingFlags.NonPublic | BindingFlags.Instance)
                        ?.Invoke(sms, null);
                    Log("flow: after direct sms=" + nav.CurrentScreenId);
                }
            }

            Log("flow: playerName=" + DeloUlybki.City.SettingsPrefs.PlayerName);
            Log("flow: auth=" + PlayerPrefs.GetInt("delo_ulybki.auth.is_authenticated", 0));
            Log("flow: mainPanel=" + (GameObject.Find("MainPanel") != null));
            Log("flow: ui=" + (UnityEngine.Object.FindAnyObjectByType<DeloUlybki.City.UIManager>() != null));
        }

        private static void Click(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go == null)
            {
                Log("flow: missing " + name);
                return;
            }

            var button = go.GetComponent<Button>();
            if (button == null)
            {
                Log("flow: no Button on " + name);
                return;
            }

            Log("flow: click " + name + " under " + go.transform.parent.name + " interactable=" + button.interactable);
            button.onClick.Invoke();
        }

        private static void ApplyScreen(string screen)
        {
            var navigator = UnityEngine.Object.FindAnyObjectByType<DeloUlybki.UI.Navigation.ScreenNavigator>();
            if (screen == "Main")
            {
                if (navigator != null) navigator.Show("Main");
                Log("applied main screen");
                return;
            }

            if (screen == "FlowTest")
            {
                RunFlowTest();
                return;
            }

            if (navigator != null && navigator.HasScreen(screen) && screen != "Main")
            {
                navigator.Show(screen);
                Log("applied app screen " + screen);
                return;
            }

            if (screen == "Register" || screen == "Login" || screen == "Welcome" ||
                screen == "PayIntro" || screen == "HowItWorks" || screen == "Confirm")
            {
                if (navigator != null) navigator.Show(screen);
                Log("applied auth screen " + screen);
                return;
            }

            if (navigator != null) navigator.Show("Main");
            var ui = UnityEngine.Object.FindAnyObjectByType<DeloUlybki.City.UIManager>();
            if (ui == null)
            {
                Log("UIManager not found");
                return;
            }

            Type type = typeof(DeloUlybki.City.UIManager);
            Type enumType = type.GetNestedType("ScreenView", BindingFlags.NonPublic);
            MethodInfo method = type.GetMethod("Navigate", BindingFlags.NonPublic | BindingFlags.Instance);
            object value = Enum.Parse(enumType, screen == "Main" ? "Home" : screen);
            method.Invoke(ui, new[] { value });
            Log("applied screen " + screen);
        }

        private static void Log(string message)
        {
            try { File.AppendAllText(LogPath, System.DateTime.Now.ToString("HH:mm:ss") + " " + message + "\n"); }
            catch { }
        }
    }
}
