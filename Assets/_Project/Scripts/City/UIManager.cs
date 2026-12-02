using System;
using DeloMiniGames;
using DeloUlybki.UI.HUD;
using DeloUlybki.UI.MiniGames;
using TMPro;
using Ulybograd.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DeloUlybki.City
{
    [DisallowMultipleComponent]
    public sealed class UIManager : MonoBehaviour
    {
        private enum ScreenView { Home, Map, Tasks, Profile, Building, Settings }
        private enum BuildingTab { Quests, Bonuses }

        private const string MotionKey = "delo_ulybki.reduce_motion";
        private static readonly string[] HomeObjects =
            { "Title", "Subtitle", "HeroCard", "CasesTile", "PuzzlesTile", "RewardsTile", "CharactersTile" };

        private readonly TMP_Text[] navLabels = new TMP_Text[5];
        private GameObject[] home;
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
        private RectTransform achievementFill;
        private TMP_Text achievementCount;
        private RectTransform toast;
        private TMP_Text toastText;
        private QuestSystem.Achievement showingToast;
        private string deferredToast;
        private float retryToastAt;
        private Action logout;
        private ScreenView view;
        private ScreenView beforeSettings;
        private CityLocation location;
        private BuildingTab buildingTab;
        private bool showAchievements;
        private bool initialized;
        private string status = "";
        private string renderedDay;
        private float dayCheck;
        private float toastEnds;
        private float safeBottom = -1;

        public void SetUp(CityMapArtwork cityArtwork, Button settings, Action logout)
        {
            this.logout = logout;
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
            CityUiKit.Stretch(body, 0, 76, 0, 108);
            var mapRect = CityUiKit.Rect("Map", body);
            CityUiKit.Stretch(mapRect);
            map = mapRect.gameObject.AddComponent<MapManager>();
            map.Build(kit, artwork);
            map.Selected += OpenBuilding;
            BuildScrollView();
            BuildHud(settings);
            BuildNav();
            BuildToast();
            transitions = gameObject.AddComponent<SceneTransitionManager>();
            transitions.SetUp(root, kit.Cream);
            transitions.Settled += RefreshMapInput;
            ApplyMotionSetting();

            continueButton.onClick.AddListener(() => OpenBuilding(NextLocation()));
            Find<Button>("CasesTile").onClick.AddListener(() => Navigate(ScreenView.Tasks));
            Find<Button>("RewardsTile").onClick.AddListener(ShowAchievements);
            miniGames.CityCompleted += CompleteMiniGame;
            miniGames.CityCloseRequested += CloseMiniGame;
            miniGames.PanelRoot.SetAsLastSibling();

            initialized = true;
            SetView(ScreenView.Home);
        }

        private void OnEnable()
        {
            if (initialized) Subscribe();
        }

        private void Start()
        {
            if (initialized) Subscribe();
        }

        private void Subscribe()
        {
            quests.Changed -= Refresh;
            quests.Changed += Refresh;
            Refresh();
            RefreshMapInput();
        }

        private void OnDisable()
        {
            if (!initialized) return;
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
            if (defaultArtwork != null) Destroy(defaultArtwork);
        }

        private void Update()
        {
            if (!initialized) return;
            float time = Time.unscaledTime;
            UpdateSafeArea();
            if (time >= dayCheck)
            {
                dayCheck = time + 1f;
                if (renderedDay != quests.Day)
                {
                    game.EnergySystem.RefreshDailyEnergy();
                    Refresh();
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
            if (miniGames.IsOpen) { miniGames.Close(); return; }
            if (view == ScreenView.Settings) { SetView(beforeSettings); return; }
            if (view == ScreenView.Building) { Navigate(ScreenView.Map); return; }
            if (view != ScreenView.Home) Navigate(ScreenView.Home);
        }

        private void UpdateSafeArea()
        {
            Rect safe = UnityEngine.Screen.safeArea;
            float inset = safe.yMin * root.rect.height / Mathf.Max(1f, UnityEngine.Screen.height);
            if (Mathf.Approximately(inset, safeBottom)) return;
            safeBottom = inset;
            var position = nav.anchoredPosition;
            nav.anchoredPosition = new Vector2(position.x, inset);
            CityUiKit.Stretch(body, 0, 76 + inset, 0, 108);
        }

        private void BuildHud(Button settings)
        {
            var row = CityUiKit.Rect("HudDetails", root);
            CityUiKit.TopRow(row, 56, 40, 141, 71);
            TMP_Text energy = AddHudChip(row, "Energy", 0, .28f);
            TMP_Text xp = AddHudChip(row, "XP", .28f, .62f);
            GetComponent<MainHudView>().BindCityLabels(energy, xp);

            var medal = CityUiKit.Rect("AchievementsHUD", row);
            CityUiKit.RowFraction(medal, .62f, 1f);
            kit.Button(medal, "", ShowAchievements);
            var caption = CityUiKit.Rect("AchievementCount", medal);
            CityUiKit.TopRow(caption, 0, 29, artwork.achievementIcon != null ? 16 : 0);
            achievementCount = kit.Text(caption, "", 12, true);
            if (artwork.achievementIcon != null)
            {
                var icon = CityUiKit.Rect("AchievementIcon", medal);
                CityUiKit.TopRow(icon, 2, 24);
                icon.anchorMax = new Vector2(.42f, 1);
                var graphic = CityUiKit.Image(icon, Color.white, artwork.achievementIcon);
                graphic.preserveAspect = true;
            }

            var track = CityUiKit.Rect("Progress", medal);
            CityUiKit.TopRow(track, 28, 4, 6, 6);
            CityUiKit.Image(track, kit.Outline);
            achievementFill = CityUiKit.Rect("Fill", track);
            CityUiKit.Stretch(achievementFill);
            CityUiKit.Image(achievementFill, kit.Accent);
            if (artwork.settingsIcon != null) CityUiKit.SpriteIcon((RectTransform)settings.transform, artwork.settingsIcon);
            else kit.Text((RectTransform)settings.transform, "Опции", 11, true);
            settings.onClick.AddListener(ShowSettings);
        }

        private TMP_Text AddHudChip(RectTransform row, string name, float start, float end)
        {
            var chip = CityUiKit.Rect(name, row);
            CityUiKit.RowFraction(chip, start, end);
            kit.Box(chip, Color.white, true);
            return kit.Text(chip, "", 13, true);
        }

        private void BuildNav()
        {
            nav = (RectTransform)root.Find("BottomNav");
            nav.anchorMin = Vector2.zero;
            nav.anchorMax = new Vector2(1f, 0f);
            nav.pivot = new Vector2(.5f, 0);
            nav.sizeDelta = new Vector2(0, 76);
            nav.anchoredPosition = Vector2.zero;
            nav.SetAsLastSibling();
            WireTab(0, "Главная", () => Navigate(ScreenView.Home));
            WireTab(1, "Карта", () => Navigate(ScreenView.Map));
            WireTab(3, "Задания", () => Navigate(ScreenView.Tasks));
            WireTab(4, "Профиль", () =>
            {
                if (view != ScreenView.Profile) showAchievements = false;
                Navigate(ScreenView.Profile);
            });
            nav.Find("Tab_2").gameObject.SetActive(false);
            var bureau = CityUiKit.Rect("BureauShortcut", nav);
            bureau.anchorMin = bureau.anchorMax = new Vector2(.5f, 0);
            bureau.sizeDelta = new Vector2(66f, 60f);
            bureau.anchoredPosition = new Vector2(0f, 49f);
            kit.Button(bureau, "Бюро", () => OpenBuilding(CityLocation.Bureau), true, 16);
        }

        private void WireTab(int index, string title, Action click)
        {
            var button = nav.Find("Tab_" + index).GetComponent<Button>();
            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(index * .2f, 0);
            rect.anchorMax = new Vector2((index + 1) * .2f, 0);
            rect.offsetMin = new Vector2(2, 12);
            rect.offsetMax = new Vector2(-2, 60);
            var label = button.GetComponentInChildren<TMP_Text>();
            label.text = title;
            navLabels[index] = label;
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

        private CityLocation NextLocation()
        {
            foreach (var item in CityLocations.All)
                if (!quests.IsDone(item.Id)) return item.Id;
            return CityLocation.Bureau;
        }

        private bool CanNavigate => !transitions.Busy && !miniGames.IsOpen;

        private void Navigate(ScreenView target)
        {
            if (!CanNavigate) return;
            bool leavingBuilding = view == ScreenView.Building ||
                (view == ScreenView.Settings && beforeSettings == ScreenView.Building);
            if (leavingBuilding && target == ScreenView.Map)
            {
                map.Camera.SetInputEnabled(false);
                transitions.LeaveBuilding(map.Camera, returnView, () => SetView(ScreenView.Map));
                return;
            }

            if (leavingBuilding && target != ScreenView.Building) map.Camera.SetView(returnView);
            SetView(target);
        }

        private void OpenBuilding(CityLocation target)
        {
            if (!CanNavigate) return;
            if (view == ScreenView.Building || (view == ScreenView.Settings && beforeSettings == ScreenView.Building))
            {
                if (location == target) { SetView(ScreenView.Building); return; }
                map.Camera.SetView(returnView);
            }

            quests.End(attempt);
            attempt = null;
            unsavedResult = null;
            location = target;
            status = "";
            buildingTab = BuildingTab.Quests;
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
            if (view == ScreenView.Settings) { SetView(beforeSettings); return; }
            beforeSettings = view;
            SetView(ScreenView.Settings);
        }

        private void SetView(ScreenView next)
        {
            bool leavingBuilding = view == ScreenView.Building ||
                (view == ScreenView.Settings && beforeSettings == ScreenView.Building);
            if (leavingBuilding && next != ScreenView.Building && next != ScreenView.Settings)
                DropUnsavedAttempt();
            if (next != view) page.anchoredPosition = Vector2.zero;
            view = next;
            foreach (var item in home) item.SetActive(view == ScreenView.Home);
            map.gameObject.SetActive(view == ScreenView.Map);
            scroll.gameObject.SetActive(view != ScreenView.Home && view != ScreenView.Map);
            Refresh();
            RefreshMapInput();
        }

        private void RefreshMapInput() => map.Camera.SetInputEnabled(view == ScreenView.Map && CanNavigate);

        private void Refresh()
        {
            renderedDay = quests.Day;
            map.Refresh(quests);
            int total = QuestSystem.Achievements.Count;
            int earned = quests.CompletedCount;
            achievementCount.text = artwork.achievementIcon != null ? $"{earned}/{total}" : $"Нагр. {earned}/{total}";
            achievementFill.anchorMax = new Vector2((float)earned / total, 1);
            int selected = view == ScreenView.Home ? 0 : view == ScreenView.Map || view == ScreenView.Building ? 1 :
                view == ScreenView.Tasks ? 3 : view == ScreenView.Profile ? 4 : -1;
            for (int i = 0; i < navLabels.Length; i++)
                if (navLabels[i] != null) navLabels[i].color = i == selected ? kit.Accent : kit.Muted;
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
                case ScreenView.Tasks: height = DrawTasks(); break;
                case ScreenView.Profile: height = DrawProfile(); break;
                case ScreenView.Building: height = DrawBuilding(); break;
                default: height = DrawSettings(); break;
            }
            page.sizeDelta = new Vector2(0, height);
            page.anchoredPosition = new Vector2(0, Mathf.Clamp(offset, 0, Mathf.Max(0, height - scroll.viewport.rect.height)));
            scroll.StopMovement();
        }

        private float DrawTasks()
        {
            Heading("Задания");
            float y = 60f;
            foreach (var info in CityLocations.All)
            {
                var row = Row(info.Id.ToString(), y, 62);
                bool done = quests.IsDone(info.Id);
                kit.Button(row, $"{info.Name} / {info.Quest}\n{(done ? "Выполнено" : "20 монет + 10 XP")}",
                    () => OpenBuilding(info.Id), false, 15);
                y += 70f;
            }
            return y + 8;
        }

        private float DrawProfile()
        {
            Heading("Профиль");
            var tabs = Row("ProfileTabs", 62, 42);
            Tab(tabs, "Игрок", 0, !showAchievements, () => { showAchievements = false; RenderPage(); });
            Tab(tabs, "Достижения", .5f, showAchievements, () => { showAchievements = true; RenderPage(); });
            if (!showAchievements)
            {
                Label("Ранг / " + game.Experience.Rank, 120, 45, 17, true);
                Label("Опыт / " + game.XP + " XP", 167, 40);
                return 224;
            }

            float y = 118;
            foreach (QuestSystem.Achievement achievement in QuestSystem.Achievements)
            {
                var card = Row(achievement.Id, y, 75);
                kit.Box(card, Color.white, true);
                var name = CityUiKit.Rect("Name", card);
                CityUiKit.TopRow(name, 6, 28, 8, 8);
                kit.Text(name, achievement.Title, 17f, true);
                var details = CityUiKit.Rect("Progress", card);
                CityUiKit.TopRow(details, 34, 32, 8, 8);
                int progress = quests.AchievementProgress(achievement);
                kit.Text(details, achievement.Description + $" / {progress}/{achievement.Target}", 13);
                y += 82;
            }
            return y + 8;
        }

        private float DrawBuilding()
        {
            CityLocationInfo info = CityLocations.Get(location);
            Heading(info.Name);
            var back = Row("MapBack", 58, 38);
            kit.Button(back, "К карте", () => Navigate(ScreenView.Map));
            var tabs = Row("BuildingTabs", 105, 46);
            Tab(tabs, "Доска квестов", 0, buildingTab == BuildingTab.Quests, () => SelectBuildingTab(BuildingTab.Quests));
            Tab(tabs, quests.CanClaimGift || (quests.IsDone(location) && !quests.IsChestClaimed(location)) ? "Бонусы !" : "Бонусы", .5f, buildingTab == BuildingTab.Bonuses, () => SelectBuildingTab(BuildingTab.Bonuses));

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
                Label(done ? "Задание выполнено" : "20 монет + 10 XP / 1 энергия за победу", 220, 34);
                string action = retry ? "Повторить сохранение" : done ? "Играть снова" : "Играть";
                Action playAction = retry ? RetryResult : LaunchMiniGame;
                var play = kit.Button(Row("Launch", 261, 58), action, playAction, true, 17);
                play.interactable = retry || done || quests.Energy > 0;
                Label(CityLocations.GameName(info.Game), 321, 33);
                if (!play.interactable) Label("Энергия восстановится завтра", 355, 35);
            }

            Label(status, 398, 43, 14, true);
            return 450;
        }

        private float DrawSettings()
        {
            Heading("Настройки");
            kit.Button(Row("Motion", 67, 52), transitions.ReduceMotion ? "Анимация: сокращённая" : "Анимация: полная", () =>
            {
                PlayerPrefs.SetInt(MotionKey, transitions.ReduceMotion ? 0 : 1);
                PlayerPrefs.Save();
                ApplyMotionSetting();
                RenderPage();
            });
            kit.Button(Row("CloseSettings", 130, 48), "Назад", () => SetView(beforeSettings), true);
            kit.Button(Row("Logout", 190, 48), "Выйти из аккаунта", () =>
            {
                if (beforeSettings == ScreenView.Building) map.Camera.SetView(returnView);
                DropUnsavedAttempt();
                SetView(ScreenView.Home);
                logout();
            });
            return 256;
        }

        private void SelectBuildingTab(BuildingTab tab)
        {
            buildingTab = tab;
            status = "";
            RenderPage();
        }

        private void Tab(RectTransform parent, string label, float start, bool active, Action click)
        {
            var tab = CityUiKit.Rect(label, parent);
            CityUiKit.RowFraction(tab, start, start + .5f);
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
                miniGames.BeginCityGame(attempt.Game, attempt.TaskId, CityLocations.Get(location).Variant);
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
            if (attempt != null && !attempt.Practice && outcome != QuestOutcome.AlreadyDone) ShowOutcome(outcome);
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
