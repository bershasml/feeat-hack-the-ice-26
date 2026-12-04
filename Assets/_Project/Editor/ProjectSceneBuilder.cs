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
        private const string BuilderVersion = "merge-ui-auth-1";
        private const string BuilderVersionKey = "DeloUlybki.SceneBuilderVersion";

        private const string FontsDir = "Assets/_Project/Fonts";
        private const string GeneratedFontsDir = "Assets/_Project/Fonts/Generated";
        private const string SpritesDir = "Assets/_Project/UI/Generated";
        private const string ResourcesDir = "Assets/_Project/Resources";
        private const string FontRegularPath = FontsDir + "/Nunito-Regular.ttf";
        private const string FontBoldPath = FontsDir + "/Nunito-Bold.ttf";
        private const string FontScriptPath = FontsDir + "/Marmelad-Regular.ttf";

        private const string FontRegularAsset = GeneratedFontsDir + "/Nunito-Regular SDF.asset";
        private const string FontBoldAsset = GeneratedFontsDir + "/Nunito-Bold SDF.asset";
        private const string FontScriptAsset = GeneratedFontsDir + "/Marmelad SDF.asset";
        private const string FontHeadingPath = GeneratedFontsDir + "/Nunito-ExtraBold.ttf";
        private const string FontHeadingAsset = GeneratedFontsDir + "/Nunito-ExtraBold SDF.asset";

        private const string CharSet =
            "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯ" +
            "абвгдеёжзийклмнопрстуфхцчшщъыьэюя" +
            "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz" +
            "0123456789 .,!?—–-+:/()%№@#*«»\"'‹›·•×";

        // Палитра из макета (пипетка по скриншоту).
        private static readonly Color Cream = BureauStyle.Cream;
        private static readonly Color Green = BureauStyle.Accent;
        private static readonly Color DarkGreen = BureauStyle.Ink;
        private static readonly Color LightGreen = Hex("90CFAA");
        private static readonly Color Gold = Hex("FECA50");
        private static readonly Color Blue = Hex("0C8CE9");
        private static readonly Color FieldBorder = Hex("EBEBEB");
        private static readonly Color DividerColor = Hex("F3EFE8");
        private static readonly Color GrayText = BureauStyle.Muted;
        private static readonly Color SoftGreen = BureauStyle.Mint;
        private static readonly Color White = Color.white;

        private static Sprite _roundLargeFill;
        private static Sprite _roundLargeOutline1;
        private static Sprite _roundLargeOutline2;
        private static Sprite _roundSmallFill;
        private static Sprite _roundSmallOutline1;
        private static Sprite _pillFill;
        private static Sprite _pillOutline1;
        private static Sprite _pillOutline2;
        private static Sprite _circleFill;
        private static Sprite _circleOutline;
        private static Sprite _hill;
        private static Sprite _star;
        private static Sprite _sparkle;
        private static Sprite _smile;
        private static Sprite _iconArrow;
        private static Sprite _iconPhone;
        private static Sprite _iconLock;
        private static Sprite _iconEye;
        private static Sprite _iconEyeOff;
        private static Sprite _iconBiometric;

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
                EnsureBureauArt();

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
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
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

            var safeArea = NewUI("SafeArea", canvasGo.transform);
            Stretch(safeArea.GetComponent<RectTransform>());
            safeArea.AddComponent<ScreenSafeArea>();
            GameObject welcomePanel = CreatePanel("WelcomePanel", safeArea.transform);
            GameObject payIntroPanel = CreatePanel("PayIntroPanel", safeArea.transform);
            GameObject howItWorksPanel = CreatePanel("HowItWorksPanel", safeArea.transform);
            GameObject registerPanel = CreatePanel("RegisterPanel", safeArea.transform);
            GameObject confirmPanel = CreatePanel("ConfirmPanel", safeArea.transform);
            GameObject loginPanel = CreatePanel("LoginPanel", safeArea.transform);
            GameObject emailPanel = CreatePanel("EmailLoginPanel", safeArea.transform);
            GameObject mainPanel = CreatePanel("MainPanel", safeArea.transform);

            BuildWelcome(welcomePanel, navigator, regular, bold, script);
            BuildPayIntro(payIntroPanel, navigator, regular, bold);
            BuildHowItWorks(howItWorksPanel, navigator, regular, bold);
            BuildRegisterScreen(registerPanel, bootstrap, navigator, regular, bold);
            BuildSmsScreen(confirmPanel, bootstrap, navigator, regular, bold);
            BuildSberEntry(loginPanel, bootstrap, navigator, regular, bold, script);
            BuildAuthScreen(emailPanel, bootstrap, navigator, AuthScreenController.Mode.Login, regular, bold);
            CreateDemoNote(emailPanel.transform, regular);
            TMP_FontAsset heading = EnsureFontAsset(FontHeadingPath, FontHeadingAsset) ?? bold;
            BuildMain(mainPanel, bootstrap, navigator, regular, bold);
            mainPanel.transform.Find("Title").GetComponent<TMP_Text>().font = heading;

            // Навигация
            SerializedObject navSo = new SerializedObject(navigator);
            SerializedProperty screens = navSo.FindProperty("screens");
            screens.arraySize = 8;
            SetScreen(screens, 0, ScreenIds.Welcome, welcomePanel);
            SetScreen(screens, 1, ScreenIds.PayIntro, payIntroPanel);
            SetScreen(screens, 2, ScreenIds.HowItWorks, howItWorksPanel);
            SetScreen(screens, 3, ScreenIds.Register, registerPanel);
            SetScreen(screens, 4, ScreenIds.Confirm, confirmPanel);
            SetScreen(screens, 5, ScreenIds.Login, loginPanel);
            SetScreen(screens, 6, ScreenIds.Main, mainPanel);
            SetScreen(screens, 7, ScreenIds.EmailLogin, emailPanel);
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
            payIntroPanel.SetActive(false);
            howItWorksPanel.SetActive(false);
            registerPanel.SetActive(false);
            confirmPanel.SetActive(false);
            loginPanel.SetActive(false);
            emailPanel.SetActive(false);
            mainPanel.SetActive(false);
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

            so.FindProperty("investigationIntro").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Ulybograd.Features.Dialogue.DialogueConfig>(
                    "Assets/_Game/Features/Dialogue/Configs/MissingSmilesIntro.asset");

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

        // Три стартовых экрана по макету Figma (холст 390x844).
        private static void BuildWelcome(GameObject panel, ScreenNavigator navigator, TMP_FontAsset regular, TMP_FontAsset bold, TMP_FontAsset script)
        {
            var controller = panel.AddComponent<WelcomeScreenController>();

            // Мягкие мятные пятна на фоне.
            Image blobTop = CreateImage(
                "BlobTop", panel.transform, _hill, new Color(0.78f, 0.93f, 0.85f, 0.45f),
                Image.Type.Simple, false);
            SetTopLeft(blobTop.rectTransform, 205f, -150f, 330f, 330f);

            Image blobBottom = CreateImage(
                "BlobBottom", panel.transform, _hill, new Color(0.86f, 0.95f, 0.89f, 0.7f),
                Image.Type.Simple, false);
            SetTopLeft(blobBottom.rectTransform, -170f, 660f, 390f, 390f);

            CreateSparkle(panel.transform, "SparkleLeft", -143f, 155f, 36f);
            CreateSparkle(panel.transform, "SparkleSmall", -171f, 232f, 18f);
            CreateSparkle(panel.transform, "SparkleBottom", 141f, 720f, 30f);

            Image logo = CreateImage(
                "LogoImage", panel.transform, BureauStyle.Art("bureau-mark"), White,
                Image.Type.Simple, false);
            logo.preserveAspect = true;
            SetTopCenter(logo.rectTransform, 0f, 70f, 126f, 122f);

            TextMeshProUGUI logoText = CreateText(
                "LogoText", panel.transform, "БЮРО\nУЛЫБОК", 36f, Hex("19412E"),
                TextAlignmentOptions.Center, script);
            logoText.lineSpacing = -8f;
            SetTopCenter(logoText.rectTransform, 0f, 192f, 300f, 88f);

            // «Хвостик» реплики рисуем раньше пилюли: видна только нижняя половина ромба.
            Image tail = CreateImage("HelloTail", panel.transform, null, White, Image.Type.Simple, false);
            SetTopCenter(tail.rectTransform, 0f, 0f, 14f, 14f);
            tail.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            tail.rectTransform.anchoredPosition = new Vector2(0f, -353f);
            tail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            GameObject hello = CreateRoundedBox(
                "HelloPill", panel.transform, _roundSmallFill, _roundSmallOutline1, White, LightGreen);
            SetTopCenter(hello.GetComponent<RectTransform>(), 0f, 308f, 216f, 45f);
            TextMeshProUGUI helloText = CreateText(
                "Label", hello.transform, "Привет, я Лупик!", 15f, DarkGreen,
                TextAlignmentOptions.Center, bold);
            Stretch(helloText.rectTransform, 10f, 10f, 0f, 0f);
            helloText.textWrappingMode = TextWrappingModes.NoWrap;

            // Машущий Лупик из Figma; если файла нет, берётся lupik-happy.
            Sprite wave = BureauStyle.Art("lupik-wave");
            Image mascot = CreateImage(
                "Mascot", panel.transform, wave != null ? wave : BureauStyle.Art("lupik-happy"),
                White, Image.Type.Simple, false);
            mascot.preserveAspect = true;
            SetTopCenter(mascot.rectTransform, 0f, 372f, 300f, 256f);

            Button start = CreateFigmaButton(panel.transform, "StartButton", "Начать расследование", bold);

            var so = new SerializedObject(controller);
            so.FindProperty("navigator").objectReferenceValue = navigator;
            so.FindProperty("startButton").objectReferenceValue = start;
            so.FindProperty("startScreenId").stringValue = ScreenIds.PayIntro;
            so.FindProperty("loginScreenId").stringValue = ScreenIds.Login;
            so.FindProperty("registerScreenId").stringValue = ScreenIds.Register;
            so.FindProperty("mainScreenId").stringValue = ScreenIds.Main;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------
        // Вводные экраны про оплату улыбкой
        // ------------------------------------------------------------------

        private static void BuildPayIntro(
            GameObject panel,
            ScreenNavigator navigator,
            TMP_FontAsset regular,
            TMP_FontAsset bold)
        {
            var controller = panel.AddComponent<StoryScreenController>();
            CreateCaseBadge(panel.transform, regular);

            TextMeshProUGUI title = CreateText(
                "Title", panel.transform, "А что, если\nплатить не\nдоставая карту?", 31f, Hex("1F5944"),
                TextAlignmentOptions.Top, bold, FontStyles.Bold);
            title.lineSpacing = -2f;
            SetTopCenter(title.rectTransform, 0f, 68f, 342f, 128f);

            Image blobLeft = CreateImage(
                "MascotBlobLeft", panel.transform, _hill, Hex("E9F4E4"), Image.Type.Simple, false);
            SetTopCenter(blobLeft.rectTransform, -62f, 236f, 250f, 190f);
            Image blobRight = CreateImage(
                "MascotBlobRight", panel.transform, _hill, Hex("E9F4E4"), Image.Type.Simple, false);
            SetTopCenter(blobRight.rectTransform, 70f, 208f, 230f, 200f);

            Image mascot = CreateImage(
                "Mascot", panel.transform, BureauStyle.Art("lupik-pay"), White,
                Image.Type.Simple, false);
            mascot.preserveAspect = true;
            SetTopCenter(mascot.rectTransform, 0f, 205f, 355f, 292f);

            GameObject card = CreateRoundedBox(
                "BonusCard", panel.transform, _roundLargeFill, _roundLargeOutline1, Hex("E4F6E3"), Hex("E4F6E3"));
            SetTopCenter(card.GetComponent<RectTransform>(), 0f, 520f, 342f, 118f);

            // Слева по макету просто фон карточки и тонкая вертикальная черта.
            Image cardLine = CreateImage("Divider", card.transform, null, Hex("D5E8D4"), Image.Type.Simple, false);
            SetTopLeft(cardLine.rectTransform, 108f, 18f, 1f, 86f);

            TextMeshProUGUI cardTitle = CreateText(
                "Title", card.transform, "50 тестовых\nбонусов Спасибо", 17f, Hex("1F5944"),
                TextAlignmentOptions.TopLeft, bold, FontStyles.Bold);
            SetTopLeft(cardTitle.rectTransform, 124f, 18f, 208f, 48f);

            TextMeshProUGUI body = CreateText(
                "Body", card.transform, "Раскрой дело и собери\nсерию из трёх демооплат.", 12.5f, GrayText,
                TextAlignmentOptions.TopLeft, regular);
            SetTopLeft(body.rectTransform, 124f, 70f, 208f, 38f);

            Button next = CreateFigmaButton(panel.transform, "NextButton", "Узнать, как это работает", bold);
            Button skip = CreateFigmaLink(panel.transform, "Пропустить", regular);

            var so = new SerializedObject(controller);
            so.FindProperty("navigator").objectReferenceValue = navigator;
            so.FindProperty("nextButton").objectReferenceValue = next;
            so.FindProperty("skipButton").objectReferenceValue = skip;
            so.FindProperty("nextScreenId").stringValue = ScreenIds.HowItWorks;
            so.FindProperty("skipScreenId").stringValue = ScreenIds.Login;
            so.FindProperty("backScreenId").stringValue = ScreenIds.Welcome;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildHowItWorks(
            GameObject panel,
            ScreenNavigator navigator,
            TMP_FontAsset regular,
            TMP_FontAsset bold)
        {
            var controller = panel.AddComponent<StoryScreenController>();
            CreateCaseBadge(panel.transform, regular);

            TextMeshProUGUI title = CreateText(
                "Title", panel.transform, "Раскрываем\nсекрет оплаты\nулыбкой!", 28f, Hex("1F5944"),
                TextAlignmentOptions.TopLeft, bold, FontStyles.Bold);
            title.lineSpacing = -2f;
            SetTopCenter(title.rectTransform, 0f, 82f, 342f, 118f);

            TextMeshProUGUI subtitle = CreateText(
                "Subtitle", panel.transform, "Всего три шага:", 19f, Hex("1F5944"),
                TextAlignmentOptions.Left, bold, FontStyles.Bold);
            SetTopCenter(subtitle.rectTransform, 0f, 225f, 342f, 26f);

            GameObject steps = CreateRoundedBox(
                "Steps", panel.transform, _roundLargeFill, _roundLargeOutline1, Hex("E4F6E3"), Hex("E4F6E3"));
            SetTopCenter(steps.GetComponent<RectTransform>(), 0f, 268f, 342f, 316f);

            CreateStepRow(steps.transform, 0, "Подключи демооплату",
                "Открой «Бонусы» и включи оплату улыбкой в деморежиме.", regular, bold);
            CreateStepRow(steps.transform, 1, "Отмечай оплату",
                "Оплачивай три дня подряд в первые 14 дней расследования.", regular, bold);
            CreateStepRow(steps.transform, 2, "Раскрой дело",
                "Собери три улики и получи 50 тестовых бонусов Спасибо.", regular, bold);

            TextMeshProUGUI note = CreateText(
                "Note", panel.transform,
                "Все оплаты и бонусы в игре демонстрационные. Биометрия не используется.",
                10.5f, GrayText, TextAlignmentOptions.TopLeft, regular);
            SetTopCenter(note.rectTransform, 0f, 600f, 306f, 48f);

            Button done = CreateFigmaButton(panel.transform, "DoneButton", "Продолжить", bold);
            Button skip = CreateFigmaLink(panel.transform, "Позже", regular);

            var so = new SerializedObject(controller);
            so.FindProperty("navigator").objectReferenceValue = navigator;
            so.FindProperty("nextButton").objectReferenceValue = done;
            so.FindProperty("skipButton").objectReferenceValue = skip;
            so.FindProperty("nextScreenId").stringValue = ScreenIds.Login;
            so.FindProperty("skipScreenId").stringValue = ScreenIds.Login;
            so.FindProperty("backScreenId").stringValue = ScreenIds.PayIntro;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateStepRow(
            Transform parent,
            int index,
            string titleText,
            string bodyText,
            TMP_FontAsset regular,
            TMP_FontAsset bold)
        {
            float top = index * 102f + 3f;
            CreateArtSlot(parent, "step-" + (index + 1), 12f, top + 10f, 88f);

            Image side = CreateImage("Side" + (index + 1), parent, null, Hex("D5E8D4"), Image.Type.Simple, false);
            SetTopLeft(side.rectTransform, 110f, top + 16f, 1f, 76f);

            TextMeshProUGUI title = CreateText(
                "Title" + (index + 1), parent, (index + 1) + ". " + titleText, 14f, Hex("1F5944"),
                TextAlignmentOptions.TopLeft, bold, FontStyles.Bold);
            SetTopLeft(title.rectTransform, 124f, top + 14f, 206f, 40f);

            // Двухстрочный заголовок сдвигает описание ниже.
            float bodyTop = titleText.Contains("\n") ? 58f : 44f;
            TextMeshProUGUI body = CreateText(
                "Body" + (index + 1), parent, bodyText, 11.5f, GrayText,
                TextAlignmentOptions.TopLeft, regular);
            SetTopLeft(body.rectTransform, 124f, top + bodyTop, 200f, 46f);

            if (index < 2)
            {
                Image line = CreateImage("Divider" + (index + 1), parent, null, Hex("DCEBD8"), Image.Type.Simple, false);
                SetTopLeft(line.rectTransform, 12f, top + 103f, 318f, 1f);
            }
        }

        // Квадрат под картинку: если в Resources/Bureau/Art нет PNG с этим именем, остаётся заглушка.
        private static void CreateArtSlot(Transform parent, string artName, float x, float y, float size)
        {
            Sprite art = BureauStyle.Art(artName);
            if (art == null)
            {
                GameObject slot = CreateRoundedBox(
                    artName, parent, _roundSmallFill, _roundSmallOutline1, Hex("D5F1D3"), Hex("D5F1D3"));
                SetTopLeft(slot.GetComponent<RectTransform>(), x, y, size, size);
                return;
            }

            Image image = CreateImage(artName, parent, art, White, Image.Type.Simple, false);
            image.preserveAspect = true;
            SetTopLeft(image.rectTransform, x, y, size, size);
        }

        // Значок Сбера и «ДЕЛО №001» в левом верхнем углу.
        private static void CreateCaseBadge(Transform parent, TMP_FontAsset regular)
        {
            GameObject badge = NewUI("CaseBadge", parent);
            SetTopCenter(badge.GetComponent<RectTransform>(), 0f, 20f, 342f, 26f);

            Image sign = CreateImage("Sign", badge.transform, BureauStyle.Art("sber-sign"), Green, Image.Type.Simple, false);
            sign.preserveAspect = true;
            SetTopLeft(sign.rectTransform, 6f, 1f, 24f, 24f);

            Image divider = CreateImage("Divider", badge.transform, null, Hex("D5DDD6"), Image.Type.Simple, false);
            SetTopLeft(divider.rectTransform, 42f, 4f, 1f, 18f);

            TextMeshProUGUI label = CreateText(
                "Label", badge.transform, "ДЕЛО №001", 11.5f, GrayText,
                TextAlignmentOptions.MidlineLeft, regular);
            SetTopLeft(label.rectTransform, 54f, 0f, 140f, 26f);
        }

        private static Button CreateFigmaButton(Transform parent, string name, string text, TMP_FontAsset bold)
        {
            Button button = CreateButton(
                name, parent, text, Green, Color.clear, 0f, White, 17f, bold, FontStyles.Bold);
            SetTopCenter(button.GetComponent<RectTransform>(), 0f, 658f, 342f, 56f);
            return button;
        }

        private static Button CreateFigmaLink(Transform parent, string text, TMP_FontAsset regular)
        {
            Button link = CreateLinkButton("SkipButton", parent, text, 15f, GrayText, regular);
            SetTopCenter(link.GetComponent<RectTransform>(), 0f, 726f, 342f, 34f);
            return link;
        }

        private static void CreateSparkle(Transform parent, string name, float x, float y, float size)
        {
            Image sparkle = CreateImage(name, parent, _sparkle, Hex("BFE3C4"), Image.Type.Simple, false);
            SetTopCenter(sparkle.rectTransform, x, y, size, size);
        }

        private static void BuildSmsScreen(
            GameObject panel,
            AppBootstrap app,
            ScreenNavigator navigator,
            TMP_FontAsset regular,
            TMP_FontAsset bold)
        {
            var controller = panel.AddComponent<SmsScreenController>();

            Image blob = CreateImage(
                "Blob", panel.transform, _hill, new Color(0.86f, 0.95f, 0.89f, 0.65f),
                Image.Type.Simple, false);
            SetTopLeft(blob.rectTransform, 210f, 640f, 300f, 300f);

            Button back = CreateBackButton(panel.transform, bold);
            SetTopLeft(back.GetComponent<RectTransform>(), 24f, 44f, 44f, 44f);

            TextMeshProUGUI title = CreateText(
                "Title", panel.transform, "Введите СМС-код", 30f, DarkGreen,
                TextAlignmentOptions.Left, bold, FontStyles.Bold);
            SetTopLeft(title.rectTransform, 24f, 118f, 342f, 42f);

            TextMeshProUGUI phone = CreateText(
                "Phone", panel.transform, "Демо: СМС не отправляется", 14f, GrayText,
                TextAlignmentOptions.Left, regular);
            SetTopLeft(phone.rectTransform, 24f, 164f, 342f, 22f);

            var digits = new TMP_Text[6];
            var boxes = new Image[6];
            for (int i = 0; i < 6; i++)
            {
                GameObject box = CreateRoundedBox(
                    "CodeBox" + i, panel.transform, _roundSmallFill, _roundSmallOutline1, White, FieldBorder);
                SetTopLeft(box.GetComponent<RectTransform>(), 40f + i * 53f, 230f, 45f, 58f);
                boxes[i] = box.GetComponent<Image>();

                TextMeshProUGUI digit = CreateText(
                    "Digit", box.transform, string.Empty, 22f, DarkGreen,
                    TextAlignmentOptions.Center, bold, FontStyles.Bold);
                Stretch(digit.rectTransform);
                digits[i] = digit;
            }

            // Невидимое поле ввода поверх ячеек: ловит нажатия и ввод с клавиатуры.
            TMP_InputField code = CreateInputField(
                "CodeInput", panel.transform, string.Empty, false, regular);
            SetTopLeft(code.GetComponent<RectTransform>(), 40f, 230f, 310f, 58f);
            code.contentType = TMP_InputField.ContentType.IntegerNumber;
            code.characterLimit = 6;
            code.keyboardType = TouchScreenKeyboardType.NumberPad;
            code.caretColor = new Color(0f, 0f, 0f, 0f);
            if (code.textComponent != null) code.textComponent.color = new Color(0f, 0f, 0f, 0f);
            if (code.placeholder != null) ((TMP_Text)code.placeholder).color = new Color(0f, 0f, 0f, 0f);
            code.targetGraphic.color = new Color(1f, 1f, 1f, 0f);

            TextMeshProUGUI feedback = CreateText(
                "Feedback", panel.transform, string.Empty, 13f, Hex("D9534F"),
                TextAlignmentOptions.Center, regular);
            SetTopLeft(feedback.rectTransform, 24f, 298f, 342f, 18f);

            Button submit = CreateButton(
                "SubmitButton", panel.transform, "Продолжить",
                Hex("C4D2CB"), Color.clear, 0f, Cream, 18f, bold, FontStyles.Bold, true);
            SetTopLeft(submit.GetComponent<RectTransform>(), 24f, 338f, 342f, 58f);
            submit.interactable = false;

            Button resend = CreateLinkButton(
                "ResendButton", panel.transform, "Отправить новый код 00:59", 14f, Green, bold);
            SetTopLeft(resend.GetComponent<RectTransform>(), 24f, 414f, 342f, 28f);

            Button change = CreateLinkButton(
                "ChangeNumberButton", panel.transform, "Изменить номер", 14f, GrayText, regular);
            SetTopLeft(change.GetComponent<RectTransform>(), 24f, 452f, 342f, 28f);

            var so = new SerializedObject(controller);
            so.FindProperty("app").objectReferenceValue = app;
            so.FindProperty("navigator").objectReferenceValue = navigator;
            so.FindProperty("codeInput").objectReferenceValue = code;
            so.FindProperty("phoneText").objectReferenceValue = phone;
            so.FindProperty("feedbackText").objectReferenceValue = feedback;
            so.FindProperty("submitButton").objectReferenceValue = submit;
            so.FindProperty("resendButton").objectReferenceValue = resend;
            so.FindProperty("changeNumberButton").objectReferenceValue = change;
            so.FindProperty("backButton").objectReferenceValue = back;
            so.FindProperty("resendLabel").objectReferenceValue = resend.transform.Find("Label").GetComponent<TMP_Text>();
            so.FindProperty("registerScreenId").stringValue = ScreenIds.Register;
            so.FindProperty("mainScreenId").stringValue = ScreenIds.Main;

            SerializedProperty digitArray = so.FindProperty("codeDigits");
            digitArray.arraySize = digits.Length;
            for (int i = 0; i < digits.Length; i++)
                digitArray.GetArrayElementAtIndex(i).objectReferenceValue = digits[i];

            SerializedProperty boxArray = so.FindProperty("codeBoxes");
            boxArray.arraySize = boxes.Length;
            for (int i = 0; i < boxes.Length; i++)
                boxArray.GetArrayElementAtIndex(i).objectReferenceValue = boxes[i];

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void PlaceWelcome(RectTransform rect, float top, float height, float width)
        {
            const float designHeight = 844f;
            float center = 1f - (top + height / 2f) / designHeight;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, center);
            rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = Vector2.zero;
        }

        // ------------------------------------------------------------------
        // Register / Login
        // ------------------------------------------------------------------

        // Экран входа по Сбер ID (макет Figma, холст 390x844).
        private static void BuildSberEntry(
            GameObject panel,
            AppBootstrap app,
            ScreenNavigator navigator,
            TMP_FontAsset regular,
            TMP_FontAsset bold,
            TMP_FontAsset script)
        {
            var controller = panel.AddComponent<SberEntryController>();
            Button back = CreateBackButton(panel.transform, bold);
            SetTopCenter(back.GetComponent<RectTransform>(), -151f, 44f, 42f, 42f);

            Image logo = CreateImage(
                "Logo", panel.transform, BureauStyle.Art("bureau-mark"), White,
                Image.Type.Simple, false);
            logo.preserveAspect = true;
            SetTopCenter(logo.rectTransform, 0f, 70f, 122f, 118f);

            TextMeshProUGUI logoText = CreateText(
                "LogoText", panel.transform, "БЮРО\nУЛЫБОК", 36f, Hex("19412E"),
                TextAlignmentOptions.Center, script);
            logoText.lineSpacing = -8f;
            SetTopCenter(logoText.rectTransform, 0f, 192f, 300f, 88f);

            TextMeshProUGUI tagline = CreateText(
                "Tagline", panel.transform, "Раскрой дело. Найди улыбку", 16f, Hex("19412E"),
                TextAlignmentOptions.Center, bold);
            SetTopCenter(tagline.rectTransform, 0f, 288f, 342f, 24f);

            TextMeshProUGUI hint = CreateText(
                "Hint", panel.transform, "Выбери способ входа в демоверсию", 14f, GrayText,
                TextAlignmentOptions.Center, regular);
            SetTopCenter(hint.rectTransform, 0f, 486f, 342f, 22f);

            Button signIn = CreateButton(
                "SberButton", panel.transform, "Сбер ID · демовход",
                Green, Color.clear, 0f, White, 17f, bold, FontStyles.Bold);
            SetTopCenter(signIn.GetComponent<RectTransform>(), 0f, 535f, 342f, 56f);
            Stretch((RectTransform)signIn.transform.Find("Label"), 42f, 0f, 0f, 0f);

            Image sign = CreateImage("Sign", signIn.transform, BureauStyle.Art("sber-sign"), White, Image.Type.Simple, false);
            sign.preserveAspect = true;
            sign.rectTransform.anchorMin = sign.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            sign.rectTransform.sizeDelta = new Vector2(24f, 24f);
            sign.rectTransform.anchoredPosition = new Vector2(-76f, 0f);

            Button create = CreateLinkButton(
                "CreateButton", panel.transform, "Создать демопрофиль", 15f, Hex("19412E"), regular);
            SetTopCenter(create.GetComponent<RectTransform>(), -84f, 613f, 158f, 36f);
            Button email = CreateLinkButton("EmailLoginButton", panel.transform, "Войти по почте", 15f, Hex("19412E"), regular);
            SetTopCenter(email.GetComponent<RectTransform>(), 84f, 613f, 158f, 36f);

            TextMeshProUGUI feedback = CreateText(
                "Feedback", panel.transform, string.Empty, 13f, Hex("D9534F"),
                TextAlignmentOptions.Center, regular);
            SetTopCenter(feedback.rectTransform, 0f, 652f, 342f, 20f);

            TextMeshProUGUI footer = CreateText(
                "Footer", panel.transform, "Демовход работает без настоящего Сбер ID.",
                11.5f, GrayText, TextAlignmentOptions.Center, regular);
            SetBottomCenter(footer.rectTransform, 0f, 60f, 342f, 36f);
            CreateDemoNote(panel.transform, regular);

            var so = new SerializedObject(controller);
            so.FindProperty("app").objectReferenceValue = app;
            so.FindProperty("navigator").objectReferenceValue = navigator;
            so.FindProperty("signInButton").objectReferenceValue = signIn;
            so.FindProperty("createButton").objectReferenceValue = create;
            so.FindProperty("emailButton").objectReferenceValue = email;
            so.FindProperty("backButton").objectReferenceValue = back;
            so.FindProperty("feedbackText").objectReferenceValue = feedback;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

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
                : "Создать демопрофиль";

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
                Cream, Hex("D5E8D4"), 2f, DarkGreen, 17f, regular, FontStyles.Normal);
            SetTopLeft(secondary.GetComponent<RectTransform>(), 30f, 596f, 330f, 66f);

            var so = new SerializedObject(controller);
            so.FindProperty("app").objectReferenceValue = app;
            so.FindProperty("navigator").objectReferenceValue = navigator;
            so.FindProperty("mode").enumValueIndex = (int)mode;
            so.FindProperty("mainScreenId").stringValue = ScreenIds.Main;
            so.FindProperty("loginScreenId").stringValue = ScreenIds.Login;
            so.FindProperty("registerScreenId").stringValue = ScreenIds.Register;
            so.FindProperty("welcomeScreenId").stringValue = ScreenIds.Login;
            so.FindProperty("emailInput").objectReferenceValue = email;
            so.FindProperty("passwordInput").objectReferenceValue = password;
            so.FindProperty("submitButton").objectReferenceValue = submit;
            so.FindProperty("backButton").objectReferenceValue = back;
            so.FindProperty("secondaryButton").objectReferenceValue = secondary;
            so.FindProperty("feedbackText").objectReferenceValue = feedback;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Форма «Сбер ID»: имя и телефон.
        private static void BuildRegisterScreen(
            GameObject panel,
            AppBootstrap app,
            ScreenNavigator navigator,
            TMP_FontAsset regular,
            TMP_FontAsset bold)
        {
            var controller = panel.AddComponent<RegisterScreenController>();

            Button back = CreateBackButton(panel.transform, bold);
            SetTopCenter(back.GetComponent<RectTransform>(), -151f, 44f, 42f, 42f);

            TextMeshProUGUI titleText = CreateText(
                "Title", panel.transform, "Сбер ID", 30f, Hex("1F5944"),
                TextAlignmentOptions.Left, bold, FontStyles.Bold);
            SetTopCenter(titleText.rectTransform, 0f, 132f, 342f, 42f);

            TextMeshProUGUI subtitleText = CreateText(
                "Subtitle", panel.transform,
                "Создайте или войдите в\nаккаунт, чтобы начать\nрасследования",
                17f, Hex("1F5944"), TextAlignmentOptions.TopLeft, regular);
            SetTopCenter(subtitleText.rectTransform, 0f, 176f, 342f, 76f);

            TMP_InputField nameIn = CreateInputField(
                "NameInput", panel.transform, "Имя", false, regular);
            nameIn.contentType = TMP_InputField.ContentType.Standard;
            nameIn.keyboardType = TouchScreenKeyboardType.Default;
            nameIn.characterLimit = 30;
            SetTopCenter(nameIn.GetComponent<RectTransform>(), 0f, 262f, 342f, 55f);
            StyleSberField(nameIn);

            TMP_InputField phoneIn = CreateInputField(
                "PhoneInput", panel.transform, "+7 (___) ___-__-__", false, regular);
            phoneIn.contentType = TMP_InputField.ContentType.Standard;
            phoneIn.keyboardType = TouchScreenKeyboardType.PhonePad;
            phoneIn.gameObject.AddComponent<PhoneMaskInput>();
            SetTopCenter(phoneIn.GetComponent<RectTransform>(), 0f, 326f, 342f, 55f);
            StyleSberField(phoneIn);

            Button submit = CreateButton(
                "SubmitButton", panel.transform, "Продолжить",
                Green, Color.clear, 0f, White, 17f, bold, FontStyles.Bold);
            SetTopCenter(submit.GetComponent<RectTransform>(), 0f, 393f, 342f, 56f);

            TextMeshProUGUI feedback = CreateText(
                "Feedback", panel.transform, string.Empty, 13f, Hex("D9534F"),
                TextAlignmentOptions.Center, regular);
            SetTopCenter(feedback.rectTransform, 0f, 451f, 342f, 18f);

            TextMeshProUGUI legal = CreateText(
                "Legal", panel.transform,
                "Продолжая использовать Сбер ID,\nя принимаю <color=#21A038><b>условия оферты</b></color> и\n" +
                "ознакамливаюсь с <color=#21A038><b>документами\nПартнеров</b></color>",
                13f, GrayText, TextAlignmentOptions.TopLeft, regular);
            SetTopCenter(legal.rectTransform, 0f, 472f, 332f, 80f);
            CreateDemoNote(panel.transform, regular);

            var so = new SerializedObject(controller);
            so.FindProperty("app").objectReferenceValue = app;
            so.FindProperty("navigator").objectReferenceValue = navigator;
            so.FindProperty("nameInput").objectReferenceValue = nameIn;
            so.FindProperty("phoneInput").objectReferenceValue = phoneIn;
            so.FindProperty("submitButton").objectReferenceValue = submit;
            so.FindProperty("backButton").objectReferenceValue = back;
            so.FindProperty("feedbackText").objectReferenceValue = feedback;
            so.FindProperty("confirmScreenId").stringValue = ScreenIds.Confirm;
            // «Назад» ведёт на экран входа по Сбер ID
            so.FindProperty("welcomeScreenId").stringValue = ScreenIds.Login;
            so.FindProperty("mainScreenId").stringValue = ScreenIds.Main;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Поле формы по макету: скруглённый прямоугольник и отступ слева.
        private static void StyleSberField(TMP_InputField input)
        {
            input.GetComponent<Image>().sprite = _roundLargeFill;
            Image outline = input.transform.Find("Outline").GetComponent<Image>();
            outline.sprite = _roundLargeOutline2;
            outline.color = Hex("E6E6E6");
            Stretch(input.textViewport, 64f, 18f, 0f, 0f);
        }

        // Короткая пометка внизу: это не настоящий вход Сбера.
        private static void CreateDemoNote(Transform parent, TMP_FontAsset regular)
        {
            TextMeshProUGUI note = CreateText(
                "DemoNote", parent, "Демоверсия: подключения к сервисам Сбера нет",
                10f, Hex("8FA69B"), TextAlignmentOptions.Center, regular);
            SetBottomCenter(note.rectTransform, 0f, 28f, 342f, 18f);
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

            Image arrow = CreateImage(
                "Arrow", root.transform, _iconArrow, DarkGreen, Image.Type.Simple, false);
            Stretch(arrow.rectTransform, 13f, 13f, 13f, 13f);

            return button;
        }

        private static TMP_InputField CreateInputField(
            string name,
            Transform parent,
            string placeholderText,
            bool password,
            TMP_FontAsset font,
            Sprite leftIcon = null,
            float rightPadding = 18f)
        {
            GameObject root = NewUI(name, parent);
            Image fill = root.AddComponent<Image>();
            fill.sprite = _pillFill;
            fill.type = Image.Type.Sliced;
            fill.color = White;
            fill.raycastTarget = true;

            Image outline = CreateImage(
                "Outline", root.transform, _pillOutline1, FieldBorder, Image.Type.Sliced, false);
            Stretch(outline.rectTransform);

            float leftPadding = 18f;
            if (leftIcon != null)
            {
                leftPadding = 56f;
                Image icon = CreateImage(
                    "LeftIcon", root.transform, leftIcon, Hex("4F5F57"), Image.Type.Simple, false);
                RectTransform iconRect = icon.rectTransform;
                iconRect.anchorMin = new Vector2(0f, 0.5f);
                iconRect.anchorMax = new Vector2(0f, 0.5f);
                iconRect.pivot = new Vector2(0.5f, 0.5f);
                iconRect.anchoredPosition = new Vector2(35f, 0f);
                iconRect.sizeDelta = new Vector2(26f, 26f);
            }

            GameObject area = NewUI("Text Area", root.transform);
            RectTransform areaRect = area.GetComponent<RectTransform>();
            Stretch(areaRect, leftPadding, rightPadding, 0f, 0f);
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

            // Геймификация в стиле Сбера: уровень, стрик и бонус за улыбку.
            TextMeshProUGUI levelText = CreateText(
                "LevelText", hero.transform, "УРОВЕНЬ 1", 13f, Green,
                TextAlignmentOptions.Left, bold, FontStyles.Bold);
            SetTopLeft(levelText.rectTransform, 20f, 14f, 160f, 22f);

            GameObject streakPill = CreateRoundedBox(
                "StreakPill", hero.transform, _roundSmallFill, _roundSmallOutline1, Green, Green);
            SetTopRight(streakPill.GetComponent<RectTransform>(), 16f, 12f, 130f, 26f);
            TextMeshProUGUI streakText = CreateText(
                "StreakText", streakPill.transform, "СТРИК 1 ДЕНЬ", 10f, White,
                TextAlignmentOptions.Center, bold, FontStyles.Bold);
            Stretch(streakText.rectTransform, 6f, 6f, 0f, 0f);
            streakText.textWrappingMode = TextWrappingModes.NoWrap;

            TextMeshProUGUI bonusText = CreateText(
                "BonusText", hero.transform, "+100 ₽", 36f, DarkGreen,
                TextAlignmentOptions.Left, bold, FontStyles.Bold);
            SetTopLeft(bonusText.rectTransform, 20f, 38f, 300f, 48f);

            TextMeshProUGUI bonusCaption = CreateText(
                "BonusCaption", hero.transform, "бонус за улыбку", 13f, Green,
                TextAlignmentOptions.Left, regular);
            SetTopLeft(bonusCaption.rectTransform, 20f, 86f, 300f, 18f);

            GameObject xpBar = CreateRoundedBox(
                "XpBar", hero.transform, _roundSmallFill, _roundSmallOutline1, Hex("E8F3EC"), Hex("E8F3EC"));
            SetTopLeft(xpBar.GetComponent<RectTransform>(), 20f, 112f, 302f, 10f);
            GameObject xpFill = CreateRoundedBox(
                "XpFill", xpBar.transform, _roundSmallFill, _roundSmallOutline1, Green, Green);
            Stretch(xpFill.GetComponent<RectTransform>());

            TextMeshProUGUI xpText = CreateText(
                "XpText", hero.transform, "0 / 100 XP", 11f, GrayText,
                TextAlignmentOptions.Left, regular);
            SetTopLeft(xpText.rectTransform, 20f, 124f, 302f, 16f);

            Button cont = CreateButton(
                "ContinueButton", hero.transform, "Продолжить", Green, Green, 0f,
                White, 17f, regular, FontStyles.Bold);
            SetBottomCenter(cont.GetComponent<RectTransform>(), 0f, 12f, 302f, 42f);

            // Плитки 2x2
            Button cases = CreateTile(panel.transform, "CasesTile", "Мои дела", "Расследуй загадки",
                Hex("D6F0E3"), 24f, 456f, regular, bold);
            Button puzzles = CreateTile(panel.transform, "PuzzlesTile", "Головоломки", "Проверь логику",
                Hex("E6E1F9"), 201f, 456f, regular, bold);
            Button rewards = CreateTile(panel.transform, "RewardsTile", "Награды", "Собирай достижения",
                Hex("FDEBD0"), 24f, 578f, regular, bold);
            Button characters = CreateTile(panel.transform, "CharactersTile", "Персонажи", "Знакомься с командой",
                Hex("C9E6FA"), 201f, 578f, regular, bold);

            // Челлендж недели — широкая карточка над нижней навигацией.
            GameObject challengeCard = CreateRoundedBox(
                "ChallengeCard", panel.transform, _roundLargeFill, _roundLargeOutline1, White, SoftGreen);
            SetTopLeft(challengeCard.GetComponent<RectTransform>(), 24f, 694f, 342f, 64f);
            Image challengeImage = challengeCard.GetComponent<Image>();
            challengeImage.raycastTarget = true;
            Button challengeButton = challengeCard.AddComponent<Button>();
            challengeButton.targetGraphic = challengeImage;

            TextMeshProUGUI challengeTitle = CreateText(
                "Title", challengeCard.transform, "Челлендж недели", 14f, DarkGreen,
                TextAlignmentOptions.Left, bold, FontStyles.Bold);
            SetTopLeft(challengeTitle.rectTransform, 16f, 8f, 200f, 20f);

            TextMeshProUGUI challengeStatus = CreateText(
                "Status", challengeCard.transform, "0 / 5 оплат улыбкой", 11f, Green,
                TextAlignmentOptions.Right, regular);
            SetTopLeft(challengeStatus.rectTransform, 180f, 9f, 146f, 18f);

            GameObject challengeBar = CreateRoundedBox(
                "Progress", challengeCard.transform, _roundSmallFill, _roundSmallOutline1, Hex("E8F3EC"), Hex("E8F3EC"));
            SetTopLeft(challengeBar.GetComponent<RectTransform>(), 16f, 34f, 310f, 8f);
            GameObject challengeFill = CreateRoundedBox(
                "Fill", challengeBar.transform, _roundSmallFill, _roundSmallOutline1, Green, Green);
            Stretch(challengeFill.GetComponent<RectTransform>());

            TextMeshProUGUI challengeHint = CreateText(
                "Hint", challengeCard.transform, "Закрывай оплаты улыбкой — забирай 100 монет", 10f, GrayText,
                TextAlignmentOptions.Left, regular);
            SetTopLeft(challengeHint.rectTransform, 16f, 46f, 310f, 14f);

            // Нижняя панель с 5 вкладками (без логики, первая вкладка активна)
            GameObject nav = CreateRoundedBox(
                "BottomNav", panel.transform, _roundLargeFill, _roundLargeOutline1, White, SoftGreen);
            SetBottomCenter(nav.GetComponent<RectTransform>(), 0f, 0f, 390f, 76f);

            string[] tabNames = { "Главная", "Дела", "Игры", "Команда", "Профиль" };
            for (int i = 0; i < tabNames.Length; i++)
            {
                Button tab = CreateLinkButton(
                    "Tab_" + i, nav.transform, tabNames[i], 11f,
                    i == 0 ? Green : GrayText, regular);
                SetBottomLeft(tab.GetComponent<RectTransform>(), i * 78f, 14f, 78f, 48f);
            }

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
            var gameProperties = new SerializedObject(gamePanel);
            gameProperties.FindProperty("regularFont").objectReferenceValue = regular;
            gameProperties.FindProperty("boldFont").objectReferenceValue = bold;
            gameProperties.FindProperty("brandFont").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontScriptAsset);
            gameProperties.FindProperty("buttonShape").objectReferenceValue = _roundSmallFill;
            gameProperties.FindProperty("matchPill").objectReferenceValue = _pillFill;
            gameProperties.FindProperty("matchPillOutline").objectReferenceValue = _pillOutline1;
            gameProperties.ApplyModifiedPropertiesWithoutUndo();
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
            FontStyles style,
            bool pill = false)
        {
            GameObject root = NewUI(name, parent);
            Image fill = root.AddComponent<Image>();
            fill.sprite = pill ? _pillFill : _roundLargeFill;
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
                Sprite outlineSprite = pill
                    ? (outlineWidth >= 2f ? _pillOutline2 : _pillOutline1)
                    : (outlineWidth >= 2f ? _roundLargeOutline2 : _roundLargeOutline1);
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
            _pillFill = EnsureRoundedSprite("ui_pill_fill", 128, 30, 30f, 0f, force);
            _pillOutline1 = EnsureRoundedSprite("ui_pill_outline1", 128, 30, 30f, 1f, force);
            _pillOutline2 = EnsureRoundedSprite("ui_pill_outline2", 128, 30, 30f, 2f, force);
            _circleFill = EnsureCircleSprite("ui_circle_fill", 64, 32f, 0f, force);
            _circleOutline = EnsureCircleSprite("ui_circle_outline1", 64, 32f, 1f, force);
            _hill = EnsureCircleSprite("ui_hill", 256, 128f, 0f, force);
            _star = EnsureStarSprite("ui_star", 64, force);
            _sparkle = EnsureStarSprite("ui_sparkle", 64, force, 4, 0.28f);
            _smile = EnsureSmileSprite("ui_smile", 256, 96, force);

            _iconArrow = EnsureIconSprite("icon_arrow", 64, DrawArrowIcon, force);
            _iconPhone = EnsureIconSprite("icon_phone", 64, DrawPhoneIcon, force);
            _iconLock = EnsureIconSprite("icon_lock", 64, DrawLockIcon, force);
            _iconEye = EnsureIconSprite("icon_eye", 64, DrawEyeIcon, force);
            _iconEyeOff = EnsureIconSprite("icon_eye_off", 64, DrawEyeOffIcon, force);
            _iconBiometric = EnsureIconSprite("icon_biometric", 64, DrawBiometricIcon, force);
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

        private static Sprite EnsureStarSprite(string name, int size, bool force, int tips = 5, float innerRatio = 0.42f)
        {
            string path = SpritesDir + "/" + name + ".png";
            if (force || !File.Exists(path))
            {
                Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                Color32[] pixels = new Color32[size * size];
                Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
                float outer = size * 0.46f;
                float inner = outer * innerRatio;
                Vector2[] points = new Vector2[tips * 2];

                for (int i = 0; i < points.Length; i++)
                {
                    float angle = -Mathf.PI * 0.5f + i * Mathf.PI / tips;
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

        // ------------------------------------------------------------------
        // Icons (procedural, white + alpha; tinted by Image.color)
        // ------------------------------------------------------------------

        private static Sprite EnsureIconSprite(string name, int size, Action<IconCanvas> draw, bool force)
        {
            string path = SpritesDir + "/" + name + ".png";
            if (force || !File.Exists(path))
            {
                var canvas = new IconCanvas(size, size);
                draw(canvas);
                Texture2D texture = canvas.ToTexture();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
            }

            ConfigureSprite(path, 0, false);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void DrawArrowIcon(IconCanvas c)
        {
            c.Line(new Vector2(46f, 32f), new Vector2(19f, 32f), 4.2f);
            c.Line(new Vector2(30f, 43f), new Vector2(19f, 32f), 4.2f);
            c.Line(new Vector2(30f, 21f), new Vector2(19f, 32f), 4.2f);
        }

        private static void DrawPhoneIcon(IconCanvas c)
        {
            // Классическая трубка: изогнутая ручка и две накладки по краям.
            c.Arc(new Vector2(44f, 44f), 24f, 7f, 180f, 270f);
            c.Line(new Vector2(34f, 20f), new Vector2(54f, 20f), 8f);
            c.Line(new Vector2(20f, 34f), new Vector2(20f, 54f), 8f);
        }

        private static void DrawLockIcon(IconCanvas c)
        {
            c.RoundedRect(new Vector2(32f, 24f), new Vector2(13f, 11f), 4f, 3.4f);
            c.Arc(new Vector2(32f, 35f), 8.5f, 3.4f, 0f, 180f);
            c.FillCircle(new Vector2(32f, 26f), 2.3f);
            c.Line(new Vector2(32f, 25f), new Vector2(32f, 20f), 2.4f);
        }

        private static void DrawEyeIcon(IconCanvas c)
        {
            c.Ellipse(new Vector2(32f, 32f), 23f, 12f, 3.2f);
            c.FillCircle(new Vector2(32f, 32f), 5.2f);
        }

        private static void DrawEyeOffIcon(IconCanvas c)
        {
            DrawEyeIcon(c);
            c.Line(new Vector2(16f, 48f), new Vector2(48f, 16f), 3.4f);
        }

        private static void DrawBiometricIcon(IconCanvas c)
        {
            // Уголки рамки.
            c.Line(new Vector2(14f, 42f), new Vector2(14f, 51f), 3.4f);
            c.Line(new Vector2(14f, 51f), new Vector2(23f, 51f), 3.4f);
            c.Line(new Vector2(41f, 51f), new Vector2(50f, 51f), 3.4f);
            c.Line(new Vector2(50f, 51f), new Vector2(50f, 42f), 3.4f);
            c.Line(new Vector2(14f, 22f), new Vector2(14f, 13f), 3.4f);
            c.Line(new Vector2(14f, 13f), new Vector2(23f, 13f), 3.4f);
            c.Line(new Vector2(41f, 13f), new Vector2(50f, 13f), 3.4f);
            c.Line(new Vector2(50f, 13f), new Vector2(50f, 22f), 3.4f);

            // Лицо.
            c.FillCircle(new Vector2(25f, 37f), 2.3f);
            c.FillCircle(new Vector2(39f, 37f), 2.3f);
            c.Arc(new Vector2(32f, 31f), 7.5f, 3.1f, 200f, 340f);
        }

        private sealed class IconCanvas
        {
            private readonly int _width;
            private readonly int _height;
            private readonly float[] _coverage;

            public IconCanvas(int width, int height)
            {
                _width = width;
                _height = height;
                _coverage = new float[width * height];
            }

            public Texture2D ToTexture()
            {
                Texture2D texture = new Texture2D(_width, _height, TextureFormat.RGBA32, false);
                Color32[] pixels = new Color32[_width * _height];
                for (int i = 0; i < pixels.Length; i++)
                {
                    byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(_coverage[i]) * 255f);
                    pixels[i] = new Color32(255, 255, 255, alpha);
                }

                texture.SetPixels32(pixels);
                texture.Apply();
                return texture;
            }

            public void Line(Vector2 a, Vector2 b, float thickness)
            {
                float r = thickness * 0.5f;
                int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - r - 1f));
                int maxX = Mathf.Min(_width - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + r + 1f));
                int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - r - 1f));
                int maxY = Mathf.Min(_height - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + r + 1f));

                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        float distance = DistanceToSegment(new Vector2(x + 0.5f, y + 0.5f), a, b);
                        Plot(x, y, Mathf.Clamp01(r + 0.5f - distance));
                    }
                }
            }

            public void FillCircle(Vector2 center, float radius)
            {
                Circle(center, radius, 0f);
            }

            public void Circle(Vector2 center, float radius, float thickness)
            {
                float r = thickness * 0.5f;
                float outer = radius + r;
                int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - outer - 1f));
                int maxX = Mathf.Min(_width - 1, Mathf.CeilToInt(center.x + outer + 1f));
                int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - outer - 1f));
                int maxY = Mathf.Min(_height - 1, Mathf.CeilToInt(center.y + outer + 1f));

                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                        float sdf = thickness > 0f
                            ? Mathf.Abs(distance - radius) - r
                            : distance - radius;
                        Plot(x, y, Mathf.Clamp01(0.5f - sdf));
                    }
                }
            }

            public void RoundedRect(Vector2 center, Vector2 half, float radius, float thickness)
            {
                float r = thickness * 0.5f;
                int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - half.x - r - 1f));
                int maxX = Mathf.Min(_width - 1, Mathf.CeilToInt(center.x + half.x + r + 1f));
                int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - half.y - r - 1f));
                int maxY = Mathf.Min(_height - 1, Mathf.CeilToInt(center.y + half.y + r + 1f));

                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        float sdf = RoundedRectSdf(
                            x + 0.5f - center.x, y + 0.5f - center.y, half.x, half.y, radius);
                        if (thickness > 0f)
                        {
                            sdf = Mathf.Abs(sdf) - r;
                        }

                        Plot(x, y, Mathf.Clamp01(0.5f - sdf));
                    }
                }
            }

            public void Arc(Vector2 center, float radius, float thickness, float startDegrees, float endDegrees)
            {
                int steps = Mathf.Max(8, Mathf.CeilToInt(Mathf.Abs(endDegrees - startDegrees) / 4f));
                Vector2 previous = PointOnCircle(center, radius, startDegrees);
                for (int i = 1; i <= steps; i++)
                {
                    float angle = Mathf.Lerp(startDegrees, endDegrees, i / (float)steps);
                    Vector2 current = PointOnCircle(center, radius, angle);
                    Line(previous, current, thickness);
                    previous = current;
                }
            }

            public void Ellipse(Vector2 center, float radiusX, float radiusY, float thickness)
            {
                float r = thickness * 0.5f;
                int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - radiusX - r - 1f));
                int maxX = Mathf.Min(_width - 1, Mathf.CeilToInt(center.x + radiusX + r + 1f));
                int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - radiusY - r - 1f));
                int maxY = Mathf.Min(_height - 1, Mathf.CeilToInt(center.y + radiusY + r + 1f));
                float scale = Mathf.Min(radiusX, radiusY);

                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        float nx = (x + 0.5f - center.x) / radiusX;
                        float ny = (y + 0.5f - center.y) / radiusY;
                        float k = Mathf.Sqrt(nx * nx + ny * ny);
                        float sdf = Mathf.Abs((k - 1f) * scale) - r;
                        Plot(x, y, Mathf.Clamp01(0.5f - sdf));
                    }
                }
            }

            private void Plot(int x, int y, float alpha)
            {
                if (x < 0 || y < 0 || x >= _width || y >= _height || alpha <= 0f)
                {
                    return;
                }

                int index = y * _width + x;
                if (alpha > _coverage[index])
                {
                    _coverage[index] = alpha;
                }
            }

            private static Vector2 PointOnCircle(Vector2 center, float radius, float degrees)
            {
                float radians = degrees * Mathf.Deg2Rad;
                return center + new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * radius;
            }

            private static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
            {
                Vector2 ab = b - a;
                float lengthSquared = ab.sqrMagnitude;
                if (lengthSquared <= 0.0001f)
                {
                    return Vector2.Distance(point, a);
                }

                float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / lengthSquared);
                return Vector2.Distance(point, a + ab * t);
            }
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

        private static void EnsureBureauArt()
        {
            ConfigureArtSprite("Assets/_Project/Resources/Bureau/Art/bureau-mark.png", 1024);
            ConfigureArtSprite("Assets/_Project/Resources/Bureau/Art/lupik-pay.png", 1024);
            ConfigureArtSprite("Assets/_Project/Resources/Bureau/Art/sber-sign.png", 512);
            // Необязательные картинки из Figma: настраиваются, только если файл добавлен.
            foreach (string art in new[] { "lupik-wave", "lupik-cases", "case-cover", "step-1", "step-2", "step-3" })
            {
                ConfigureArtSprite("Assets/_Project/Resources/Bureau/Art/" + art + ".png", 1024);
            }
        }

        private static void ConfigureArtSprite(string path, int maxSize)
        {
            if (!File.Exists(path)) return;

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = maxSize;
            importer.sRGBTexture = true;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteExtrude = 0;
            settings.spriteBorder = Vector4.zero;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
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
