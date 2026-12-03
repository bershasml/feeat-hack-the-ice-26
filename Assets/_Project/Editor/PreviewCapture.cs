using System;
using System.IO;
using System.Reflection;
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
            Log("setup: playing=" + EditorApplication.isPlaying + ", screen=" + ScreenName);
            if (EditorApplication.isPlaying)
            {
                captureAt = EditorApplication.timeSinceStartup + 6.0;
                EditorApplication.update += Tick;
                Log("setup: registered tick");
                return;
            }

            EditorApplication.ExecuteMenuItem("Window/General/Game");
            bool signedIn = ScreenName != "Register" && ScreenName != "Login" && ScreenName != "Welcome";
            PlayerPrefs.SetInt("delo_ulybki.auth.is_authenticated", signedIn ? 1 : 0);
            PlayerPrefs.Save();
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/App.unity");
            Log("setup: scene opened, entering play mode");
            captureAt = EditorApplication.timeSinceStartup + 6.0;
            EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying) return;

            if (!screenApplied && EditorApplication.timeSinceStartup >= captureAt - 2.5)
            {
                ApplyScreen(ScreenName);
                screenApplied = true;
            }

            if (!captureRequested)
            {
                if (EditorApplication.timeSinceStartup < captureAt) return;
                captureRequested = true;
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
            File.Delete(RequestPath);
            PlayerPrefs.SetInt("delo_ulybki.auth.is_authenticated", 0);
            PlayerPrefs.Save();
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += () => EditorApplication.Exit(0);
        }

        private static void ApplyScreen(string screen)
        {
            var navigator = UnityEngine.Object.FindAnyObjectByType<DeloUlybki.UI.Navigation.ScreenNavigator>();
            if (screen == "Register" || screen == "Login" || screen == "Welcome")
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
