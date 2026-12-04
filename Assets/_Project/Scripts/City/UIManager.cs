using System;
using DeloMiniGames;
using DeloUlybki.UI.HUD;
using DeloUlybki.UI.Components;
using DeloUlybki.UI.MiniGames;
using TMPro;
using Ulybograd.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.City
{
    [DisallowMultipleComponent]
    public sealed partial class UIManager : MonoBehaviour
    {
        private enum ScreenView { Home, Map, Tasks, Profile, Challenges, Building, Settings, Benefit, Puzzles, Help }
        private enum BuildingTab { Quests, Bonuses, Decorations }

        private const string MotionKey = "delo_ulybki.reduce_motion";
        private static readonly string[] HomeObjects =
            { "Title", "Subtitle", "HeroCard", "CasesTile", "PuzzlesTile", "RewardsTile", "CharactersTile", "ChallengeCard" };

        private readonly TMP_Text[] navLabels = new TMP_Text[5];
        private readonly Image[] navIcons = new Image[5];
        private readonly Image[] navPills = new Image[5];
        private GameObject[] home;
        private GameObject[] hud;
        private CityUiKit kit;
        private CityMapArtwork artwork;
        private CityMapArtwork defaultArtwork;
        private GameManager game;
        private QuestSystem quests;
        private MiniGamesHub miniGames;
        private MapManager map;
        private SceneTransitionManager transitions;
        private QuestSystem.Attempt attempt;
        private MiniGameResult unsavedResult;
        private CameraController.View returnView;
        private RectTransform root;
        private RectTransform body;
        private RectTransform nav;
        private ScrollRect scroll;
        private RectTransform page;
        private RectTransform toast;
        private TMP_Text toastText;
        private QuestSystem.Achievement showingToast;
        private string deferredToast;
        private float retryToastAt;
        private Action logout;
        private Func<string> defaultDisplayName;
        private string DisplayName => SettingsPrefs.GetPlayerName(defaultDisplayName?.Invoke() ?? "детектив");
        private ScreenView view;
        private ScreenView beforeSettings;
        private CityLocation location;
        private BuildingTab buildingTab;
        private bool showAchievements;
        private TMP_Text levelText;
        private TMP_Text streakText;
        private TMP_Text bonusText;
        private TMP_Text xpText;
        private TMP_Text challengeStatusText;
        private RectTransform xpFill;
        private RectTransform challengeFill;
        private bool initialized;
        private string status = "";
        private string renderedDay;
        private float dayCheck;
        private float toastEnds;

        public void SetUp(CityMapArtwork cityArtwork, Button settings, Action logout, Func<string> displayName = null)
        {
            this.logout = logout;
            defaultDisplayName = displayName;
            ApplySavedSettings();
            root = (RectTransform)transform;
            game = GameManager.Instance;
            quests = game.Quests;
            miniGames = GetComponent<MiniGamesHub>();
            artwork = cityArtwork != null ? cityArtwork : Resources.Load<CityMapArtwork>("CityMapArtwork");
            if (artwork == null)
            {
                defaultArtwork = ScriptableObject.CreateInstance<CityMapArtwork>();
                artwork = defaultArtwork;
            }

            var title = Find<TMP_Text>("Title");
            var subtitle = Find<TMP_Text>("Subtitle");
            var background = GetComponent<Image>();
            var continueButton = Find<Button>("HeroCard/ContinueButton");
            var border = Find<Image>("BottomNav/Outline");
            var tab = Find<TMP_Text>("BottomNav/Tab_1/Label");
            kit = new CityUiKit(background, continueButton.GetComponent<Image>(), border, title, subtitle, tab);
            home = Array.ConvertAll(HomeObjects, name => root.Find(name).gameObject);

            body = CityUiKit.Rect("CityViews", root);
            ApplyInsets();
            var mapRect = CityUiKit.Rect("Map", body);
            CityUiKit.Stretch(mapRect);
            map = mapRect.gameObject.AddComponent<MapManager>();
            map.Build(kit, artwork);
            map.Selected += target => OpenBuilding(target);
            BuildScrollView();
            BuildHud(settings);
            BuildNav();
            BuildToast();
            BindGamification();
            transitions = gameObject.AddComponent<SceneTransitionManager>();
            transitions.SetUp(root, kit.Cream);
            transitions.Settled += RefreshMapInput;
            ApplyMotionSetting();

            continueButton.onClick.AddListener(OpenCase);
            Find<Button>("CasesTile").onClick.AddListener(OpenCaseList);
            Find<Button>("RewardsTile").onClick.AddListener(ShowAchievements);
            Find<Button>("ChallengeCard").onClick.AddListener(() => Navigate(ScreenView.Challenges));
            miniGames.CityCompleted += CompleteMiniGame;
            miniGames.CityCloseRequested += CloseMiniGame;
            miniGames.OnFreeClosed += RefreshMapInput;
            miniGames.PanelRoot.SetAsLastSibling();

            game.Notifications.SettingsChanged += RefreshNotificationSettings;
            initialized = true;
            bool returnFromArchive = game.ConsumeArchiveReturn();
            if (!returnFromArchive && (ConsumeTutorialReplay() ||
                (!game.HasSeenOnboarding && game.Investigations.GetProgress(CaseId) == null &&
                 game.Payments.TotalPaymentDays == 0)))
            {
                onboardingStep = OnboardingStep.Welcome;
            }
            SetView(returnFromArchive ? ScreenView.Puzzles : ScreenView.Home);
            if (OnboardingActive)
            {
                scroll.enabled = false;
                DrawOnboardingStep();
            }
        }

        private void OnEnable()
        {
            if (initialized && quests != null) Subscribe();
        }

        private void Start()
        {
            if (initialized && quests != null) Subscribe();
        }

        private void Subscribe()
        {
            if (quests == null) return;
            quests.Changed -= Refresh;
            quests.Changed += Refresh;
            Refresh();
            RefreshMapInput();
        }

        private void OnDisable()
        {
            if (!initialized || quests == null) return;
            quests.Changed -= Refresh;
            quests.End(attempt);
            attempt = null;
            unsavedResult = null;
            miniGames.EndCityGame();
            map.Camera.SetInputEnabled(false);
            HideToast();
        }

        private void OnDestroy()
        {
            if (game?.Notifications != null)
            {
                game.Notifications.SettingsChanged -= RefreshNotificationSettings;
            }
            if (defaultArtwork != null) Destroy(defaultArtwork);
        }

        private void Update()
        {
            if (!initialized || quests == null) return;
            ApplyNotificationRoute();
            RefreshBackendStatus();
            float time = Time.unscaledTime;
            if (time >= dayCheck)
            {
                dayCheck = time + 1f;
                if (renderedDay != quests.Day)
                {
                    quests.RefreshPayments();
                }
            }

            if (view == ScreenView.Map && !transitions.Busy)
                UpdateToast(time);
            else if (showingToast != null)
                HideToast();

#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                OnBack();
#endif
        }

        private void OnBack()
        {
            if (transitions.Busy) return;
            if (caseCelebration != null)
            {
                CloseCaseCelebration();
                return;
            }
            if (view == ScreenView.Tasks && caseDetails)
            {
                OpenCaseList();
                return;
            }
            if (OnboardingActive)
            {
                EndOnboarding(false);
                return;
            }
            if (miniGames.IsOpen) { miniGames.Close(); return; }
            if (CloseSettingsDialog()) return;
            if (view == ScreenView.Help) { ReturnToSettings(); return; }
            if (view == ScreenView.Settings) { CloseSettings(); return; }
            if (view == ScreenView.Building) { Navigate(ScreenView.Map); return; }
            if (view == ScreenView.Tasks && caseDetails) { OpenCaseList(); return; }
            if (view != ScreenView.Home) Navigate(ScreenView.Home);
        }

        // Плашки монет/энергии нужны только на карте и в здании; на остальных экранах их нет
        private bool HudVisible => view == ScreenView.Map || view == ScreenView.Building;

        private static bool IsSettingsScreen(ScreenView screen) => screen == ScreenView.Settings || screen == ScreenView.Help;

        private bool CabinetVisible => view == ScreenView.Building &&
            location == CityLocation.Bureau && buildingTab == BuildingTab.Decorations;

        private bool hudCompacted;

        private void ApplyInsets()
        {
            bool compact = CabinetVisible;
            CityUiKit.Stretch(body, 0, 76, 0, compact ? 80 : HudVisible ? 108 : 16);
            if (hud == null || hudCompacted == compact)
            {
                return;
            }

            foreach (var item in hud)
            {
                ((RectTransform)item.transform).anchoredPosition += Vector2.up * (compact ? 28f : -28f);
            }
            hudCompacted = compact;
        }

        private void BuildHud(Button settings)
        {
            // Плашка с монетами уже есть в сцене (CoinsPill) — добавляем ей иконку
            var coins = root.Find("CoinsPill") as RectTransform;
            if (coins != null)
            {
                var coinIcon = CityUiKit.Rect("CoinIcon", coins);
                coinIcon.anchorMin = coinIcon.anchorMax = new Vector2(0, .5f);
                coinIcon.pivot = new Vector2(0, .5f);
                coinIcon.anchoredPosition = new Vector2(9, 0);
                coinIcon.sizeDelta = new Vector2(24, 24);
                CityUiKit.Image(coinIcon, new Color32(0xE0, 0xA5, 0x2E, 255), CityIcons.Get("hud_coin")).preserveAspect = true;
                var coinsLabel = coins.Find("CoinsText") as RectTransform;
                if (coinsLabel != null) coinsLabel.offsetMin = new Vector2(32, coinsLabel.offsetMin.y);
            }

            // Энергия и опыт — две плашки между монетами и шестерёнкой
            var row = CityUiKit.Rect("HudDetails", root);
            CityUiKit.TopRow(row, 56, 40, 141, 71);
            TMP_Text energy = AddHudChip(row, "Energy", 0, .5f, "hud_energy", new Color32(0xF5, 0xA6, 0x23, 255));
            TMP_Text xp = AddHudChip(row, "XP", .5f, 1f, "hud_xp", new Color32(0xFE, 0xCA, 0x50, 255));
            GetComponent<MainHudView>().BindCityLabels(energy, xp);

            var gear = (RectTransform)settings.transform;
            hud = new[] { coins != null ? coins.gameObject : row.gameObject, row.gameObject, settings.gameObject };
            Sprite gearIcon = CityIcons.Get("hud_settings") ?? artwork.settingsIcon;
            if (gearIcon != null) CityUiKit.SpriteIcon(gear, gearIcon, 9f).color = kit.Ink;
            else kit.Text(gear, "Опции", 11, true);
            settings.onClick.AddListener(ShowSettings);
        }

        private TMP_Text AddHudChip(RectTransform row, string name, float start, float end, string iconName, Color tint)
        {
            var chip = CityUiKit.Rect(name, row);
            CityUiKit.RowFraction(chip, start, end);
            kit.Box(chip, Color.white, true);
            var icon = CityUiKit.Rect("Icon", chip);
            icon.anchorMin = icon.anchorMax = new Vector2(0, .5f);
            icon.pivot = new Vector2(0, .5f);
            icon.anchoredPosition = new Vector2(9, 0);
            icon.sizeDelta = new Vector2(22, 22);
            CityUiKit.Image(icon, tint, CityIcons.Get(iconName)).preserveAspect = true;
            var text = kit.Text(chip, "", 15, true);
            text.rectTransform.offsetMin = new Vector2(32, 0);
            return text;
        }

        private void BuildNav()
        {
            nav = (RectTransform)root.Find("BottomNav");
            nav.anchorMin = Vector2.zero;
            nav.anchorMax = new Vector2(1f, 0f);
            nav.pivot = new Vector2(.5f, 0);
            nav.sizeDelta = new Vector2(0, 76);
            nav.anchoredPosition = Vector2.zero;
            var background = nav.GetComponent<Image>();
            background.sprite = null;
            background.color = Color.white;
            nav.Find("Outline").gameObject.SetActive(false);
            CityUiKit.Image(Slot(nav, "TopDivider", 0, 1, 0, 0), new Color32(221, 227, 216, 255));
            nav.SetAsLastSibling();
            // Пять вкладок как на макете: Главная, Дела, Карта, Команда, Профиль
            WireTab(0, "Главная", "nav_home", () => Navigate(ScreenView.Home));
            WireTab(1, "Дела", "catalog-nav-cases", OpenCaseList);
            WireTab(2, "Карта", "catalog-nav-map", () => Navigate(ScreenView.Map));
            WireTab(3, "Бонусы", "bonus-nav", () => OpenBonuses(BonusTab.ForYou));
            WireTab(4, "Профиль", "catalog-nav-profile", () =>
            {
                if (view != ScreenView.Profile) showAchievements = false;
                Navigate(ScreenView.Profile);
            });
        }

        private void WireTab(int index, string title, string iconName, Action click)
        {
            int slot = index;
            var button = nav.Find("Tab_" + index).GetComponent<Button>();
            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(slot * .2f, 0);
            rect.anchorMax = new Vector2((slot + 1) * .2f, 0);
            rect.offsetMin = new Vector2(2, 8);
            rect.offsetMax = new Vector2(-2, 66);

            // Подпись внизу вкладки
            var label = button.GetComponentInChildren<TMP_Text>();
            label.text = title;
            label.fontSize = 11;
            label.font = kit.Heading;
            label.fontStyle = FontStyles.Normal;
            var labelRect = label.rectTransform;
            labelRect.anchorMin = new Vector2(0, 0);
            labelRect.anchorMax = new Vector2(1, 0);
            labelRect.pivot = new Vector2(.5f, 0);
            labelRect.offsetMin = new Vector2(0, 6);
            labelRect.offsetMax = new Vector2(0, 24);
            navLabels[index] = label;

            // Светло-зелёная «таблетка» под иконкой активной вкладки
            var pill = CityUiKit.Rect("Pill", rect);
            pill.anchorMin = pill.anchorMax = new Vector2(.5f, 1);
            pill.pivot = new Vector2(.5f, 1);
            pill.anchoredPosition = new Vector2(0, -3);
            pill.sizeDelta = new Vector2(40, 27);
            navPills[index] = kit.Box(pill, new Color32(0xDD, 0xEE, 0xDF, 255));

            // Иконка
            var icon = CityUiKit.Rect("Icon", rect);
            icon.anchorMin = icon.anchorMax = new Vector2(.5f, 1);
            icon.pivot = new Vector2(.5f, 1);
            icon.anchoredPosition = new Vector2(0, -7);
            icon.sizeDelta = new Vector2(22, 22);
            navIcons[index] = CityUiKit.Image(icon, kit.Muted, index == 0 ? CityIcons.Get(iconName) : CityIcons.Art(iconName));
            navIcons[index].preserveAspect = true;

            button.onClick.AddListener(() => click());
        }

        private void BuildScrollView()
        {
            var pane = CityUiKit.Rect("Details", body);
            CityUiKit.Stretch(pane);
            scroll = pane.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            var viewport = CityUiKit.Rect("Viewport", pane);
            CityUiKit.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            CityUiKit.Image(viewport, kit.Cream, raycast: true);
            page = CityUiKit.Rect("Content", viewport);
            page.anchorMin = new Vector2(0, 1);
            page.anchorMax = Vector2.one;
            page.pivot = new Vector2(.5f, 1);
            scroll.viewport = viewport;
            scroll.content = page;
        }

        private void BuildToast()
        {
            toast = CityUiKit.Rect("AchievementToast", body);
            CityUiKit.TopRow(toast, 10, 52, 16, 16);
            kit.Box(toast, Color.white, true);
            toastText = kit.Text(toast, "", 14, true);
            toast.gameObject.SetActive(false);
        }

        private void BindGamification()
        {
            levelText = FindText("HeroCard/LevelText");
            streakText = FindText("HeroCard/StreakPill/StreakText");
            bonusText = FindText("HeroCard/BonusText");
            xpText = FindText("HeroCard/XpText");
            challengeStatusText = FindText("ChallengeCard/Status");
            xpFill = root.Find("HeroCard/XpBar/XpFill") as RectTransform;
            challengeFill = root.Find("ChallengeCard/Progress/Fill") as RectTransform;
        }

        private TMP_Text FindText(string path)
        {
            Transform found = root.Find(path);
            return found != null ? found.GetComponent<TMP_Text>() : null;
        }

        private void RefreshGamification()
        {
            if (levelText == null || quests == null) return;
            int xp = game != null ? game.XP : 0;
            int into = Mathf.Max(0, xp) % 100;
            int level = 1 + Mathf.Max(0, xp) / 100;
            levelText.text = "УРОВЕНЬ " + level;
            streakText.text = "СТРИК " + quests.Streak + " " + Days(quests.Streak);
            bonusText.text = game.Rewards.DemoBonusBalance + " Спасибо (демо)";
            xpText.text = into + " / 100 XP";
            if (xpFill != null) xpFill.anchorMax = new Vector2(Mathf.Clamp01(into / 100f), 1f);

            int progress = Mathf.Min(QuestSystem.ChallengeTarget, quests.WeeklyChallengeProgress);
            if (challengeStatusText != null)
                challengeStatusText.text = progress + " / " + QuestSystem.ChallengeTarget + " оплат улыбкой";
            if (challengeFill != null)
                challengeFill.anchorMax = new Vector2(progress / (float)QuestSystem.ChallengeTarget, 1f);
        }

        private static string Days(int count)
        {
            int tail = count % 100;
            if (tail >= 11 && tail <= 14) return "дней";
            switch (count % 10)
            {
                case 1: return "день";
                case 2:
                case 3:
                case 4: return "дня";
                default: return "дней";
            }
        }

        private bool CanNavigate => !transitions.Busy && !miniGames.IsOpen && !OnboardingActive && caseCelebration == null;

        private void Navigate(ScreenView target)
        {
            if (!CanNavigate) return;
            bool leavingBuilding = view == ScreenView.Building ||
                (IsSettingsScreen(view) && beforeSettings == ScreenView.Building);
            if (leavingBuilding && target == ScreenView.Map)
            {
                map.Camera.SetInputEnabled(false);
                transitions.LeaveBuilding(map.Camera, returnView, () => SetView(ScreenView.Map));
                return;
            }

            if (leavingBuilding && target != ScreenView.Building) map.Camera.SetView(returnView);
            SetView(target);
        }

        private void OpenBuilding(CityLocation target, BuildingTab tab = BuildingTab.Quests)
        {
            if (!CanNavigate) return;
            if (view == ScreenView.Building || (IsSettingsScreen(view) && beforeSettings == ScreenView.Building))
            {
                if (location == target)
                {
                    if (buildingTab != tab)
                    {
                        buildingTab = tab;
                        status = "";
                        page.anchoredPosition = Vector2.zero;
                    }
                    SetView(ScreenView.Building);
                    return;
                }
                map.Camera.SetView(returnView);
            }

            quests.End(attempt);
            attempt = null;
            unsavedResult = null;
            location = target;
            status = "";
            buildingTab = tab;
            SetView(ScreenView.Map);
            returnView = map.Camera.Current;
            map.Camera.SetInputEnabled(false);
            transitions.EnterBuilding(map.Camera, map.PositionOf(target), () => SetView(ScreenView.Building));
        }

        private void ShowAchievements()
        {
            if (!CanNavigate) return;
            showAchievements = true;
            Navigate(ScreenView.Profile);
        }

        private void ShowSettings()
        {
            if (!CanNavigate) return;
            if (IsSettingsScreen(view)) return;
            beforeSettings = view;
            SetView(ScreenView.Settings);
        }

        private void SetView(ScreenView next)
        {
            bool leavingBuilding = view == ScreenView.Building ||
                (IsSettingsScreen(view) && beforeSettings == ScreenView.Building);
            if (leavingBuilding && next != ScreenView.Building && !IsSettingsScreen(next))
                DropUnsavedAttempt();
            if (next != view)
            {
                if (IsSettingsScreen(view) && !IsSettingsScreen(next))
                {
                    editName = false;
                    backendAddressDraft = null;
                    CloseSettingsDialog();
                }
                BureauAudio.Play(BureauCue.Section);
                page.anchoredPosition = Vector2.zero;
            }
            view = next;
            // Старые объекты главной остаются в сцене скрытыми, главная теперь рисуется в коде (DrawHome)
            foreach (var item in home) item.SetActive(false);
            if (hud != null) foreach (var item in hud) item.SetActive(HudVisible);
            ApplyInsets();
            map.gameObject.SetActive(view == ScreenView.Map);
            scroll.gameObject.SetActive(view != ScreenView.Map);
            Refresh();
            RefreshMapInput();
        }

        private void RefreshMapInput() =>
            map.Camera.SetInputEnabled(view == ScreenView.Map && CanNavigate);

        private void Refresh()
        {
            if (quests == null) return;
            renderedDay = quests.Day;
            map.Refresh(quests);
            RefreshGamification();
            int selected = view == ScreenView.Home ? 0 : view == ScreenView.Tasks ? 1 :
                view == ScreenView.Map || view == ScreenView.Building ? 2 :
                view == ScreenView.Challenges || view == ScreenView.Benefit ? 3 : view == ScreenView.Profile || IsSettingsScreen(view) ? 4 : -1;
            for (int i = 0; i < navLabels.Length; i++)
            {
                if (navLabels[i] == null) continue;
                Color tint = i == selected ? CatalogHeroGreen : CatalogMuted;
                navLabels[i].color = tint;
                if (navIcons[i] != null)
                {
                    navIcons[i].color = tint;
                }
                if (navPills[i] != null) navPills[i].enabled = i == selected;
            }
            bool illustrated = view == ScreenView.Benefit || view == ScreenView.Tasks ||
                view == ScreenView.Profile || view == ScreenView.Home || IsSettingsScreen(view);
            var backdrop = scroll.viewport.GetComponent<Image>();
            backdrop.sprite = illustrated ? CityIcons.Art("s3-paper") : null;
            backdrop.color = illustrated ? Color.white : kit.Cream;
            if (scroll.gameObject.activeSelf) RenderPage();
        }

        private void RenderPage()
        {
            float offset = page.anchoredPosition.y;
            for (int i = page.childCount - 1; i >= 0; i--)
            {
                var child = page.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }

            float height;
            switch (view)
            {
                case ScreenView.Home: height = DrawHome(); break;
                case ScreenView.Tasks: height = DrawTasks(); break;
                case ScreenView.Profile: height = DrawProfile(); break;
                case ScreenView.Benefit: height = DrawBenefit(); break;
                case ScreenView.Puzzles: height = DrawFreePuzzles(); break;
                case ScreenView.Challenges: height = DrawChallenges(); break;
                case ScreenView.Building: height = DrawBuilding(); break;
                case ScreenView.Settings: height = DrawSettings(); break;
                case ScreenView.Help: height = DrawHelp(); break;
                default: height = 0; break;
            }
            page.sizeDelta = new Vector2(0, height);
            page.anchoredPosition = new Vector2(0, Mathf.Clamp(offset, 0, Mathf.Max(0, height - scroll.viewport.rect.height)));
            scroll.StopMovement();
        }

        private float DrawTasks() => caseDetails ? DrawCase(45f) : DrawCaseList();

        private float DrawAchievements(float startY)
        {
            float y = startY;
            foreach (QuestSystem.Achievement achievement in QuestSystem.Achievements)
            {
                bool unlocked = quests.IsUnlocked(achievement);
                var card = Row(achievement.Id, y, 78);
                kit.Box(card, unlocked ? new Color32(0xEC, 0xF8, 0xF0, 255) : Color.white, true);
                var name = CityUiKit.Rect("Name", card);
                CityUiKit.TopRow(name, 6, 24, 12, 12);
                kit.Text(name, (unlocked ? "✓ " : "• ") + achievement.Title, 16f, true,
                    unlocked ? kit.Accent : kit.Ink, TextAlignmentOptions.Left);
                var details = CityUiKit.Rect("Progress", card);
                CityUiKit.TopRow(details, 32, 36, 12, 12);
                int progress = quests.AchievementProgress(achievement);
                kit.Text(details, unlocked ? "Получено" : achievement.Description + $" • {progress}/{achievement.Target}",
                    12f, false, kit.Muted, TextAlignmentOptions.Left);
                y += 86;
            }
            return y + 8;
        }

        private float DrawRating(float startY)
        {
            float y = startY;
            Label("Рейтинг друзей", y, 26, 17, true);
            y += 32;
            y = DrawFriendRows(y);
            y += 10;
            Label("Рейтинг городов", y, 26, 17, true);
            y += 32;
            y = DrawCityRows(y);
            return y + 8;
        }

        private float DrawChallenges()
        {
            Heading("Игровые награды");
            return DrawChallengeCards(66f);
        }

        private float DrawChallengeCards(float y)
        {
            var card = Row("Weekly", y, 176);
            kit.Box(card, Color.white, true);
            LabelIn(card, "Челлендж недели", 10, 22, 17, true, kit.Ink, TextAlignmentOptions.Left);
            LabelIn(card, QuestSystem.ChallengeTarget + " оплат улыбкой", 34, 28, 22, true, kit.Accent, TextAlignmentOptions.Left);
            int progress = Mathf.Min(QuestSystem.ChallengeTarget, quests.WeeklyChallengeProgress);
            LabelIn(card, progress + " / " + QuestSystem.ChallengeTarget + " уже закрыто",
                64, 18, 12, false, kit.Muted, TextAlignmentOptions.Left);
            Bar(card, "Progress", 88, 12, progress / (float)QuestSystem.ChallengeTarget, kit.Accent);
            LabelIn(card, "Награда: " + QuestSystem.ChallengeCoins + " монет + " + QuestSystem.ChallengeXp + " XP",
                108, 18, 12, false, kit.Muted, TextAlignmentOptions.Left);
            var claim = CityUiKit.Rect("Claim", card);
            CityUiKit.TopRow(claim, 132, 34, 14, 14);
            kit.Button(claim, quests.CanClaimChallenge ? "Забрать награду" : progress >= QuestSystem.ChallengeTarget ? "Получено" : "Ещё " + (QuestSystem.ChallengeTarget - progress) + " оплат",
                () => ShowOutcome(quests.ClaimChallenge()), quests.CanClaimChallenge, 14).interactable = quests.CanClaimChallenge;
            y += 190f;

            var cash = Row("CashbackCard", y, 112);
            kit.Box(cash, Color.white, true);
            LabelIn(cash, "Персональный кэшбэк", 10, 22, 17, true, kit.Ink, TextAlignmentOptions.Left);
            LabelIn(cash, "За первую демооплату сегодня", 34, 20, 13, false, kit.Muted, TextAlignmentOptions.Left);
            LabelIn(cash, "+" + QuestSystem.CashbackCoins + " монет сегодня", 56, 22, 18, true, kit.Accent, TextAlignmentOptions.Left);
            var cashButton = CityUiKit.Rect("Claim", cash);
            CityUiKit.TopRow(cashButton, 76, 30, 14, 14);
            kit.Button(cashButton, quests.CanClaimCashback ? "Забрать монеты" : quests.PaidToday ? "Получено сегодня" : "Сначала сделай демооплату",
                () => ShowOutcome(quests.ClaimCashback()), quests.CanClaimCashback, 13).interactable = quests.CanClaimCashback;
            y += 126f;

            return y + 8;
        }

        private float DrawFriendRows(float y)
        {
            int[] order = { 0, 1, 2, 3 };
            Array.Sort(order, (a, b) => FriendScore(b).CompareTo(FriendScore(a)));
            for (int rank = 0; rank < order.Length; rank++)
            {
                int index = order[rank];
                bool me = index == 1;
                var row = Row("Friend" + index, y, 42);
                kit.Box(row, me ? new Color32(0xE8, 0xF6, 0xEC, 255) : Color.white, me);
                var name = CityUiKit.Rect("Name", row);
                CityUiKit.Stretch(name, left: 12, right: 92);
                kit.Text(name, (rank + 1) + ". " + FriendNames[index], 14f, me,
                    me ? kit.Accent : kit.Ink, TextAlignmentOptions.Left);
                var score = CityUiKit.Rect("Score", row);
                CityUiKit.Stretch(score, left: 100, right: 12);
                kit.Text(score, FriendScore(index) + " оплат", 13f, false,
                    me ? kit.Accent : kit.Muted, TextAlignmentOptions.Right);
                y += 48;
            }
            return y;
        }

        private float DrawCityRows(float y)
        {
            for (int i = 0; i < CityNames.Length; i++)
            {
                bool me = i == 0;
                var row = Row("City" + i, y, 42);
                kit.Box(row, me ? new Color32(0xE8, 0xF6, 0xEC, 255) : Color.white, me);
                var name = CityUiKit.Rect("Name", row);
                CityUiKit.Stretch(name, left: 12, right: 92);
                kit.Text(name, (i + 1) + ". " + CityNames[i], 14f, me,
                    me ? kit.Accent : kit.Ink, TextAlignmentOptions.Left);
                var score = CityUiKit.Rect("Score", row);
                CityUiKit.Stretch(score, left: 100, right: 12);
                kit.Text(score, CityScores[i] + " оплат", 13f, false,
                    me ? kit.Accent : kit.Muted, TextAlignmentOptions.Right);
                y += 48;
            }
            return y;
        }

        private static readonly string[] FriendNames = { "Аня", "Ты", "Максим", "Ира" };
        private static readonly string[] CityNames = { "Бюро улыбок", "Смехоград", "Бюрократов", "Тихий" };
        private static readonly int[] CityScores = { 128, 96, 74, 51 };

        private int FriendScore(int index)
        {
            switch (index)
            {
                case 0: return 12;
                case 1: return quests.WeeklyChallengeProgress;
                case 2: return 5;
                default: return 3;
            }
        }

        private void LabelIn(RectTransform parent, string text, float y, float height, float size,
            bool bold, Color color, TextAlignmentOptions alignment)
        {
            var rect = CityUiKit.Rect("Label", parent);
            CityUiKit.TopRow(rect, y, height, 14, 14);
            kit.Text(rect, text, size, bold, color, alignment);
        }

        private void Bar(RectTransform parent, string name, float y, float height, float progress, Color color)
        {
            var back = CityUiKit.Rect(name, parent);
            CityUiKit.TopRow(back, y, height, 14, 14);
            kit.Box(back, new Color32(0xE8, 0xF3, 0xEC, 255), false);
            var fill = CityUiKit.Rect("Fill", back);
            CityUiKit.Stretch(fill);
            fill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
            var image = CityUiKit.Image(fill, color, kit.Card);
            if (kit.Card != null && kit.Card.border != Vector4.zero) image.type = Image.Type.Sliced;
        }

        private float DrawBuilding()
        {
            CityLocationInfo info = CityLocations.Get(location);
            if (location == CityLocation.Bureau)
            {
                return DrawBureauBuilding(info);
            }
            Heading(info.Name);
            var back = Row("MapBack", 58, 38);
            kit.Button(back, "К карте", () => Navigate(ScreenView.Map));
            var tabs = Row("BuildingTabs", 105, 46);
            bool hasDecorations = location == CityLocation.Shop || location == CityLocation.Bureau;
            float tabWidth = hasDecorations ? 1f / 3f : .5f;
            Tab(tabs, "Задания", 0, buildingTab == BuildingTab.Quests, () => SelectBuildingTab(BuildingTab.Quests), tabWidth);
            Tab(tabs, quests.CanClaimGift || (quests.IsDone(location) && !quests.IsChestClaimed(location)) ? "Бонусы !" : "Бонусы",
                tabWidth, buildingTab == BuildingTab.Bonuses, () => SelectBuildingTab(BuildingTab.Bonuses), tabWidth);
            if (hasDecorations)
            {
                Tab(tabs, location == CityLocation.Shop ? "Каталог" : "Кабинет", tabWidth * 2,
                    buildingTab == BuildingTab.Decorations, () => SelectBuildingTab(BuildingTab.Decorations), tabWidth);
            }

            if (buildingTab == BuildingTab.Decorations)
            {
                return location == CityLocation.Shop ? DrawShop() : DrawCabinet();
            }

            if (buildingTab == BuildingTab.Bonuses)
            {
                bool gift = quests.CanClaimGift;
                bool chest = !quests.IsChestClaimed(location) && quests.IsDone(location);
                kit.Button(Row("DailyGift", 169, 55),
                    gift ? "Забрать ежедневный бонус / 30 монет" : "Ежедневный бонус получен",
                    () => ShowOutcome(quests.ClaimGift()), gift).interactable = gift;
                kit.Button(Row("Chest", 237, 55),
                    chest ? "Открыть сундук / 15 монет" : quests.IsChestClaimed(location) ? "Сундук открыт" : "Сундук за выполнение задания",
                    () => ShowOutcome(quests.ClaimChest(location)), chest).interactable = chest;
            }
            else
            {
                bool done = quests.IsDone(location);
                bool retry = unsavedResult != null;
                Label(info.Quest, 166, 52, 21, true);
                Label(done ? "Задание выполнено" : quests.Energy == 0 && info.ClueId != null
                    ? "Можно найти улику без награды за игру" : "20 монет + 10 XP / 1 энергия за победу", 220, 34);
                string action = retry ? "Повторить сохранение" : done ? "Играть снова" : "Играть";
                Action playAction = retry ? RetryResult : LaunchMiniGame;
                var play = kit.Button(Row("Launch", 261, 58), action, playAction, true, 17);
                play.interactable = retry || done || quests.Energy > 0 || info.ClueId != null;
                Label(CityLocations.GameName(info.Game), 321, 33);
                if (!play.interactable) Label("Энергию пополнит первая демооплата за день", 355, 35);
            }

            if (status == "Награда за задание получена" || status == "Награда получена")
            {
                var feedback = Row("BuildingReward", 398, 49);
                Pic(At(feedback, "Lupik", 5, 0, 48, 48), CityIcons.Art(LupikArt(LupikMood.Happy)), Color.white);
                Write(Slot(feedback, "RewardMessage", 0, 48, 60, 8), status, 14, true, kit.Ink);
            }
            else
            {
                Label(status, 398, 43, 14, true);
            }
            var current = game.Investigations.ActiveInvestigation;
            if (buildingTab == BuildingTab.Quests && current?.id == CaseId && info.ClueId != null)
            {
                float y = 450;
                if (current.collectedClues.Count == 0)
                {
                    y = DrawLupikTip(y, "Победа принесёт улику. Если есть энергия, за победу также начисляются монеты и XP.", LupikMood.Thinking);
                }
                else if (current.collectedClues.Count == 1 && current.collectedClues.Contains(info.ClueId))
                {
                    y = DrawLupikTip(y, "Первая улика в деле! За монеты можно купить вещи для кабинета. Первая демооплата дня пополняет энергию. XP повышает уровень.", LupikMood.Surprised);
                }
                if (current.collectedClues.Contains(info.ClueId))
                {
                    kit.Button(Row("ReturnToCase", y, 48), "К расследованию", OpenCase, true);
                    y += 56;
                }
                return y;
            }
            return 450;
        }

        private void SelectBuildingTab(BuildingTab tab)
        {
            buildingTab = tab;
            status = "";
            page.anchoredPosition = Vector2.zero;
            ApplyInsets();
            RenderPage();
        }

        private void Tab(RectTransform parent, string label, float start, bool active, Action click, float width = .5f)
        {
            var tab = CityUiKit.Rect(label, parent);
            CityUiKit.RowFraction(tab, start, start + width);
            kit.Button(tab, label, click, active);
        }

        private void Heading(string text) => Label(text, 1, 53, 27, true);

        private void Label(string text, float y, float height, float size = 15, bool bold = false) =>
            kit.Text(Row(text, y, height), text, size, bold);

        private RectTransform Row(string name, float y, float height)
        {
            var row = CityUiKit.Rect(name, page);
            CityUiKit.TopRow(row, y, height, 16, 16);
            return row;
        }

        private void ApplyMotionSetting()
        {
            bool reduce = PlayerPrefs.GetInt(MotionKey, 0) != 0;
            transitions.ReduceMotion = reduce;
            map.ReduceMotion = reduce;
        }

        private void LaunchMiniGame()
        {
            if (!CanNavigate) return;
            attempt = quests.Begin(location);
            if (attempt == null) { ShowOutcome(QuestOutcome.NoEnergy); return; }
            status = "";
            miniGames.PanelRoot.SetAsLastSibling();
            try
            {
                miniGames.BeginCityGame(attempt.Game, attempt.TaskId, CityLocations.Get(location).Variant, game.Emulator.CurrentDate);
                transitions.Slide(miniGames.PanelRoot, true, null);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                miniGames.EndCityGame();
                DropUnsavedAttempt();
                status = "Мини-игра не загрузилась";
                Refresh();
            }
        }

        private void CompleteMiniGame(MiniGameResult result)
        {
            QuestOutcome outcome = quests.Complete(attempt, result);
            unsavedResult = outcome == QuestOutcome.SaveFailed ? result : null;
            if (outcome == QuestOutcome.Unavailable || outcome == QuestOutcome.SaveFailed)
            {
                ShowOutcome(outcome);
                return;
            }

            string clue = CityLocations.Get(attempt.Location).ClueId;
            var investigation = game.Investigations.ActiveInvestigation;
            if (clue != null && investigation?.id == CaseId && !investigation.collectedClues.Contains(clue))
            {
                if (!game.Investigations.TryCollectClue(clue))
                {
                    unsavedResult = result;
                    ShowOutcome(QuestOutcome.SaveFailed);
                    return;
                }

                status = outcome == QuestOutcome.Saved
                    ? "Улика в деле! +20 монет и +10 XP" : "Улика добавлена в дело";
                Refresh();
                return;
            }
            ShowOutcome(outcome);
        }

        private void CloseMiniGame()
        {
            if (transitions.Busy || attempt == null) return;
            transitions.Slide(miniGames.PanelRoot, false, () =>
            {
                miniGames.EndCityGame();
                if (unsavedResult == null) DropUnsavedAttempt();
                Refresh();
            });
        }

        private void RetryResult()
        {
            CompleteMiniGame(unsavedResult);
            if (unsavedResult == null) DropUnsavedAttempt();
        }

        private void DropUnsavedAttempt()
        {
            quests.End(attempt);
            attempt = null;
            unsavedResult = null;
        }

        private void ShowOutcome(QuestOutcome outcome)
        {
            if (outcome == QuestOutcome.Saved)
            {
                BureauAudio.Play(BureauCue.Reward);
            }
            switch (outcome)
            {
                case QuestOutcome.Saved: status = buildingTab == BuildingTab.Quests ? "Награда за задание получена" : "Награда получена"; break;
                case QuestOutcome.AlreadyDone: status = "Награда уже получена"; break;
                case QuestOutcome.NoEnergy: status = "Недостаточно энергии"; break;
                case QuestOutcome.SaveFailed: status = "Сохранение не удалось. Попробуй ещё раз"; break;
                default: status = "Задание или награда больше не доступны"; break;
            }
            Refresh();
        }

        private void UpdateToast(float time)
        {
            if (showingToast != null)
            {
                if (time < toastEnds) return;
                var displayed = showingToast;
                HideToast();
                quests.MarkToastShown(displayed);
                if (quests.PendingAchievement == displayed)
                {
                    deferredToast = displayed.Id;
                    retryToastAt = time + 30f;
                }
            }

            var pending = quests.PendingAchievement;
            if (pending == null || (pending.Id == deferredToast && time < retryToastAt)) return;
            showingToast = pending;
            toastText.text = "Достижение получено\n" + pending.Title;
            toast.gameObject.SetActive(true);
            toastEnds = time + 3.2f;
        }

        private void HideToast()
        {
            showingToast = null;
            if (toast != null) toast.gameObject.SetActive(false);
        }

        private T Find<T>(string path) where T : Component => root.Find(path).GetComponent<T>();
    }
}
