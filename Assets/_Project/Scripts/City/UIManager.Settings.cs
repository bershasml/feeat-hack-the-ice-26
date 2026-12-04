using System;
using System.Collections;
using DeloUlybki.UI.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Ulybograd.Core.Services;

namespace DeloUlybki.City
{
    /// <summary>
    /// Настройки игры в PlayerPrefs. Публичные свойства можно читать из любого кода
    /// (например, звук — из аудио-системы напарника).
    /// </summary>
    public static class SettingsPrefs
    {
        private const string Prefix = "delo_ulybki.";

        private static bool GetBool(string key, bool fallback) => PlayerPrefs.GetInt(Prefix + key, fallback ? 1 : 0) != 0;

        private static void SetBool(string key, bool value)
        {
            PlayerPrefs.SetInt(Prefix + key, value ? 1 : 0);
            PlayerPrefs.Save();
        }

        internal static string GetPlayerName(string fallback)
        {
            string value = PlayerPrefs.GetString(Prefix + "player_name", "");
            return string.IsNullOrWhiteSpace(value) ? fallback : value;
        }

        public static string PlayerName
        {
            get => GetPlayerName("Детектив");
            set
            {
                PlayerPrefs.SetString(Prefix + "player_name", value ?? "");
                PlayerPrefs.Save();
            }
        }

        public static bool TutorialDone { get => GetBool("tutorial_done", false); set => SetBool("tutorial_done", value); }
        public static bool SmileConnected { get => GetBool("smile_connected", false); set => SetBool("smile_connected", value); }
        public static bool SmileRemind { get => GetBool("smile_remind", true); set => SetBool("smile_remind", value); }
        public static bool NotifyStreak { get => GetBool("notify_streak", true); set => SetBool("notify_streak", value); }
        public static bool NotifyDaily { get => GetBool("notify_daily", true); set => SetBool("notify_daily", value); }
        public static bool NotifyRewards { get => GetBool("notify_rewards", true); set => SetBool("notify_rewards", value); }
        public static bool Music { get => BureauAudio.MusicEnabled; set => BureauAudio.MusicEnabled = value; }
        public static bool Sounds
        {
            get => PuzzleFeedback.Sound;
            set => PuzzleFeedback.SetSound(value);
        }

        public static float MusicVolume { get => BureauAudio.MusicVolume; set => BureauAudio.MusicVolume = value; }
        public static float EffectsVolume { get => BureauAudio.EffectsVolume; set => BureauAudio.EffectsVolume = value; }

        // 0 — обычный, 1 — крупный, 2 — очень крупный
        public static int TextSizeIndex
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "text_size", 0), 0, 2);
            set
            {
                PlayerPrefs.SetInt(Prefix + "text_size", Mathf.Clamp(value, 0, 2));
                PlayerPrefs.Save();
            }
        }

        public static float TextScale
        {
            get
            {
                switch (TextSizeIndex)
                {
                    case 1: return 1.12f;
                    case 2: return 1.25f;
                    default: return 1f;
                }
            }
        }

        // Ключи, которые стираются при «Сбросить прогресс» (настройки и вход остаются)
        internal static void ClearProgressKeys()
        {
            PlayerPrefs.DeleteKey(Prefix + "tutorial_done");
            PlayerPrefs.DeleteKey("delo_ulybki.city_guide_skipped");
            PlayerPrefs.DeleteKey("delo_ulybki.onboarding_done");
        }
    }

    /// <summary>Экран настроек.</summary>
    public sealed partial class UIManager
    {
        // Где лежит телефон/логин после входа (см. LocalAuthStub)
        private const string AuthIdKey = "delo_ulybki.auth.email";

        private static readonly Color SettingsCard = new Color32(255, 253, 245, 255);
        private static readonly Color SettingsLine = new Color32(226, 230, 212, 255);
        private static readonly Color SettingsGreen = new Color32(38, 119, 77, 255);
        private static readonly Color Danger = new Color32(156, 56, 78, 255);

        private const float SettingsRowHeight = 50f;
        private const float SettingsInset = 16f;

        private bool editName;
        private string nameDraft = "";
        private string backendAddressDraft;
        private bool showSmileHow = true;
        private bool showPrivacy;
        private bool showAbout;
        private float settingsScrollOffset;
        private RectTransform settingsDialog;
        private TMP_Text backendStatusLabel;
        private int openFaq = -1;

        private static readonly string[] FaqQuestions =
        {
            "Как работает оплата улыбкой?",
            "Зачем нужны задания и улики?",
            "Как не потерять серию?",
            "Как получить тестовые бонусы Спасибо?",
            "Как восстанавливается энергия?"
        };

        private static readonly string[] FaqAnswers =
        {
            "Подключи деморежим в «Бонусах». Отмечай демооплату в игре: она засчитывается один раз за игровой день. Реальных списаний и распознавания лица нет.",
            "Городские задания дают монеты и опыт. Чтобы раскрыть дело, собери три улики в мини-играх и отметь оплату в три разных игровых дня после начала дела.",
            $"В первые {RewardService.DemoDurationDays} игровых дней дела отмечай демооплату каждый день. Пропуск прерывает текущую серию, но до конца этого срока можно собрать новую. Игра учитывает лучшую серию.",
            $"Раскрой дело и собери серию из {RewardService.DemoRequiredDays} дней подряд в первые {RewardService.DemoDurationDays} дней дела. Затем забери {RewardService.DemoRewardAmount} тестовых бонусов в разделе «Бонусы».",
            $"Первая демооплата в каждый игровой день восстанавливает энергию до {EnergyService.MaxEnergy}. Повторная оплата в тот же день энергию не пополнит."
        };

        // Применяет сохранённые настройки при запуске
        private void ApplySavedSettings()
        {
            CityUiKit.TextScale = SettingsPrefs.TextScale;
        }

        private void ReplayOnboarding()
        {
            replayingOnboarding = true;
            onboardingStep = OnboardingStep.Welcome;
            SetView(ScreenView.Home);
            scroll.enabled = false;
            DrawOnboardingStep();
        }

        private float DrawSettings()
        {
            DrawSettingsHeader(false);
            float y = 144f;
            y = Section("Аккаунт", y, DrawAccountCard);
            y = Section("Оплата улыбкой", y, DrawSmileCard);
            y = Section("Уведомления Лупика", y, DrawNotifyCard);
            y = Section("Демосервер", y, DrawBackendCard);
            y = Section("Звук и вид", y, DrawLookCard);
            y = Section("Обучение", y, card =>
            {
                var row = RowItem(card, 0, "nav_home", "Пройти обучение заново", "Лупик покажет, где что находится", false);
                row.name = "ReplayTutorial";
                RowLink(row, SettingsRowHeight, () => { editName = false; ReplayOnboarding(); });
                var hints = RowItem(card, SettingsRowHeight, "hud_bell", "Подсказки Лупика", "Советы на главной и в зданиях", true);
                Switch(hints, GuideEnabled, value =>
                {
                    PlayerPrefs.SetInt(GuideSkippedKey, value ? 0 : 1);
                    PlayerPrefs.Save();
                    Refresh();
                });
                return 2 * SettingsRowHeight;
            });
            y = Section(null, y, card =>
            {
                var help = RowItem(card, 0, "settings:help", "Помощь и данные", "Вопросы, конфиденциальность и выход", false);
                help.name = "OpenHelp";
                RowLink(help, SettingsRowHeight, () =>
                {
                    settingsScrollOffset = page.anchoredPosition.y;
                    editName = false;
                    SetView(ScreenView.Help);
                });
                return SettingsRowHeight;
            });
            return y + 6;
        }

        private float DrawHelp()
        {
            DrawSettingsHeader(true);
            float y = Section(null, 144, DrawHelpCard);
            y = Section("Данные", y, DrawDataCard);
            var logoutRect = Slot(page, "Logout", y + 4, 46, SettingsInset, SettingsInset);
            var logoutButton = kit.Button(logoutRect, "Выйти из аккаунта", LogoutFromSettings, false, 15);
            logoutButton.targetGraphic.color = new Color32(255, 248, 247, 255);
            logoutRect.GetComponentInChildren<TMP_Text>().color = Danger;
            SettingsIcon(At(logoutRect, "Icon", 19, 13, 20, 20), "settings:logout", Danger);
            return y + 66f;
        }

        private void DrawSettingsHeader(bool help)
        {
            var hero = Slot(page, "Header", 0, 142, 0, 0);
            hero.gameObject.AddComponent<RectMask2D>();
            Disc(AtRight(hero, "Leaf", -31, 42, 152, 107), new Color32(207, 229, 193, 133));
            Disc(AtRight(hero, "Leaf", 82, 91, 105, 72), new Color32(208, 231, 199, 120));
            Disc(AtRight(hero, "Leaf", 50, 39, 115, 68), new Color32(220, 234, 204, 140));
            Pic(AtRight(hero, "Spark", 20, 73, 19, 19), CityIcons.Art("bonus-spark"), new Color32(143, 181, 111, 170));
            Pic(AtRight(hero, "Lupik", 30, help ? 33 : 43, 151, 151),
                CityIcons.Art(help ? "lupik-thinking" : "lupik-transparent-onboarding"), Color.white);
            if (!help)
                Pic(At(hero, "Logo", 17, 10, 113, 45), CityIcons.Art("catalog-logo"), Color.white);
            Say(hero, help ? 69 : 67, 50, help ? "Помощь" : "Настройки", 31, true, CatalogInk,
                left: SettingsInset, right: 155);
            var back = AtRight(hero, "SettingsBack", SettingsInset, 10, 78, 35);
            kit.Button(back, "Назад", help ? (Action)ReturnToSettings : CloseSettings, false, 13);
        }

        private void CloseSettings() => SetView(beforeSettings);

        private void ReturnToSettings()
        {
            SetView(ScreenView.Settings);
            Canvas.ForceUpdateCanvases();
            float range = Mathf.Max(0, page.rect.height - scroll.viewport.rect.height);
            page.anchoredPosition = Vector2.up * Mathf.Clamp(settingsScrollOffset, 0, range);
        }

        private void LogoutFromSettings()
        {
            if (beforeSettings == ScreenView.Building) map.Camera.SetView(returnView);
            DropUnsavedAttempt();
            SetView(ScreenView.Home);
            logout();
        }

        private float Section(string title, float y, Func<RectTransform, float> fill)
        {
            if (!string.IsNullOrEmpty(title))
            {
                Say(page, y, 23, title, 16, true, CatalogInk, left: SettingsInset + 3);
                Pic(AtRight(page, "Spark", SettingsInset + 3, y + 5, 13, 13),
                    CityIcons.Art("bonus-spark"), new Color32(168, 195, 146, 180));
                y += 25;
            }

            var shadow = Slot(page, "Shadow", y + 2, 1, SettingsInset, SettingsInset);
            kit.Box(shadow, new Color32(67, 98, 54, 23));
            var card = Slot(page, "SettingsCard", y, 100, SettingsInset, SettingsInset);
            kit.Box(card, SettingsCard, true);
            float height = fill(card);
            CityUiKit.TopRow(shadow, y + 2, height, SettingsInset, SettingsInset);
            CityUiKit.TopRow(card, y, height, SettingsInset, SettingsInset);
            return y + height + 12;
        }

        private float DrawAccountCard(RectTransform card)
        {
            var avatarRect = At(card, "Avatar", 13, 10, 72, 72);
            Sprite avatar = CityIcons.Art("lupik-profile-avatar");
            Disc(avatarRect, SoftGreen);
            if (avatar != null)
            {
                avatarRect.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                var picture = CityUiKit.Rect("AvatarImage", avatarRect);
                CityUiKit.Stretch(picture);
                Pic(picture, avatar, Color.white);
            }

            var name = Say(card, 18, 28, DisplayName, 21, true, CatalogInk, left: 95, right: 14);
            name.richText = false;
            string account = PlayerPrefs.GetString(AuthIdKey, "");
            var login = Say(card, 45, 26, string.IsNullOrEmpty(account) ? "Гость" : account, 14, false, kit.Muted, left: 95, right: 14);
            login.richText = false;
            login.overflowMode = TextOverflowModes.Ellipsis;
            login.textWrappingMode = TextWrappingModes.NoWrap;

            const float y = 86f;
            if (!editName)
            {
                var edit = Slot(card, "EditName", y, 39, 12, 12);
                var button = kit.Button(edit, "Изменить имя", () =>
                {
                    editName = true;
                    nameDraft = DisplayName;
                    RenderPage();
                }, false, 14);
                button.targetGraphic.color = new Color32(246, 247, 233, 255);
                return y + 49;
            }

            var field = Slot(card, "NameField", y, 42, 12, 12);
            var input = CreateInput(field, nameDraft, "Как тебя зовут?");
            input.onValueChanged.AddListener(value => nameDraft = value);
            var buttons = Slot(card, "NameButtons", y + 50, 40, 12, 12);
            var cancel = CityUiKit.Rect("Cancel", buttons);
            CityUiKit.RowFraction(cancel, 0, .5f, 3);
            kit.Button(cancel, "Отмена", () => { editName = false; RenderPage(); }, false, 14);
            var save = CityUiKit.Rect("Save", buttons);
            CityUiKit.RowFraction(save, .5f, 1, 3);
            kit.Button(save, "Сохранить", () =>
            {
                string value = (nameDraft ?? "").Trim();
                if (value.Length > 0) SettingsPrefs.PlayerName = value;
                editName = false;
                RenderPage();
            }, true, 14);
            return y + 100;
        }

        private float DrawSmileCard(RectTransform card)
        {
            bool connected = game.IsSmilePayConnected;
            var statusRow = RowItem(card, 0, "art:bureau-mark", "Оплата улыбкой",
                connected ? "Демо подключено" : "Пока не подключена", false);
            Disc(AtRight(statusRow, "State", 17, 20, 10, 10), connected ? SettingsGreen : new Color32(159, 174, 156, 255));

            var how = RowItem(card, SettingsRowHeight, null, "Как это работает", "", true, 42f);
            RowLink(how, 42, () => { showSmileHow = !showSmileHow; RenderPage(); }, showSmileHow);
            float y = SettingsRowHeight + 42;
            if (showSmileHow)
            {
                const string steps = "После демоподключения отмечай дни с оплатой улыбкой. Условия тестовых бонусов указаны в разделе «Бонусы».";
                y = DrawSettingsParagraph(card, "SmileInstructions", y, steps);
            }

            var connect = Slot(card, "SmileOffer", y + 2, 39, 12, 12);
            var button = kit.Button(connect, connected ? "Условия демонстрации" : "Условия и подключение (демо)",
                OpenSmilePayOffer, true, 14);
            button.targetGraphic.color = SettingsGreen;
            return y + 51;
        }

        private float DrawNotifyCard(RectTransform card)
        {
            var notifications = game.Notifications;
            float y = SettingsRowHeight;
            if (!notifications.Available)
            {
                RowItem(card, 0, "hud_bell", "Уведомления", "Доступны на Android-устройстве", false);
                RowItem(card, y, "settings:widget", "Виджет", "Доступен на Android-устройстве", true);
                return y + SettingsRowHeight;
            }

            bool enabled = notifications.Enabled;
            bool allowed = notifications.Allowed;
            var master = RowItem(card, 0, "hud_bell", "Напоминания от Лупика", "Про серию, дело дня и награды", false);
            master.name = "ToggleNotifications";
            Switch(master, enabled, value =>
            {
                notificationMessage = "";
                notifications.SetEnabled(value);
            });

            if (enabled && !allowed)
            {
                var permission = RowItem(card, y, "settings:shield", "Разрешить в настройках Android", "Без этого уведомления не придут", true);
                permission.name = "SystemNotificationSettings";
                RowLink(permission, SettingsRowHeight, notifications.OpenSystemSettings);
                y += SettingsRowHeight;
            }

            if (enabled && allowed)
            {
                var test = RowItem(card, y, "hud_check", "Тестовое уведомление", "Проверить, что всё работает", true);
                test.name = "TestNotification";
                RowLink(test, SettingsRowHeight, () =>
                {
                    notificationMessage = notifications.SendTest()
                        ? "Загляни в шторку и нажми на сообщение Лупика."
                        : "Проверь разрешение Android.";
                    RenderPage();
                });
                y += SettingsRowHeight;
            }

            var widget = RowItem(card, y, "settings:widget", "Добавить виджет", "Бюро улыбок на домашнем экране", true);
            widget.name = "PinWidget";
            RowLink(widget, SettingsRowHeight, () =>
            {
                notificationMessage = notifications.RequestPinWidget()
                    ? "Подтверди добавление виджета на домашнем экране."
                    : "Удерживай пустое место на домашнем экране → «Виджеты» → «Бюро улыбок».";
                RenderPage();
            });
            y += SettingsRowHeight;
            return notificationMessage.Length > 0
                ? DrawSettingsParagraph(card, "NotificationMessage", y, notificationMessage) : y;
        }

        private float DrawBackendCard(RectTransform card)
        {
            var backend = game.Backend;
            SettingsIcon(At(card, "ServerIcon", 16, 15, 21, 21), "settings:server", SettingsGreen);
            backendStatusLabel = Write(Slot(card, "BackendStatus", 9, 32, 47, 16),
                backend.Status, 14, true, CatalogInk);
            var input = CreateInput(Slot(card, "BackendAddress", 47, 41, 12, 12),
                backendAddressDraft ?? backend.Address, "http://192.168.1.10:8000", 64, TouchScreenKeyboardType.URL);
            input.onValueChanged.AddListener(value => backendAddressDraft = value);
            kit.Button(Slot(card, "BackendApply", 95, 39, 12, 12), "Применить адрес", () =>
            {
                if (backend.Configure(input.text))
                {
                    backendAddressDraft = null;
                    input.SetTextWithoutNotify(backend.Address);
                    RefreshBackendStatus();
                }
                else
                {
                    ShowNote("Укажи адрес сервера в локальной сети");
                }
            }, false, 14);
            return DrawSettingsParagraph(card, "BackendHint", 139, "Пустой адрес отключает синхронизацию.", 12);
        }

        private void RefreshBackendStatus()
        {
            if (view == ScreenView.Settings && backendStatusLabel != null)
            {
                string status = game.Backend.Status;
                if (backendStatusLabel.text != status)
                {
                    backendStatusLabel.text = status;
                }
            }
        }

        private float DrawLookCard(RectTransform card)
        {
            const float volumeHeight = 56;
            float y = 0;
            var music = RowItem(card, y, "settings:music", "Музыка", "", false);
            music.name = "ToggleMusic";
            Switch(music, SettingsPrefs.Music, value => SettingsPrefs.Music = value);
            y += SettingsRowHeight;
            var sounds = RowItem(card, y, "settings:sound", "Звуки", "", true);
            sounds.name = "ToggleSounds";
            Switch(sounds, SettingsPrefs.Sounds, value => SettingsPrefs.Sounds = value);
            y += SettingsRowHeight;

            DrawAudioVolume(card, y, volumeHeight, "MusicVolume", "Громкость музыки",
                SettingsPrefs.MusicVolume, value => SettingsPrefs.MusicVolume = value);
            y += volumeHeight;
            DrawAudioVolume(card, y, volumeHeight, "EffectsVolume", "Громкость эффектов",
                SettingsPrefs.EffectsVolume, value => SettingsPrefs.EffectsVolume = value);
            y += volumeHeight;

            var haptics = RowItem(card, y, "settings:vibration", "Вибрация", "", true);
            haptics.name = "ToggleVibration";
            Switch(haptics, PuzzleFeedback.Haptics, PuzzleFeedback.SetHaptics);
            y += SettingsRowHeight;

            var motion = RowItem(card, y, "settings:spark", "Сокращённая анимация", "Меньше движения в городе", true);
            motion.name = "ToggleReduceMotion";
            Switch(motion, PlayerPrefs.GetInt(MotionKey, 0) != 0, value =>
            {
                PlayerPrefs.SetInt(MotionKey, value ? 1 : 0);
                PlayerPrefs.Save();
                ApplyMotionSetting();
            });
            y += SettingsRowHeight;

            var size = RowItem(card, y, "settings:text", "Размер текста", "", true, 73f);
            CityUiKit.TopRow((RectTransform)size.Find("Title"), 7, 23, 45, 14);
            var segments = Slot(size, "Sizes", 34, 30, 43, 12);
            string[] names = { "Обычный", "Крупный", "Очень крупный" };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                var cell = CityUiKit.Rect("Size" + i, segments);
                CityUiKit.RowFraction(cell, i / 3f, (i + 1) / 3f, 2);
                bool selected = SettingsPrefs.TextSizeIndex == i;
                var button = kit.Button(cell, names[i], () =>
                {
                    SettingsPrefs.TextSizeIndex = index;
                    CityUiKit.TextScale = SettingsPrefs.TextScale;
                    RenderPage();
                }, selected, 11);
                if (selected) button.targetGraphic.color = SettingsGreen;
            }
            return y + 73f;
        }

        private void DrawAudioVolume(RectTransform card, float y, float height, string id, string title, float value, Action<float> changed)
        {
            var row = RowItem(card, y, "settings:volume", title, "", true, height);
            CityUiKit.TopRow((RectTransform)row.Find("Title"), 4, 23, 45, 14);
            CreateSlider(Slot(row, id, 27, 26, 41, 12), value, changed);
        }

        private float DrawHelpCard(RectTransform card)
        {
            float y = 0;
            for (int i = 0; i < FaqQuestions.Length; i++)
            {
                int index = i;
                bool expanded = openFaq == i;
                var row = RowItem(card, y, null, FaqQuestions[i], "", i > 0);
                row.name = "Faq" + i;
                RowLink(row, SettingsRowHeight, () =>
                {
                    openFaq = expanded ? -1 : index;
                    RenderPage();
                }, expanded);
                y += SettingsRowHeight;
                if (expanded) y = DrawSettingsParagraph(card, "FaqAnswer", y, FaqAnswers[i]);
            }

            var about = RowItem(card, y, null, "О приложении", "", true);
            about.name = "About";
            Write(AtRight(about, "Version", 37, 0, 70, SettingsRowHeight),
                Application.version, 13, false, kit.Muted, TextAlignmentOptions.Right);
            RowLink(about, SettingsRowHeight, () => { showAbout = !showAbout; RenderPage(); }, showAbout);
            y += SettingsRowHeight;
            return showAbout ? DrawSettingsParagraph(card, "AboutDescription", y,
                "«Бюро улыбок» — демонстрационная игра для Hack the Ice. Оплата улыбкой, награды и бонусы эмулируются.") : y;
        }

        private float DrawDataCard(RectTransform card)
        {
            float y = 0f;
            var privacy = RowItem(card, y, "settings:shield", "Конфиденциальность", "Как мы используем данные", false);
            privacy.name = "Privacy";
            RowLink(privacy, SettingsRowHeight, () => { showPrivacy = !showPrivacy; RenderPage(); }, showPrivacy);
            y += SettingsRowHeight;
            if (showPrivacy)
            {
                y = DrawSettingsParagraph(card, "PrivacyDescription", y,
                    "Это демонстрационный проект без обработки реальных банковских и биометрических данных. Данные демовхода, настройки и прогресс хранятся на устройстве. Если настроен демосервер, ему отправляется снимок прогресса под случайным идентификатором.");
            }

            var reset = RowItem(card, y, "settings:reset", "Сбросить прогресс", "Начать игру заново", true, SettingsRowHeight, Danger);
            reset.name = "ResetProgress";
            RowLink(reset, SettingsRowHeight, () => ShowConfirm("Сбросить прогресс?",
                "Прогресс на этом устройстве будет удалён. Вход и настройки сохранятся. Данные на демосервере останутся.", "Сбросить", () => ResetAndReload(false)));
            y += SettingsRowHeight;
            var wipe = RowItem(card, y, "settings:trash", "Удалить мои данные", "Локальный прогресс, настройки и выход", true, SettingsRowHeight, Danger);
            wipe.name = "DeleteLocalData";
            RowLink(wipe, SettingsRowHeight, () => ShowConfirm("Удалить локальные данные?",
                "Прогресс и настройки на этом устройстве будут удалены. Ты выйдешь из аккаунта. Данные на демосервере останутся.", "Удалить", () => ResetAndReload(true)));
            return y + SettingsRowHeight;
        }

        private float DrawSettingsParagraph(RectTransform card, string id, float y, string text, float size = 13)
        {
            var label = Write(Slot(card, id, y, 100, 14, 14), text, size, false, BodyText, TextAlignmentOptions.TopLeft);
            label.enableAutoSizing = false;
            float width = page.rect.width - 2 * (SettingsInset + 14);
            float height = Mathf.Ceil(label.GetPreferredValues(text, width, 0).y) + 2;
            CityUiKit.TopRow((RectTransform)label.transform.parent, y, height, 14, 14);
            return y + height + 10;
        }

        // ------------------------------------------------------------------
        // Сброс данных
        // ------------------------------------------------------------------

        private void ResetAndReload(bool everything)
        {
            if (quests != null) quests.Changed -= Refresh;
            Ulybograd.Core.Services.SaveService.DeleteSave();
            if (everything)
            {
                if (game.Notifications.Enabled) game.Notifications.SetEnabled(false);
                PlayerPrefs.DeleteAll();
            }
            else SettingsPrefs.ClearProgressKeys();
            PlayerPrefs.Save();
            DropUnsavedAttempt();

            // Перезагрузку ведёт отдельный объект: экран при выходе из аккаунта выключается
            var helper = new GameObject("SceneReloader");
            DontDestroyOnLoad(helper);
            helper.AddComponent<SceneReloader>();
            if (everything) logout();
        }

        // ------------------------------------------------------------------
        // Элементы
        // ------------------------------------------------------------------


        private static readonly string[] SettingsIcons =
        {
            "help", "widget", "shield", "server", "music", "sound", "volume",
            "vibration", "spark", "text", "reset", "trash", "logout"
        };

        private static Sprite[] settingsIconSprites;

        private static void SettingsIcon(RectTransform rect, string name, Color tint)
        {
            Sprite sprite;
            if (name.StartsWith("settings:", StringComparison.Ordinal))
            {
                int index = Array.IndexOf(SettingsIcons, name.Substring("settings:".Length));
                if (index < 0) return;
                if (settingsIconSprites == null)
                {
                    var atlas = Resources.Load<Texture2D>("Bureau/SettingsIcons");
                    if (atlas == null) return;
                    int tile = atlas.height;
                    settingsIconSprites = new Sprite[SettingsIcons.Length];
                    for (int i = 0; i < settingsIconSprites.Length; i++)
                    {
                        settingsIconSprites[i] = Sprite.Create(atlas, new Rect(i * tile, 0, tile, tile),
                            new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
                    }
                }
                sprite = settingsIconSprites[index];
            }
            else if (name.StartsWith("art:", StringComparison.Ordinal))
            {
                sprite = CityIcons.Art(name.Substring("art:".Length));
                tint = Color.white;
            }
            else
            {
                sprite = CityIcons.Get(name);
            }

            if (sprite != null) Pic(rect, sprite, tint);
        }

        private RectTransform RowItem(RectTransform card, float y, string icon, string title, string subtitle,
            bool divider, float height = SettingsRowHeight, Color? titleColor = null)
        {
            var row = Slot(card, "Row", y, height, 0, 0);
            if (divider)
                CityUiKit.Image(Slot(row, "Divider", 0, 1, 14, 14), SettingsLine);

            float left = 14f;
            if (icon != null)
            {
                float iconY = height > SettingsRowHeight ? 9 : (height - 23) / 2f;
                SettingsIcon(At(row, "Icon", 14, iconY, 23, 23), icon, titleColor ?? SettingsGreen);
                left = 45f;
            }

            bool hasSubtitle = !string.IsNullOrEmpty(subtitle);
            float right = icon == null ? 37 : 65;
            var titleRect = Slot(row, "Title", hasSubtitle ? 5 : (height - 32) / 2f, hasSubtitle ? 24 : 32, left, right);
            Write(titleRect, title, 15, false, titleColor ?? CatalogInk);
            if (hasSubtitle)
            {
                var subtitleRect = Slot(row, "Subtitle", 27, 19, left, right);
                Write(subtitleRect, subtitle, 11.5f, false, kit.Muted);
            }
            return row;
        }

        private void RowLink(RectTransform row, float height, Action click, bool expanded = false)
        {
            var hit = CityUiKit.Image(row, Color.clear, null, true);
            Tappable(row, hit, click);
            var arrow = AtRight(row, "Chevron", 15, (height - 14) / 2f, 14, 14);
            if (expanded)
            {
                arrow.pivot = new Vector2(.5f, .5f);
                arrow.anchoredPosition += new Vector2(-7, -7);
                arrow.localRotation = Quaternion.Euler(0, 0, -90);
            }
            Pic(arrow, CityIcons.Get("icon_chevron"), CatalogInk);
        }

        private void Switch(RectTransform parent, bool value, Action<bool> changed)
        {
            var rect = AtRight(parent, "Switch", 13, 12, 48, 26);
            var track = kit.Box(rect, Color.white, false, true);
            var knobRect = CityUiKit.Rect("Knob", rect);
            knobRect.anchorMin = knobRect.anchorMax = new Vector2(0, .5f);
            knobRect.sizeDelta = new Vector2(20, 20);
            CityUiKit.Image(knobRect, SettingsCard, CityIcons.Circle);

            void Apply()
            {
                track.color = value ? SettingsGreen : new Color32(193, 203, 184, 255);
                knobRect.anchoredPosition = new Vector2(value ? 35f : 13f, 0);
            }

            Apply();
            Tappable(rect, track, () =>
            {
                value = !value;
                Apply();
                changed(value);
            });
        }

        private Slider CreateSlider(RectTransform rect, float value, Action<float> changed)
        {
            var track = CityUiKit.Rect("Track", rect);
            CityUiKit.Image(rect, Color.clear, raycast: true);
            CityUiKit.Stretch(track, 10, 10, 10, 10);
            kit.Box(track, SettingsLine);
            var fillArea = CityUiKit.Rect("FillArea", rect);
            CityUiKit.Stretch(fillArea, 10, 10, 10, 10);
            var fill = CityUiKit.Rect("Fill", fillArea);
            CityUiKit.Stretch(fill);
            kit.Box(fill, SettingsGreen);
            var handleArea = CityUiKit.Rect("HandleArea", rect);
            CityUiKit.Stretch(handleArea, 10, 0, 10, 0);
            var handle = CityUiKit.Rect("Handle", handleArea);
            handle.anchorMin = new Vector2(0, .15f);
            handle.anchorMax = new Vector2(0, .85f);
            handle.sizeDelta = new Vector2(20, 0);
            var knob = CityUiKit.Image(handle, SettingsGreen, CityIcons.Circle, true);

            var slider = rect.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = knob;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = value;
            slider.onValueChanged.AddListener(v => changed(v));
            return slider;
        }

        private TMP_InputField CreateInput(RectTransform rect, string value, string hint,
            int characterLimit = 16, TouchScreenKeyboardType keyboardType = TouchScreenKeyboardType.Default)
        {
            var background = kit.Box(rect, Color.white, true, true);
            var area = CityUiKit.Rect("TextArea", rect);
            CityUiKit.Stretch(area, 12, 4, 12, 4);
            area.gameObject.AddComponent<RectMask2D>();
            var text = kit.Text(area, value, 16, false, kit.Ink, TextAlignmentOptions.MidlineLeft);
            text.enableAutoSizing = false;
            var placeholder = kit.Text(area, hint, 16, false, kit.Muted, TextAlignmentOptions.MidlineLeft);
            placeholder.enableAutoSizing = false;

            // Поле настраиваем на выключенном объекте, чтобы TMP_InputField подхватил все ссылки
            rect.gameObject.SetActive(false);
            var input = rect.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = area;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.targetGraphic = background;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.characterLimit = characterLimit;
            input.keyboardType = keyboardType;
            input.text = value;
            rect.gameObject.SetActive(true);
            return input;
        }

        // Короткая плашка-подсказка внизу, пропадает сама
        private void ShowNote(string text)
        {
            var old = root.Find("Note");
            if (old != null) Destroy(old.gameObject);
            var note = CityUiKit.Rect("Note", root);
            note.anchorMin = note.anchorMax = new Vector2(.5f, 0);
            note.pivot = new Vector2(.5f, 0);
            note.anchoredPosition = new Vector2(0, 100);
            note.sizeDelta = new Vector2(320, 44);
            kit.Box(note, kit.Ink);
            Write(note, text, 13, true, Color.white);
            note.SetAsLastSibling();
            Destroy(note.gameObject, 2.5f);
        }

        // Окно подтверждения
        private void ShowConfirm(string title, string text, string confirmLabel, Action confirmed)
        {
            if (settingsDialog != null) return;
            var overlay = settingsDialog = CityUiKit.Rect("Dialog", root);
            CityUiKit.Stretch(overlay);
            overlay.SetAsLastSibling();
            CityUiKit.Image(overlay, new Color(0.06f, 0.18f, 0.12f, 0.6f), null, true);

            const float width = 310f;
            float textHeight = TextHeight(text, 14, width - 40);
            float height = 18 + 34 + 8 + textHeight + 18 + 44 + 18;
            var card = CityUiKit.Rect("Card", overlay);
            card.anchorMin = card.anchorMax = new Vector2(.5f, .5f);
            card.sizeDelta = new Vector2(width, height);
            kit.Box(card, SettingsCard, false, true);
            SayAt(card, 20, 18, width - 40, 34, title, 18, true, CatalogInk);
            SayAt(card, 20, 60, width - 40, textHeight, text, 14, false, BodyText);

            float half = (width - 40f - 8f) / 2f;
            var cancel = At(card, "Cancel", 20, height - 18 - 44, half, 44);
            kit.Button(cancel, "Отмена", () => CloseSettingsDialog(), false, 15);
            var ok = At(card, "Ok", 20 + half + 8f, height - 18 - 44, half, 44);
            var button = kit.Button(ok, confirmLabel, () =>
            {
                CloseSettingsDialog();
                confirmed();
            }, true, 15);
            ((Image)button.targetGraphic).color = Danger;
        }

        private bool CloseSettingsDialog()
        {
            if (settingsDialog == null) return false;
            settingsDialog.gameObject.SetActive(false);
            Destroy(settingsDialog.gameObject);
            settingsDialog = null;
            return true;
        }

        // Грубая оценка высоты текста (по числу символов и ширине)
        private static float TextHeight(string text, float size, float width)
        {
            float scaled = size * CityUiKit.TextScale;
            int lines = 0;
            foreach (string part in text.Split('\n'))
                lines += Mathf.Max(1, Mathf.CeilToInt(part.Length * scaled * .52f / width));
            return lines * scaled * 1.35f;
        }
    }
}

namespace DeloUlybki.City
{
    /// <summary>
    /// Удаляет старый GameManager (он держит прогресс в памяти) и перезагружает сцену,
    /// чтобы игра началась с чистого сохранения.
    /// </summary>
    internal sealed class SceneReloader : MonoBehaviour
    {
        private IEnumerator Start()
        {
            var manager = Ulybograd.Core.GameManager.Instance;
            if (manager != null) Destroy(manager.gameObject);
            yield return null;
            yield return null;
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            Destroy(gameObject);
        }
    }
}
