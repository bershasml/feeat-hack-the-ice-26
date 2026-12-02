using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using DeloUlybki.App;
using DeloUlybki.UI.Components;
using DeloUlybki.UI.HUD;
using DeloUlybki.UI.Navigation;
using DeloUlybki.UI.Screens;
using DeloUlybki.UI.MiniGames;
using DeloMiniGames;

namespace DeloUlybki.Editor
{
    /// <summary>
    /// Editor-only builder for the new "Дело улыбки" UI scene.
    /// Menu: Tools -> Дело улыбки -> Собрать App сцену.
    /// </summary>
    public static class ProjectSceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/App.unity";

        // Меняется при правках генератора: после рекомпиляции сцена
        // пересоберётся сама, без ручного запуска меню.
        private const string BuilderVersion = "map-1";
        private const string BuilderVersionKey = "DeloUlybki.SceneBuilderVersion";

        private const string FontsDir = "Assets/_Project/Fonts";
        private const string GeneratedFontsDir = "Assets/_Project/Fonts/Generated";
        private const string SpritesDir = "Assets/_Project/UI/Generated";
        private const string ResourcesDir = "Assets/_Project/Resources";
        private const string LogoSpritePath = "Assets/_Project/UI/Generated/logo_magnifier.png";
        private const string MapArtPath = "Assets/_Project/UI/Art/city_map.png";
        private const string NavIconFolder = "Assets/_Project/UI/Icons/";

        private static readonly string[] NavLabels = { "Главная", "Карта", "Задания", "Профиль" };
        private static readonly string[] NavScreens = { ScreenIds.Main, ScreenIds.Map, ScreenIds.Tasks, ScreenIds.Profile };
        private static readonly string[] NavIcons = { "nav_home", "nav_map", "nav_tasks", "nav_profile" };

        // Здания на карте: id, подпись, ширина таблички и позиция (0..1) от левого нижнего угла картинки
        private static readonly string[] MapIds = { MapBuildingIds.Bureau, MapBuildingIds.Cafe, MapBuildingIds.Shop, MapBuildingIds.Academy, MapBuildingIds.EcoPark };
        private static readonly string[] MapLabels = { "Бюро", "Кафе", "Магазин", "Академия", "Экопарк" };
        private static readonly float[] MapWidths = { 90f, 80f, 110f, 120f, 120f };
        private static readonly float[] MapX = { 0.37f, 0.80f, 0.26f, 0.82f, 0.54f };
        private static readonly float[] MapY = { 0.84f, 0.80f, 0.58f, 0.56f, 0.36f };
        private const string FontRegularPath = FontsDir + "/Nunito-Regular.ttf";
        private const string FontBoldPath = FontsDir + "/Nunito-Bold.ttf";
        private const string FontScriptPath = FontsDir + "/Caveat-Variable.ttf";

        private const string FontRegularAsset = GeneratedFontsDir + "/Nunito-Regular SDF.asset";
        private const string FontBoldAsset = GeneratedFontsDir + "/Nunito-Bold SDF.asset";
        private const string FontScriptAsset = GeneratedFontsDir + "/Caveat SDF.asset";

        private const string CharSet =
            "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯ" +
            "абвгдеёжзийклмнопрстуфхцчшщъыьэюя" +
            "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz" +
            "0123456789 .,!?—–-+:/()%№@#*«»\"'‹›";

        // Палитра из макета (пипетка по скриншоту).
        private static readonly Color Cream = Hex("FFF9EF");
        private static readonly Color Green = Hex("21A666");
        private static readonly Color DarkGreen = Hex("216445");
        private static readonly Color LightGreen = Hex("90CFAA");
        private static readonly Color Gold = Hex("FECA50");
        private static readonly Color Blue = Hex("0C8CE9");
        private static readonly Color FieldBorder = Hex("EBEBEB");
        private static readonly Color DividerColor = Hex("F3EFE8");
        private static readonly Color GrayText = Hex("9E9E9E");
        private static readonly Color SoftGreen = Hex("E3EEDE");
        private static readonly Color White = Color.white;

        private static Sprite _roundLargeFill;
        private static Sprite _roundLargeOutline1;
        private static Sprite _roundLargeOutline2;
        private static Sprite _roundSmallFill;
        private static Sprite _roundSmallOutline1;
        private static Sprite _circleFill;
        private static Sprite _circleOutline;
        private static Sprite _star;
        private static Sprite _smile;

        [MenuItem("Tools/Дело улыбки/Собрать App сцену", priority = 0)]
        public static void BuildAppScene()
        {
            if (Application.isBatchMode)
            {
                BuildAppSceneInternal(false);
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog(
                    "Пересобрать App сцену?",
                    "Файл Assets/_Project/Scenes/App.unity уже существует и будет перезаписан.",
                    "Пересобрать",
                    "Отмена"))
            {
                return;
            }

            BuildAppSceneInternal(false);
        }

        /// <summary>
        /// Builds the scene once, right after the first successful domain reload.
        /// Uses additive mode so the currently open scene is never touched.
        /// </summary>
        [InitializeOnLoadMethod]
        private static void ScheduleFirstBuild()
        {
            if (Application.isBatchMode)
            {
                return;
            }

            EditorApplication.delayCall += TryAutoBuild;
        }

        private static void TryAutoBuild()
        {
            string sessionKey = "DeloUlybki.AutoBuildAttempted." + BuilderVersion;

            if (SessionState.GetBool(sessionKey, false) ||
                EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                // Дождёмся конца компиляции/импорта и попробуем ещё раз.
                EditorApplication.delayCall += TryAutoBuild;
                return;
            }

            bool sceneExists = File.Exists(ScenePath);
            string builtVersion = EditorPrefs.GetString(BuilderVersionKey, string.Empty);
            if (sceneExists && builtVersion == BuilderVersion)
            {
                return;
            }

            if (sceneExists && HasDirtySceneBesidesApp())
            {
                Debug.LogWarning(
                    "[Дело улыбки] Сцена App устарела, но есть несохранённые сцены. " +
                    "Запусти Tools → Дело улыбки → Собрать App сцену вручную.");
                return;
            }

            SessionState.SetBool(sessionKey, true);

            if (sceneExists)
            {
                // Если App-сцена открыта — пересобираем её на месте, без диалогов.
                // Иначе собираем аддитивно, чтобы не закрывать чужую сцену.
                BuildAppSceneInternal(!IsSceneOpen(ScenePath), true);
            }
            else
            {
                BuildAppSceneInternal(true);
            }
        }

        private static bool IsSceneOpen(string path)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                if (SceneManager.GetSceneAt(i).path == path)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasDirtySceneBesidesApp()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.path != ScenePath && scene.isDirty)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool _silentBuild;

        private static void BuildAppSceneInternal(bool background, bool silent = false)
        {
            _silentBuild = background || silent;
            try
            {
                Step("Подготовка папок", 0.02f);
                EnsureFolders();

                Step("Настройки TextMeshPro", 0.08f);
                EnsureTmpSettings(null);

                Step("Шрифты", 0.15f);
                TMP_FontAsset regular = EnsureFontAsset(FontRegularPath, FontRegularAsset);
                TMP_FontAsset bold = EnsureFontAsset(FontBoldPath, FontBoldAsset);
                TMP_FontAsset script = EnsureFontAsset(FontScriptPath, FontScriptAsset);

                if (regular == null)
                {
                    throw new InvalidOperationException(
                        "Не удалось создать TMP-шрифт. Проверь, что файл " + FontRegularPath + " импортирован.");
                }

                bold = bold != null ? bold : regular;
                script = script != null ? script : bold;

                EnsureTmpSettings(regular);

                Step("UI-спрайты", 0.3f);
                EnsureSprites();

                Step("Сборка сцены", 0.55f);
                Scene previousScene = SceneManager.GetActiveScene();
                Scene scene = EditorSceneManager.NewScene(
                    NewSceneSetup.EmptyScene,
                    background ? NewSceneMode.Additive : NewSceneMode.Single);

                try
                {
                    SceneManager.SetActiveScene(scene);
                    BuildScene(regular, bold, script);

                    Step("Сохранение", 0.92f);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene, ScenePath);
                    EditorPrefs.SetString(BuilderVersionKey, BuilderVersion);
                    AddSceneToBuildSettings();

                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();

                    Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);

                    Debug.Log("[Дело улыбки] App сцена собрана: " + ScenePath);
                }
                finally
                {
                    if (background)
                    {
                        if (previousScene.IsValid())
                        {
                            SceneManager.SetActiveScene(previousScene);
                        }

                        if (scene.IsValid() && scene.isLoaded)
                        {
                            EditorSceneManager.CloseScene(scene, true);
                        }
                    }
                }

                if (!background && !silent && !Application.isBatchMode)
                {
                    EditorUtility.DisplayDialog(
                        "Готово",
                        "Сцена App собрана.\n\nОткрой Assets/_Project/Scenes/App.unity и нажми Play.\n\n" +
                        "Если TMP-шрифт выглядит не так — замени PNG/шрифт в _Project/Fonts и пересобери сцену.",
                        "OK");
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (!background && !Application.isBatchMode)
                {
                    EditorUtility.DisplayDialog("Ошибка сборки", e.Message, "OK");
                }
            }
            finally
            {
                _silentBuild = false;
                EditorUtility.ClearProgressBar();
            }
        }

        [MenuItem("Tools/Дело улыбки/Пересоздать UI-спрайты", priority = 20)]
        public static void RebuildSprites()
        {
            try
            {
                EnsureFolders();
                EnsureSprites(true);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[Дело улыбки] UI-спрайты пересозданы.");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        [MenuItem("Tools/Дело улыбки/Открыть App сцену", priority = 21)]
        public static void OpenAppScene()
        {
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
            else
            {
                EditorUtility.DisplayDialog("Сцена не найдена", ScenePath + " ещё не создана.", "OK");
            }
        }

        [MenuItem("Tools/Дело улыбки/Сбросить локальную авторизацию", priority = 40)]
        public static void ResetLocalAuth()
        {
            PlayerPrefs.DeleteKey("delo_ulybki.auth.is_authenticated");
            PlayerPrefs.DeleteKey("delo_ulybki.auth.email");
            PlayerPrefs.Save();
            Debug.Log("[Дело улыбки] Локальная авторизация сброшена — при Play откроется Welcome.");
        }

        // ------------------------------------------------------------------
        // Scene
        // ------------------------------------------------------------------

        private static void BuildScene(TMP_FontAsset regular, TMP_FontAsset bold, TMP_FontAsset script)
        {
            // Camera: только заливка фоном, UI рисуется Canvas-ом.
            GameObject cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraGo.tag = "MainCamera";
            Camera camera = cameraGo.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Cream;
            camera.orthographic = true;
            camera.cullingMask = 0;
            camera.depth = -1;

            // EventSystem под новый Input System (в проекте activeInputHandler: 1).
            GameObject eventSystemGo = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            // Экшен-ссылки назначаются автоматически в OnEnable при запуске.
            // Явный AssignDefaultActions в редакторе создаёт несохраняемые ссылки.
            eventSystemGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            eventSystemGo.AddComponent<StandaloneInputModule>();
#endif

            // Canvas
            GameObject canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(390f, 844f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;

            // Фон на весь экран.
            Image background = CreateImage("Background", canvasGo.transform, null, Cream, Image.Type.Simple, false);
            Stretch(background.rectTransform);

            // App + навигация
            GameObject appGo = new GameObject("App");
            ScreenNavigator navigator = appGo.AddComponent<ScreenNavigator>();
            AppBootstrap bootstrap = appGo.AddComponent<AppBootstrap>();

            // GameManager из старой логики: HUD получает реальные монеты/энергию/XP.
            GameObject gameManagerGo = new GameObject("GameManager");
            var gameManager = gameManagerGo.AddComponent<Ulybograd.Core.GameManager>();
            ConfigureGameManager(gameManager);

            // Панели
            GameObject welcomePanel = CreatePanel("WelcomePanel", canvasGo.transform);
            GameObject registerPanel = CreatePanel("RegisterPanel", canvasGo.transform);
            GameObject loginPanel = CreatePanel("LoginPanel", canvasGo.transform);
            GameObject mainPanel = CreatePanel("MainPanel", canvasGo.transform);

            BuildWelcome(welcomePanel, navigator, regular, bold, script);
            BuildRegisterScreen(registerPanel, bootstrap, navigator, regular, bold);
            BuildAuthScreen(loginPanel, bootstrap, navigator, AuthScreenController.Mode.Login, regular, bold);
            BuildMain(mainPanel, bootstrap, navigator, regular, bold);
            GameObject mapPanel = BuildMap(canvasGo.transform, navigator, regular, bold);

            // Навигация
            SerializedObject navSo = new SerializedObject(navigator);
            SerializedProperty screens = navSo.FindProperty("screens");
            screens.arraySize = 5;
            SetScreen(screens, 0, ScreenIds.Welcome, welcomePanel);
            SetScreen(screens, 1, ScreenIds.Register, registerPanel);
            SetScreen(screens, 2, ScreenIds.Login, loginPanel);
            SetScreen(screens, 3, ScreenIds.Main, mainPanel);
            SetScreen(screens, 4, ScreenIds.Map, mapPanel);
            navSo.FindProperty("initialScreenId").stringValue = ScreenIds.Welcome;
            navSo.ApplyModifiedPropertiesWithoutUndo();

            // AppBootstrap
            SerializedObject bootSo = new SerializedObject(bootstrap);
            bootSo.FindProperty("navigator").objectReferenceValue = navigator;
            bootSo.FindProperty("welcomeScreenId").stringValue = ScreenIds.Welcome;
            bootSo.FindProperty("mainScreenId").stringValue = ScreenIds.Main;
            bootSo.ApplyModifiedPropertiesWithoutUndo();

            // Стартовое состояние панелей.
            welcomePanel.SetActive(true);
            registerPanel.SetActive(false);
            loginPanel.SetActive(false);
            mainPanel.SetActive(false);
            mapPanel.SetActive(false);
        }

        private static GameObject CreatePanel(string name, Transform parent)
        {
            GameObject panel = NewUI(name, parent);
            RectTransform rt = panel.GetComponent<RectTransform>();
            Stretch(rt);
            Image image = panel.AddComponent<Image>();
            image.color = Cream;
            image.raycastTarget = false;
            return panel;
        }

        private static void ConfigureGameManager(Ulybograd.Core.GameManager gameManager)
        {
            var so = new SerializedObject(gameManager);
            SerializedProperty configs = so.FindProperty("investigationConfigs");
            if (configs == null)
            {
                return;
            }

            var config = AssetDatabase.LoadAssetAtPath<Ulybograd.Features.Investigations.InvestigationConfig>(
                "Assets/_Game/Features/Investigations/Configs/MissingSmiles.asset");

            configs.arraySize = config != null ? 1 : 0;
            if (config != null)
            {
                configs.GetArrayElementAtIndex(0).objectReferenceValue = config;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetScreen(SerializedProperty screens, int index, string id, GameObject root)
        {
            SerializedProperty entry = screens.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("id").stringValue = id;
            entry.FindPropertyRelative("root").objectReferenceValue = root;
        }

        // ------------------------------------------------------------------
        // Welcome
        // ------------------------------------------------------------------

        private static void BuildWelcome(GameObject panel, ScreenNavigator navigator, TMP_FontAsset regular, TMP_FontAsset bold, TMP_FontAsset script)
        {
            var controller = panel.AddComponent<WelcomeScreenController>();

            // Логотип: лупа с улыбкой и звездой (PNG из Figma)
            Sprite logoSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LogoSpritePath);
            if (logoSprite == null)
                Debug.LogWarning("Не найден логотип: " + LogoSpritePath + ". Проверь путь и Texture Type = Sprite (2D and UI).");

            Image logo = CreateImage("LogoImage", panel.transform, logoSprite, White, Image.Type.Simple, false);
            SetTopCenter(logo.rectTransform, 0f, 110f, 120f, 120f);

            TextMeshProUGUI logoText = CreateText(
                "LogoText", panel.transform, "Бюро улыбок", 68f, DarkGreen,
                TextAlignmentOptions.Center, bold, FontStyles.Bold | FontStyles.UpperCase);
            SetTopCenter(logoText.rectTransform, 0f, 240f, 340f, 160f);

            TextMeshProUGUI slogan = CreateText(
                "Slogan", panel.transform, "<u>Раскрой дело. Найди улыбку</u>", 20f, DarkGreen,
                TextAlignmentOptions.Center, bold);
            SetTopCenter(slogan.rectTransform, 0f, 410f, 330f, 60f);

            // Кнопки
            Button login = CreateButton(
                "LoginButton", panel.transform, "Войти",
                Green, Color.clear, 0f, Cream, 20f, bold, FontStyles.Bold);
            SetBottomCenter(login.GetComponent<RectTransform>(), 0f, 172f, 322f, 60f);

            Button register = CreateButton(
                "RegisterButton", panel.transform, "Зарегистрироваться",
                Cream, LightGreen, 1f, DarkGreen, 20f, regular, FontStyles.Normal);
            SetBottomCenter(register.GetComponent<RectTransform>(), 0f, 98f, 322f, 60f);

            var so = new SerializedObject(controller);
            so.FindProperty("navigator").objectReferenceValue = navigator;
            so.FindProperty("loginButton").objectReferenceValue = login;
            so.FindProperty("registerButton").objectReferenceValue = register;
            so.FindProperty("loginScreenId").stringValue = ScreenIds.Login;
            so.FindProperty("registerScreenId").stringValue = ScreenIds.Register;
            so.FindProperty("mainScreenId").stringValue = ScreenIds.Main;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------
        // Register / Login
        // ------------------------------------------------------------------

        private static void BuildAuthScreen(
            GameObject panel,
            AppBootstrap app,
            ScreenNavigator navigator,
            AuthScreenController.Mode mode,
            TMP_FontAsset regular,
            TMP_FontAsset bold)
        {
            bool isRegister = mode == AuthScreenController.Mode.Register;
            string title = isRegister ? "Регистрация" : "Вход";
            string subtitle = isRegister ? "Создавай свой мир\nв Бюро Улыбок" : "С возвращением\nв Бюро улыбок";
            string submitText = isRegister ? "Продолжить" : "Войти";
            string secondaryText = isRegister
                ? "Уже есть аккаунт? Войти"
                : "Нет аккаунта? Зарегистрироваться";

            var controller = panel.AddComponent<AuthScreenController>();

            Button back = CreateBackButton(panel.transform, bold);
            SetTopLeft(back.GetComponent<RectTransform>(), 30f, 56f, 48f, 48f);

            TextMeshProUGUI titleText = CreateText(
                "Title", panel.transform, title, 32f, DarkGreen,
                TextAlignmentOptions.Left, bold, FontStyles.Bold);
            SetTopLeft(titleText.rectTransform, 30f, 128f, 330f, 44f);

            TextMeshProUGUI subtitleText = CreateText(
                "Subtitle", panel.transform, subtitle, 18f, DarkGreen,
                TextAlignmentOptions.TopLeft, regular);
            subtitleText.lineSpacing = 6f;
            SetTopLeft(subtitleText.rectTransform, 30f, 184f, 330f, 60f);

            TMP_InputField email = CreateInputField(
                "EmailInput", panel.transform, "Email", false, regular);
            SetTopLeft(email.GetComponent<RectTransform>(), 30f, 278f, 330f, 60f);

            TMP_InputField password = CreateInputField(
                "PasswordInput", panel.transform, "Password", true, regular);
            SetTopLeft(password.GetComponent<RectTransform>(), 30f, 354f, 330f, 60f);

            Button submit = CreateButton(
                "SubmitButton", panel.transform, submitText,
                Green, Color.clear, 0f, Cream, 20f, bold, FontStyles.Bold);
            SetTopLeft(submit.GetComponent<RectTransform>(), 30f, 452f, 330f, 66f);

            TextMeshProUGUI feedback = CreateText(
                "Feedback", panel.transform, string.Empty, 15f, Hex("D9534F"),
                TextAlignmentOptions.Center, regular);
            SetTopLeft(feedback.rectTransform, 30f, 524f, 330f, 20f);

            // Разделитель: две линии с зазором, как в макете.
            Image dividerLeft = CreateImage(
                "DividerLeft", panel.transform, null, DividerColor, Image.Type.Simple, false);
            SetTopLeft(dividerLeft.rectTransform, 45f, 556f, 118f, 2f);

            Image dividerRight = CreateImage(
                "DividerRight", panel.transform, null, DividerColor, Image.Type.Simple, false);
            SetTopRight(dividerRight.rectTransform, 30f, 556f, 118f, 2f);

            Button secondary = CreateButton(
                "SecondaryButton", panel.transform, secondaryText,
                Cream, Hex("E9E9E9"), 2f, Hex("E9E9E9"), 17f, regular, FontStyles.Normal);
            SetTopLeft(secondary.GetComponent<RectTransform>(), 30f, 596f, 330f, 66f);

            var so = new SerializedObject(controller);
            so.FindProperty("app").objectReferenceValue = app;
            so.FindProperty("navigator").objectReferenceValue = navigator;
            so.FindProperty("mode").enumValueIndex = (int)mode;
            so.FindProperty("mainScreenId").stringValue = ScreenIds.Main;
            so.FindProperty("loginScreenId").stringValue = ScreenIds.Login;
            so.FindProperty("registerScreenId").stringValue = ScreenIds.Register;
            so.FindProperty("welcomeScreenId").stringValue = ScreenIds.Welcome;
            so.FindProperty("emailInput").objectReferenceValue = email;
            so.FindProperty("passwordInput").objectReferenceValue = password;
            so.FindProperty("submitButton").objectReferenceValue = submit;
            so.FindProperty("backButton").objectReferenceValue = back;
            so.FindProperty("secondaryButton").objectReferenceValue = secondary;
            so.FindProperty("feedbackText").objectReferenceValue = feedback;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildRegisterScreen(
    GameObject panel,
    AppBootstrap app,
    ScreenNavigator navigator,
    TMP_FontAsset regular,
    TMP_FontAsset bold)
        {
            var controller = panel.AddComponent<RegisterScreenController>();

            Button back = CreateBackButton(panel.transform, bold);
            SetTopLeft(back.GetComponent<RectTransform>(), 30f, 56f, 48f, 48f);

            TextMeshProUGUI titleText = CreateText(
                "Title", panel.transform, "Регистрация", 32f, DarkGreen,
                TextAlignmentOptions.Left, bold, FontStyles.Bold);
            SetTopLeft(titleText.rectTransform, 30f, 128f, 330f, 44f);

            TextMeshProUGUI subtitleText = CreateText(
                "Subtitle", panel.transform, "Создавай аккаунт, чтобы\nначать расследования", 18f, DarkGreen,
                TextAlignmentOptions.TopLeft, regular);
            subtitleText.lineSpacing = 6f;
            SetTopLeft(subtitleText.rectTransform, 30f, 184f, 330f, 60f);

            TMP_InputField nameIn = CreateInputField(
                "NameInput", panel.transform, "Как к тебе обращаться?", false, regular);
            nameIn.contentType = TMP_InputField.ContentType.Standard;
            SetTopLeft(nameIn.GetComponent<RectTransform>(), 30f, 262f, 330f, 56f);

            TMP_InputField phoneIn = CreateInputField(
                "PhoneInput", panel.transform, "+7 (___) ___-__-__", false, regular);
            phoneIn.contentType = TMP_InputField.ContentType.Standard; // формат делает PhoneMaskInput
            phoneIn.keyboardType = TouchScreenKeyboardType.PhonePad;
            phoneIn.gameObject.AddComponent<PhoneMaskInput>();
            SetTopLeft(phoneIn.GetComponent<RectTransform>(), 30f, 334f, 330f, 56f);

            Toggle agree = CreateCheckbox(panel.transform);
            SetTopLeft(agree.GetComponent<RectTransform>(), 30f, 406f, 22f, 22f);

            TextMeshProUGUI agreeText = CreateText(
                "AgreeText", panel.transform,
                "Я согласен с <b><color=#21A666><u>условиями\nиспользования</u></color></b>",
                15f, DarkGreen, TextAlignmentOptions.TopLeft, regular);
            SetTopLeft(agreeText.rectTransform, 64f, 400f, 296f, 44f);

            TextMeshProUGUI feedback = CreateText(
                "Feedback", panel.transform, string.Empty, 15f, Hex("D9534F"),
                TextAlignmentOptions.Center, regular);
            SetTopLeft(feedback.rectTransform, 30f, 458f, 330f, 20f);

            Button submit = CreateButton(
                "SubmitButton", panel.transform, "Создать аккаунт",
                Green, Color.clear, 0f, Cream, 20f, bold, FontStyles.Bold);
            SetTopLeft(submit.GetComponent<RectTransform>(), 30f, 486f, 330f, 60f);

            Button loginLink = CreateLinkButton(
                "LoginLinkButton", panel.transform,
                "Уже есть аккаунт? <b><color=#21A666>Войти</color></b>",
                16f, DarkGreen, regular);
            SetTopLeft(loginLink.GetComponent<RectTransform>(), 30f, 566f, 330f, 28f);

            var so = new SerializedObject(controller);
            so.FindProperty("app").objectReferenceValue = app;
            so.FindProperty("navigator").objectReferenceValue = navigator;
            so.FindProperty("mainScreenId").stringValue = ScreenIds.Main;
            so.FindProperty("loginScreenId").stringValue = ScreenIds.Login;
            so.FindProperty("welcomeScreenId").stringValue = ScreenIds.Welcome;
            so.FindProperty("nameInput").objectReferenceValue = nameIn;
            so.FindProperty("phoneInput").objectReferenceValue = phoneIn;
            so.FindProperty("agreeToggle").objectReferenceValue = agree;
            so.FindProperty("submitButton").objectReferenceValue = submit;
            so.FindProperty("backButton").objectReferenceValue = back;
            so.FindProperty("loginLinkButton").objectReferenceValue = loginLink;
            so.FindProperty("feedbackText").objectReferenceValue = feedback;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Галочка: белый квадрат с обводкой и зелёной отметкой
        private static Toggle CreateCheckbox(Transform parent)
        {
            GameObject root = NewUI("AgreeCheckbox", parent);
            Image box = root.AddComponent<Image>();
            box.sprite = _roundSmallFill;
            box.type = Image.Type.Sliced;
            box.color = White;

            Image outline = CreateImage(
                "Outline", root.transform, _roundSmallOutline1, FieldBorder, Image.Type.Sliced, false);
            Stretch(outline.rectTransform);

            Image mark = CreateImage(
                "Checkmark", root.transform, _roundSmallFill, Green, Image.Type.Sliced, false);
            Stretch(mark.rectTransform, 5f, 5f, 5f, 5f);

            Toggle toggle = root.AddComponent<Toggle>();
            toggle.targetGraphic = box;
            toggle.graphic = mark;
            toggle.isOn = false;
            return toggle;
        }

        private static Button CreateBackButton(Transform parent, TMP_FontAsset font)
        {
            GameObject root = NewUI("BackButton", parent);
            Image image = root.AddComponent<Image>();
            image.sprite = _circleFill;
            image.type = Image.Type.Simple;
            image.color = White;
            image.raycastTarget = true;

            Image outline = CreateImage("Outline", root.transform, _circleOutline, Hex("E3EBE8"), Image.Type.Simple, false);
            Stretch(outline.rectTransform);

            Button button = root.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.96f, 0.96f, 0.96f, 1f);
            colors.pressedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            TextMeshProUGUI arrow = CreateText(
                "Arrow", root.transform, "‹", 34f, DarkGreen,
                TextAlignmentOptions.Center, font, FontStyles.Bold);
            Stretch(arrow.rectTransform, 0f, 2f, 0f, 2f);

            return button;
        }

        private static TMP_InputField CreateInputField(
            string name,
            Transform parent,
            string placeholderText,
            bool password,
            TMP_FontAsset font)
        {
            GameObject root = NewUI(name, parent);
            Image fill = root.AddComponent<Image>();
            fill.sprite = _roundLargeFill;
            fill.type = Image.Type.Sliced;
            fill.color = White;
            fill.raycastTarget = true;

            Image outline = CreateImage(
                "Outline", root.transform, _roundLargeOutline1, FieldBorder, Image.Type.Sliced, false);
            Stretch(outline.rectTransform);

            GameObject area = NewUI("Text Area", root.transform);
            RectTransform areaRect = area.GetComponent<RectTransform>();
            Stretch(areaRect, 18f, 18f, 0f, 0f);
            area.AddComponent<RectMask2D>();

            TextMeshProUGUI text = CreateText(
                "Text", area.transform, string.Empty, 18f, DarkGreen,
                TextAlignmentOptions.MidlineLeft, font);
            Stretch(text.rectTransform);
            text.textWrappingMode = TextWrappingModes.NoWrap;

            TextMeshProUGUI placeholder = CreateText(
                "Placeholder", area.transform, placeholderText, 18f, GrayText,
                TextAlignmentOptions.MidlineLeft, font);
            Stretch(placeholder.rectTransform);
            placeholder.textWrappingMode = TextWrappingModes.NoWrap;

            TMP_InputField input = root.AddComponent<TMP_InputField>();
            input.textViewport = areaRect;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.targetGraphic = fill;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.contentType = password
                ? TMP_InputField.ContentType.Password
                : TMP_InputField.ContentType.EmailAddress;
            input.characterLimit = 0;
            input.caretColor = Green;
            input.selectionColor = new Color(Green.r, Green.g, Green.b, 0.3f);
            input.pointSize = 18f;
            input.fontAsset = font;
            input.onFocusSelectAll = false;
            input.resetOnDeActivation = false;

            var label = root.AddComponent<InputFieldLabel>();
            var so = new SerializedObject(label);
            so.FindProperty("label").stringValue = placeholderText;
            so.FindProperty("labelColor").colorValue = GrayText;
            so.ApplyModifiedPropertiesWithoutUndo();

            return input;
        }

        // ------------------------------------------------------------------
        // Main
        // ------------------------------------------------------------------

        private static void BuildMain(
            GameObject panel,
            AppBootstrap app,
            ScreenNavigator navigator,
            TMP_FontAsset regular,
            TMP_FontAsset bold)
        {
            var controller = panel.AddComponent<MainScreenController>();
            var hud = panel.AddComponent<MainHudView>();

    

            // Верх слева: пилюля с монетами
            GameObject coinsPill = CreateRoundedBox(
                "CoinsPill", panel.transform, _roundSmallFill, _roundSmallOutline1, White, SoftGreen);
            SetTopLeft(coinsPill.GetComponent<RectTransform>(), 24f, 56f, 110f, 40f);

            TextMeshProUGUI coinsText = CreateText(
                "CoinsText", coinsPill.transform, "240", 18f, DarkGreen,
                TextAlignmentOptions.Center, bold, FontStyles.Bold);
            Stretch(coinsText.rectTransform);

            // Верх справа: кнопка настроек (пока это выход из аккаунта)
            Button settings = CreateButton(
                "SettingsButton", panel.transform, "", White, LightGreen, 1f,
                DarkGreen, 18f, regular, FontStyles.Normal);
            SetTopRight(settings.GetComponent<RectTransform>(), 24f, 56f, 40f, 40f);

            // Заголовок и подзаголовок
            TextMeshProUGUI title = CreateText(
                "Title", panel.transform, "Добро пожаловать в Бюро!", 32f, DarkGreen,
                TextAlignmentOptions.Left, bold, FontStyles.Bold);
            SetTopLeft(title.rectTransform, 24f, 116f, 342f, 76f);

            TextMeshProUGUI subtitle = CreateText(
                "Subtitle", panel.transform, "Сегодня тебя ждёт новое расследование", 14f, Green,
                TextAlignmentOptions.Left, regular);
            SetTopLeft(subtitle.rectTransform, 24f, 202f, 342f, 22f);

            // Белая карточка с кнопкой "Продолжить"
            GameObject hero = CreateRoundedBox(
                "HeroCard", panel.transform, _roundLargeFill, _roundLargeOutline1, White, SoftGreen);
            SetTopLeft(hero.GetComponent<RectTransform>(), 24f, 236f, 342f, 200f);

            Button cont = CreateButton(
                "ContinueButton", hero.transform, "Продолжить", Green, Green, 0f,
                White, 17f, regular, FontStyles.Bold);
            SetBottomCenter(cont.GetComponent<RectTransform>(), 0f, 20f, 290f, 52f);

            // Плитки 2x2
            Button cases = CreateTile(panel.transform, "CasesTile", "Мои дела", "Расследуй загадки",
                Hex("D6F0E3"), 24f, 456f, regular, bold);
            Button puzzles = CreateTile(panel.transform, "PuzzlesTile", "Головоломки", "Проверь логику",
                Hex("E6E1F9"), 201f, 456f, regular, bold);
            Button rewards = CreateTile(panel.transform, "RewardsTile", "Награды", "Собирай достижения",
                Hex("FDEBD0"), 24f, 578f, regular, bold);
            Button characters = CreateTile(panel.transform, "CharactersTile", "Персонажи", "Знакомься с командой",
                Hex("C9E6FA"), 201f, 578f, regular, bold);

            // Нижняя панель с 5 вкладками (без логики, первая вкладка активна)
            BuildBottomNav(panel.transform, 0, navigator, regular, bold);

            var controllerSo = new SerializedObject(controller);
            controllerSo.FindProperty("app").objectReferenceValue = app;
            controllerSo.FindProperty("navigator").objectReferenceValue = navigator;
            controllerSo.FindProperty("logoutButton").objectReferenceValue = settings;
            controllerSo.FindProperty("welcomeScreenId").stringValue = ScreenIds.Welcome;
            controllerSo.ApplyModifiedPropertiesWithoutUndo();

            // MainHudView: монеты подключаем, энергию, XP и ранг в макете нет
            var hudSo = new SerializedObject(hud);
            hudSo.FindProperty("coinsText").objectReferenceValue = coinsText;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            BuildMiniGames(panel, puzzles, regular, bold);
        }
        

        // ------------------------------------------------------------------
        // Нижняя навигация (одинаковая на всех вкладках, activeIndex подсвечивает текущую)
        // ------------------------------------------------------------------
        private static void BuildBottomNav(Transform parent, int activeIndex, ScreenNavigator navigator,
            TMP_FontAsset regular, TMP_FontAsset bold)
        {
            GameObject bar = NewUI("BottomNav", parent);
            SetBottomCenter(bar.GetComponent<RectTransform>(), 0f, 0f, 390f, 76f);
            bar.AddComponent<Image>().color = Color.white;

            var tabs = new Button[NavLabels.Length];
            float w = 390f / NavLabels.Length;

            for (int i = 0; i < NavLabels.Length; i++)
            {
                bool active = i == activeIndex;
                Color tint = active ? Green : GrayText;

                Button tab = CreateLinkButton("Tab_" + i, bar.transform, NavLabels[i], 13f, tint, active ? bold : regular);
                SetBottomLeft(tab.GetComponent<RectTransform>(), i * w, 8f, w, 24f);
                tabs[i] = tab;

                // Иконка необязательна: нет файла, значит, только подпись
                Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>(NavIconFolder + NavIcons[i] + ".png");
                if (icon != null)
                {
                    GameObject ic = NewUI("Icon_" + i, bar.transform);
                    SetBottomLeft(ic.GetComponent<RectTransform>(), i * w + (w - 28f) * 0.5f, 36f, 28f, 28f);
                    Image img = ic.AddComponent<Image>();
                    img.sprite = icon;
                    img.color = tint;
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                }
            }

            var nav = bar.AddComponent<BottomNavBar>();
            var so = new SerializedObject(nav);
            so.FindProperty("navigator").objectReferenceValue = navigator;

            SerializedProperty tabsProp = so.FindProperty("tabButtons");
            SerializedProperty idsProp = so.FindProperty("screenIds");
            tabsProp.arraySize = tabs.Length;
            idsProp.arraySize = tabs.Length;
            for (int i = 0; i < tabs.Length; i++)
            {
                tabsProp.GetArrayElementAtIndex(i).objectReferenceValue = tabs[i];
                idsProp.GetArrayElementAtIndex(i).stringValue = NavScreens[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------
        // Экран "Карта": фон города, плашки монет/энергии/XP, таблички зданий, навигация
        // ------------------------------------------------------------------
        private static GameObject BuildMap(Transform canvas, ScreenNavigator navigator,
            TMP_FontAsset regular, TMP_FontAsset bold)
        {
            GameObject panel = NewUI("MapPanel", canvas);
            Stretch(panel.GetComponent<RectTransform>());
            panel.AddComponent<Image>().color = Hex("0F1626"); // запасной тёмный фон

            // Картинка карты заполняет экран с обрезкой по краям; таблички привязаны к ней
            GameObject mapGo = NewUI("MapImage", panel.transform);
            Stretch(mapGo.GetComponent<RectTransform>());
            Image mapImg = mapGo.AddComponent<Image>();
            mapImg.raycastTarget = false;

            Sprite mapSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MapArtPath);
            if (mapSprite != null)
            {
                mapImg.sprite = mapSprite;
                AspectRatioFitter fit = mapGo.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = mapSprite.rect.width / mapSprite.rect.height;
            }
            else
            {
                mapImg.color = Color.clear;
            }

            // Таблички зданий
            var buildings = new Button[MapIds.Length];
            for (int i = 0; i < MapIds.Length; i++)
            {
                Button b = CreateButton(
                    "Building_" + MapIds[i], mapGo.transform, MapLabels[i],
                    new Color(0.08f, 0.11f, 0.18f, 0.9f), new Color(1f, 1f, 1f, 0.55f), 2f,
                    Color.white, 16f, bold, FontStyles.Bold);

                RectTransform rt = b.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(MapX[i], MapY[i]);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(MapWidths[i], 40f);
                rt.anchoredPosition = Vector2.zero;
                buildings[i] = b;
            }

            // Плашки сверху (пока статичные, потом подключим к логике напарника)
            BuildHudChip(panel.transform, "CoinsChip", 24f, 104f, _circleFill, Gold, "240", bold);
            BuildHudChip(panel.transform, "EnergyChip", 136f, 104f, _circleFill, Blue, "5/5", bold);
            BuildHudChip(panel.transform, "XpChip", 248f, 96f, _star, Gold, "0", bold);

            BuildBottomNav(panel.transform, 1, navigator, regular, bold);

            var ctrl = panel.AddComponent<MapScreenController>();
            var so = new SerializedObject(ctrl);
            SerializedProperty arr = so.FindProperty("buildings");
            arr.arraySize = buildings.Length;
            for (int i = 0; i < buildings.Length; i++)
            {
                SerializedProperty el = arr.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("id").stringValue = MapIds[i];
                el.FindPropertyRelative("button").objectReferenceValue = buildings[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            return panel;
        }

        private static void BuildHudChip(Transform parent, string name, float x, float w,
            Sprite iconSprite, Color iconColor, string value, TMP_FontAsset bold)
        {
            GameObject chip = NewUI(name, parent);
            SetTopLeft(chip.GetComponent<RectTransform>(), x, 56f, w, 40f);
            Image bg = chip.AddComponent<Image>();
            bg.sprite = _roundLargeFill;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.08f, 0.11f, 0.18f, 0.85f);
            bg.raycastTarget = false;

            GameObject icon = NewUI("Icon", chip.transform);
            SetMiddleLeft(icon.GetComponent<RectTransform>(), 8f, 0f, 24f, 24f);
            Image iconImg = icon.AddComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.color = iconColor;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            TextMeshProUGUI text = CreateText(
                "Value", chip.transform, value, 18f, Color.white,
                TextAlignmentOptions.Left, bold, FontStyles.Bold);
            SetMiddleLeft(text.rectTransform, 40f, 0f, w - 46f, 28f);
        }

        // ------------------------------------------------------------------
        // Мини-игры: меню из трёх игр и панель игры поверх главного экрана
        // ------------------------------------------------------------------

        private static void BuildMiniGames(GameObject mainPanel, Button openButton, TMP_FontAsset regular, TMP_FontAsset bold)
        {
            // Хаб вешаем на MainPanel: он всегда активен и слушает кнопку "Головоломки"
            var hub = mainPanel.AddComponent<MiniGamesHub>();

            // Корень: кремовый фон, перекрывает главный экран, пока открыт
            GameObject root = NewUI("MiniGames", mainPanel.transform);
            Stretch(root.GetComponent<RectTransform>());
            root.AddComponent<Image>().color = Cream;
            root.SetActive(false);

            // Меню с тремя играми
            GameObject menu = NewUI("Menu", root.transform);
            Stretch(menu.GetComponent<RectTransform>());

            TextMeshProUGUI title = CreateText(
                "Title", menu.transform, "Головоломки", 32f, DarkGreen,
                TextAlignmentOptions.Left, bold, FontStyles.Bold);
            SetTopLeft(title.rectTransform, 30f, 140f, 330f, 44f);

            Button hidden = CreateButton(
                "HiddenGameButton", menu.transform, "Бюро находок",
                Green, Color.clear, 0f, Cream, 20f, bold, FontStyles.Bold);
            SetTopLeft(hidden.GetComponent<RectTransform>(), 30f, 240f, 330f, 66f);

            Button match = CreateButton(
                "Match3Button", menu.transform, "Витрина",
                Green, Color.clear, 0f, Cream, 20f, bold, FontStyles.Bold);
            SetTopLeft(match.GetComponent<RectTransform>(), 30f, 326f, 330f, 66f);

            Button word = CreateButton(
                "WordButton", menu.transform, "Шифр бюро",
                Green, Color.clear, 0f, Cream, 20f, bold, FontStyles.Bold);
            SetTopLeft(word.GetComponent<RectTransform>(), 30f, 412f, 330f, 66f);

            Button back = CreateLinkButton(
                "BackButton", menu.transform, "Назад", 16f, DarkGreen, regular);
            SetTopLeft(back.GetComponent<RectTransform>(), 30f, 500f, 330f, 28f);

            // Панель игры: сохраняет пропорции 1080×1920 внутри экрана
            GameObject panelGo = NewUI("GamePanel", root.transform);
            Stretch(panelGo.GetComponent<RectTransform>());

            AspectRatioFitter fit = panelGo.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 1080f / 1920f;

            MiniGamesPanel gamePanel = panelGo.AddComponent<MiniGamesPanel>();
            panelGo.SetActive(false);

            var so = new SerializedObject(hub);
            so.FindProperty("openButton").objectReferenceValue = openButton;
            so.FindProperty("root").objectReferenceValue = root;
            so.FindProperty("menuRoot").objectReferenceValue = menu;
            so.FindProperty("gamePanel").objectReferenceValue = gamePanel;
            so.FindProperty("hiddenButton").objectReferenceValue = hidden;
            so.FindProperty("matchButton").objectReferenceValue = match;
            so.FindProperty("wordButton").objectReferenceValue = word;
            so.FindProperty("backButton").objectReferenceValue = back;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Button CreateTile(
            Transform parent,
            string name,
            string titleText,
            string descText,
            Color fill,
            float x,
            float y,
            TMP_FontAsset regular,
            TMP_FontAsset bold)
        {
            GameObject tile = CreateRoundedBox(
                name, parent, _roundLargeFill, _roundLargeOutline1, fill, White);
            SetTopLeft(tile.GetComponent<RectTransform>(), x, y, 165f, 110f);

            Image img = tile.GetComponent<Image>();
            img.raycastTarget = true;
            Button button = tile.AddComponent<Button>();
            button.targetGraphic = img;

            TextMeshProUGUI t = CreateText(
                "Title", tile.transform, titleText, 12f, Color.black,
                TextAlignmentOptions.Left, bold, FontStyles.Bold);
            SetMiddleLeft(t.rectTransform, 20f, -10f, 200f, 20f);

            TextMeshProUGUI d = CreateText(
                "Desc", tile.transform, descText, 10f, Color.black,
                TextAlignmentOptions.Left, regular);
            SetMiddleLeft(d.rectTransform, 20f, -25f, 200f, 16f);

            return button;
        }

        private static TMP_Text CreateHudChip(Transform parent, string name, string text, float x, TMP_FontAsset font)
        {
            GameObject chip = CreateRoundedBox(
                name, parent, _roundSmallFill, _roundSmallOutline1, White, SoftGreen);
            SetTopLeft(chip.GetComponent<RectTransform>(), x, 0f, 100f, 46f);

            TextMeshProUGUI label = CreateText(
                "Label", chip.transform, text, 13f, DarkGreen,
                TextAlignmentOptions.Center, font);
            Stretch(label.rectTransform, 4f, 4f, 0f, 0f);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }

        // ------------------------------------------------------------------
        // UI helpers
        // ------------------------------------------------------------------

        private static GameObject NewUI(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static Image CreateImage(
            string name,
            Transform parent,
            Sprite sprite,
            Color color,
            Image.Type type,
            bool raycastTarget)
        {
            GameObject go = NewUI(name, parent);
            Image image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.type = type;
            image.raycastTarget = raycastTarget;
            return image;
        }

        private static GameObject CreateRoundedBox(
            string name,
            Transform parent,
            Sprite fillSprite,
            Sprite outlineSprite,
            Color fillColor,
            Color outlineColor)
        {
            GameObject root = NewUI(name, parent);
            Image fill = root.AddComponent<Image>();
            fill.sprite = fillSprite;
            fill.type = Image.Type.Sliced;
            fill.color = fillColor;
            fill.raycastTarget = false;

            Image outline = CreateImage(
                "Outline", root.transform, outlineSprite, outlineColor, Image.Type.Sliced, false);
            Stretch(outline.rectTransform);

            return root;
        }

        private static Button CreateButton(
            string name,
            Transform parent,
            string text,
            Color fillColor,
            Color outlineColor,
            float outlineWidth,
            Color textColor,
            float fontSize,
            TMP_FontAsset font,
            FontStyles style)
        {
            GameObject root = NewUI(name, parent);
            Image fill = root.AddComponent<Image>();
            fill.sprite = _roundLargeFill;
            fill.type = Image.Type.Sliced;
            fill.color = fillColor;
            fill.raycastTarget = true;

            Button button = root.AddComponent<Button>();
            button.targetGraphic = fill;
            button.transition = Selectable.Transition.ColorTint;

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.96f, 0.96f, 0.96f, 1f);
            colors.pressedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.5f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            if (outlineWidth > 0f)
            {
                Sprite outlineSprite = outlineWidth >= 2f ? _roundLargeOutline2 : _roundLargeOutline1;
                Image outline = CreateImage(
                    "Outline", root.transform, outlineSprite, outlineColor, Image.Type.Sliced, false);
                Stretch(outline.rectTransform);
            }

            TextMeshProUGUI label = CreateText(
                "Label", root.transform, text, fontSize, textColor,
                TextAlignmentOptions.Center, font, style);
            Stretch(label.rectTransform, 14f, 14f, 0f, 0f);
            label.textWrappingMode = TextWrappingModes.NoWrap;

            return button;
        }

        private static Button CreateLinkButton(
            string name,
            Transform parent,
            string text,
            float fontSize,
            Color color,
            TMP_FontAsset font)
        {
            GameObject root = NewUI(name, parent);

            // Прозрачная зона клика: у текстовой ссылки нет фона.
            Image hit = root.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            hit.raycastTarget = true;

            Button button = root.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;

            TextMeshProUGUI label = CreateText(
                "Label", root.transform, text, fontSize, color,
                TextAlignmentOptions.Center, font);
            Stretch(label.rectTransform);
            label.textWrappingMode = TextWrappingModes.NoWrap;

            return button;
        }

        private static TextMeshProUGUI CreateText(
            string name,
            Transform parent,
            string text,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment,
            TMP_FontAsset font,
            FontStyles style = FontStyles.Normal)
        {
            GameObject go = NewUI(name, parent);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.fontStyle = style;
            tmp.text = text;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.enableAutoSizing = false;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void Stretch(RectTransform rt, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private static void SetTopLeft(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void SetMiddleLeft(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void SetBottomLeft(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void SetTopCenter(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void SetTopRight(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void SetBottomCenter(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        // ------------------------------------------------------------------
        // Fonts / TMP settings
        // ------------------------------------------------------------------

        private static TMP_FontAsset EnsureFontAsset(string ttfPath, string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null)
            {
                if (existing.material != null && existing.atlasTexture != null)
                {
                    return existing;
                }

                // Недостающий/битый ассет от прерванной сборки — пересоздаём.
                AssetDatabase.DeleteAsset(assetPath);
            }

            if (!File.Exists(ttfPath))
            {
                Debug.LogWarning("[Дело улыбки] Шрифт не найден: " + ttfPath);
                return null;
            }

            AssetDatabase.ImportAsset(ttfPath, ImportAssetOptions.ForceUpdate);
            Font font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null)
            {
                Debug.LogWarning("[Дело улыбки] Unity не импортировал шрифт: " + ttfPath);
                return null;
            }

            TMP_FontAsset fontAsset;
            try
            {
                fontAsset = TMP_FontAsset.CreateFontAsset(
                    font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                    AtlasPopulationMode.Dynamic, true);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Дело улыбки] Не удалось создать TMP-шрифт из " + ttfPath + ": " + e.Message);
                return null;
            }

            if (fontAsset == null)
            {
                return null;
            }

            fontAsset.name = Path.GetFileNameWithoutExtension(assetPath);

            // Заполняем атлас ДО сохранения: TryAddCharacters может создать
            // дополнительные страницы атласа, которые тоже надо добавить в ассет.
            fontAsset.TryAddCharacters(CharSet);

            AssetDatabase.CreateAsset(fontAsset, assetPath);

            if (fontAsset.atlasTextures != null)
            {
                for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    Texture2D atlas = fontAsset.atlasTextures[i];
                    if (atlas != null)
                    {
                        atlas.name = fontAsset.name + " Atlas " + i;
                        AssetDatabase.AddObjectToAsset(atlas, fontAsset);
                    }
                }
            }

            if (fontAsset.material != null)
            {
                fontAsset.material.name = fontAsset.name + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }
            else
            {
                Shader shader = Shader.Find("TextMeshPro/Distance Field");
                if (shader != null)
                {
                    fontAsset.material = new Material(shader);
                    fontAsset.material.name = fontAsset.name + " Material";
                    if (fontAsset.atlasTexture != null)
                    {
                        fontAsset.material.SetTexture("_MainTex", fontAsset.atlasTexture);
                    }
                    AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
                }
            }

            EditorUtility.SetDirty(fontAsset);
            if (fontAsset.atlasTextures != null)
            {
                foreach (Texture2D atlas in fontAsset.atlasTextures)
                {
                    if (atlas != null)
                    {
                        EditorUtility.SetDirty(atlas);
                    }
                }
            }
            if (fontAsset.material != null)
            {
                EditorUtility.SetDirty(fontAsset.material);
            }

            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath) ?? fontAsset;
        }

        private const string TmpEssentialsSettings = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        private static void EnsureTmpSettings(TMP_FontAsset defaultFont)
        {
            AssetDatabase.Refresh();

            // TMP Settings из TMP Essentials уже лежит в проекте (Assets/TextMesh Pro).
            TMP_Settings settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpEssentialsSettings);
            if (settings == null)
            {
                Debug.LogWarning(
                    "[Дело улыбки] Не найден " + TmpEssentialsSettings +
                    ". Скопируй TMP Essential Resources в проект.");
                return;
            }

            if (defaultFont != null)
            {
                var so = new SerializedObject(settings);
                SetObject(so, "m_defaultFontAsset", defaultFont);
                SetFloat(so, "m_defaultFontSize", 18f);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
            }
        }

        private static void SetObject(SerializedObject so, string name, UnityEngine.Object value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null) p.objectReferenceValue = value;
        }

        private static void SetString(SerializedObject so, string name, string value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null) p.stringValue = value;
        }

        private static void SetFloat(SerializedObject so, string name, float value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null) p.floatValue = value;
        }

        private static void SetInt(SerializedObject so, string name, int value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null) p.intValue = value;
        }

        private static void SetBool(SerializedObject so, string name, bool value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null) p.boolValue = value;
        }

        private static void SetEnum(SerializedObject so, string name, int value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null) p.enumValueIndex = value;
        }

        private static void SetVector2(SerializedObject so, string name, Vector2 value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null) p.vector2Value = value;
        }

        // ------------------------------------------------------------------
        // Sprites
        // ------------------------------------------------------------------

        private static void EnsureSprites(bool force = false)
        {
            Directory.CreateDirectory(SpritesDir);
            AssetDatabase.Refresh();

            _roundLargeFill = EnsureRoundedSprite("ui_round_large_fill", 128, 30, 20f, 0f, force);
            _roundLargeOutline1 = EnsureRoundedSprite("ui_round_large_outline1", 128, 30, 20f, 1f, force);
            _roundLargeOutline2 = EnsureRoundedSprite("ui_round_large_outline2", 128, 30, 20f, 2f, force);
            _roundSmallFill = EnsureRoundedSprite("ui_round_small_fill", 96, 20, 14f, 0f, force);
            _roundSmallOutline1 = EnsureRoundedSprite("ui_round_small_outline1", 96, 20, 14f, 1f, force);
            _circleFill = EnsureCircleSprite("ui_circle_fill", 64, 32f, 0f, force);
            _circleOutline = EnsureCircleSprite("ui_circle_outline1", 64, 32f, 1f, force);
            _star = EnsureStarSprite("ui_star", 64, force);
            _smile = EnsureSmileSprite("ui_smile", 256, 96, force);
        }

        private static Sprite EnsureRoundedSprite(string name, int size, int border, float radius, float thickness, bool force)
        {
            string path = SpritesDir + "/" + name + ".png";
            if (force || !File.Exists(path))
            {
                Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                Color32[] pixels = new Color32[size * size];
                float half = size * 0.5f;

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float px = x + 0.5f - half;
                        float py = y + 0.5f - half;
                        float outer = RoundedRectSdf(px, py, half, half, radius);
                        float outerCoverage = Mathf.Clamp01(0.5f - outer);
                        float alpha = outerCoverage;

                        if (thickness > 0f)
                        {
                            float inner = RoundedRectSdf(
                                px, py, half - thickness, half - thickness, Mathf.Max(0f, radius - thickness));
                            float innerCoverage = Mathf.Clamp01(0.5f - inner);
                            alpha = Mathf.Clamp01(outerCoverage - innerCoverage);
                        }

                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                    }
                }

                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
            }

            ConfigureSprite(path, border, true);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite EnsureCircleSprite(string name, int size, float radius, float thickness, bool force)
        {
            string path = SpritesDir + "/" + name + ".png";
            if (force || !File.Exists(path))
            {
                Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                Color32[] pixels = new Color32[size * size];
                float half = size * 0.5f;

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float px = x + 0.5f - half;
                        float py = y + 0.5f - half;
                        float dist = Mathf.Sqrt(px * px + py * py);
                        float outerCoverage = Mathf.Clamp01(0.5f - (dist - radius));
                        float alpha = outerCoverage;

                        if (thickness > 0f)
                        {
                            float innerCoverage = Mathf.Clamp01(0.5f - (dist - (radius - thickness)));
                            alpha = Mathf.Clamp01(outerCoverage - innerCoverage);
                        }

                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                    }
                }

                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
            }

            ConfigureSprite(path, 0, false);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite EnsureStarSprite(string name, int size, bool force)
        {
            string path = SpritesDir + "/" + name + ".png";
            if (force || !File.Exists(path))
            {
                Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                Color32[] pixels = new Color32[size * size];
                Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
                float outer = size * 0.46f;
                float inner = outer * 0.42f;
                Vector2[] points = new Vector2[10];

                for (int i = 0; i < 10; i++)
                {
                    float angle = -Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                    float r = (i % 2 == 0) ? outer : inner;
                    points[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
                }

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        int inside = 0;
                        const int samples = 4;
                        for (int sy = 0; sy < samples; sy++)
                        {
                            for (int sx = 0; sx < samples; sx++)
                            {
                                float px = x + (sx + 0.5f) / samples;
                                float py = y + (sy + 0.5f) / samples;
                                if (PointInPolygon(new Vector2(px, py), points))
                                {
                                    inside++;
                                }
                            }
                        }

                        byte alpha = (byte)(inside * 255 / (samples * samples));
                        pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                    }
                }

                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
            }

            ConfigureSprite(path, 0, false);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>
        /// Широкая дуга-улыбка для логотипа. Рисуется толстой линией
        /// по квадратичной кривой Безье (концы выше, середина ниже).
        /// </summary>
        private static Sprite EnsureSmileSprite(string name, int width, int height, bool force)
        {
            string path = SpritesDir + "/" + name + ".png";
            if (force || !File.Exists(path))
            {
                Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                Color32[] pixels = new Color32[width * height];
                float[] coverage = new float[width * height];

                Vector2 start = new Vector2(14f, height - 26f);
                Vector2 end = new Vector2(width - 14f, height - 26f);
                Vector2 control = new Vector2(width * 0.5f, 6f);
                const float radius = 6.5f;
                const int samples = 260;

                for (int i = 0; i < samples; i++)
                {
                    float t = i / (samples - 1f);
                    float u = 1f - t;
                    Vector2 point = u * u * start + 2f * u * t * control + t * t * end;

                    int minX = Mathf.Max(0, Mathf.FloorToInt(point.x - radius - 1f));
                    int maxX = Mathf.Min(width - 1, Mathf.CeilToInt(point.x + radius + 1f));
                    int minY = Mathf.Max(0, Mathf.FloorToInt(point.y - radius - 1f));
                    int maxY = Mathf.Min(height - 1, Mathf.CeilToInt(point.y + radius + 1f));

                    for (int y = minY; y <= maxY; y++)
                    {
                        for (int x = minX; x <= maxX; x++)
                        {
                            float dx = x + 0.5f - point.x;
                            float dy = y + 0.5f - point.y;
                            float distance = Mathf.Sqrt(dx * dx + dy * dy);
                            float alpha = Mathf.Clamp01(radius + 0.5f - distance);
                            int index = y * width + x;
                            if (alpha > coverage[index])
                            {
                                coverage[index] = alpha;
                            }
                        }
                    }
                }

                for (int i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(coverage[i] * 255f));
                }

                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
            }

            ConfigureSprite(path, 0, false);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static float RoundedRectSdf(float px, float py, float halfW, float halfH, float radius)
        {
            float qx = Mathf.Abs(px) - (halfW - radius);
            float qy = Mathf.Abs(py) - (halfH - radius);
            float ax = Mathf.Max(qx, 0f);
            float ay = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ax * ax + ay * ay) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }

        private static bool PointInPolygon(Vector2 point, Vector2[] polygon)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                Vector2 pi = polygon[i];
                Vector2 pj = polygon[j];
                bool intersects = ((pi.y > point.y) != (pj.y > point.y)) &&
                    (point.x < (pj.x - pi.x) * (point.y - pi.y) / (pj.y - pi.y) + pi.x);
                if (intersects)
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        private static void ConfigureSprite(string path, int border, bool sliced)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 256;
            importer.sRGBTexture = true;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteExtrude = 0;
            settings.spriteBorder = sliced
                ? new Vector4(border, border, border, border)
                : Vector4.zero;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        // ------------------------------------------------------------------
        // Misc
        // ------------------------------------------------------------------

        private static void EnsureFolders()
        {
            string[] dirs =
            {
                "Assets/_Project",
                "Assets/_Project/Scenes",
                "Assets/_Project/UI",
                SpritesDir,
                FontsDir,
                GeneratedFontsDir,
                ResourcesDir,
            };

            foreach (string dir in dirs)
            {
                Directory.CreateDirectory(dir);
            }

            AssetDatabase.Refresh();
        }

        private static void AddSceneToBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
            int index = scenes.FindIndex(s => string.Equals(s.path, ScenePath, StringComparison.Ordinal));
            var entry = new EditorBuildSettingsScene(ScenePath, true);

            if (index >= 0)
            {
                scenes[index] = entry;
            }
            else
            {
                scenes.Insert(0, entry);
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static Color Hex(string hex)
        {
            if (hex.StartsWith("#", StringComparison.Ordinal))
            {
                hex = hex.Substring(1);
            }

            if (hex.Length == 6)
            {
                hex += "FF";
            }

            if (hex.Length != 8)
            {
                return Color.magenta;
            }

            return new Color(
                Convert.ToInt32(hex.Substring(0, 2), 16) / 255f,
                Convert.ToInt32(hex.Substring(2, 2), 16) / 255f,
                Convert.ToInt32(hex.Substring(4, 2), 16) / 255f,
                Convert.ToInt32(hex.Substring(6, 2), 16) / 255f);
        }

        private static void Step(string message, float progress)
        {
            if (_silentBuild)
            {
                return;
            }

            EditorUtility.DisplayProgressBar("Дело улыбки", message, progress);
        }
    }
}
