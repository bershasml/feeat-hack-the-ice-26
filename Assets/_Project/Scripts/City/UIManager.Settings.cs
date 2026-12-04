using System;
using System.Collections;
using DeloUlybki.UI.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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

        private static readonly Color Danger = new Color32(0xD6, 0x45, 0x45, 255);

        private bool editName;
        private string nameDraft = "";
        private bool showSmileHow;
        private bool showPrivacy;
        private TMP_Text backendStatusLabel;
        private int openFaq = -1;

        private static readonly string[] FaqQuestions =
        {
            "Как работает оплата улыбкой?",
            "Зачем нужны задания и улики?",
            "Как не потерять серию?"
        };

        private static readonly string[] FaqAnswers =
        {
            "В демоверсии оплаты эмулируются. Игровые награды и тестовые бонусы можно посмотреть в разделе «Бонусы».",
            "За каждое выполненное задание в городе ты получаешь монеты и опыт. Опыт повышает уровень детектива.",
            "Первая демооплата дня пополняет энергию. Для тестовых бонусов нужна серия из трёх дней подряд в первые 14 дней дела."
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
            Say(page, 6, 44, "Настройки", 32, true, kit.Ink);
            var back = AtRight(page, "Back", 20, 12, 100, 36);
            kit.Button(back, "Назад", () => { editName = false; SetView(beforeSettings); }, false, 13);

            float y = 64f;
            y = Section("Аккаунт", y, DrawAccountCard);
            y = Section("Оплата улыбкой", y, DrawSmileCard);
            y = Section("Уведомления Лупика", y, DrawNotifyCard);
            y = Section("Демосервер", y, DrawBackendCard);
            y = Section("Звук и вид", y, DrawLookCard);
            y = Section("Обучение", y, card =>
            {
                var row = RowItem(card, 0, "nav_home", "Пройти обучение заново", "Лупик покажет, где что находится", false);
                row.name = "ReplayTutorial";
                RowLink(row, 56, () => { editName = false; ReplayOnboarding(); });
                var hints = RowItem(card, 56, null, "Подсказки Лупика", "Советы на главной и в зданиях", true);
                Switch(hints, 16, 14, GuideEnabled, value =>
                {
                    PlayerPrefs.SetInt(GuideSkippedKey, value ? 0 : 1);
                    PlayerPrefs.Save();
                    Refresh();
                });
                return 112f;
            });
            y = Section("Помощь", y, DrawHelpCard);
            y = Section("Данные", y, DrawDataCard);

            var logoutRect = Slot(page, "Logout", y, 50);
            kit.Button(logoutRect, "Выйти из аккаунта", LogoutFromSettings, false, 15);
            logoutRect.GetComponentInChildren<TMP_Text>().color = Danger;
            Say(page, y + 60, 20, "Бюро улыбок · версия " + Application.version, 11, false, kit.Muted,
                TextAlignmentOptions.Center);
            return y + 100f;
        }

        private void LogoutFromSettings()
        {
            if (beforeSettings == ScreenView.Building) map.Camera.SetView(returnView);
            DropUnsavedAttempt();
            SetView(ScreenView.Home);
            logout();
        }

        // ------------------------------------------------------------------
        // Секции
        // ------------------------------------------------------------------

        private float Section(string title, float y, Func<RectTransform, float> fill)
        {
            Say(page, y, 24, title, 13, true, kit.Muted);
            var card = Slot(page, "Section", y + 28, 100);
            kit.Box(card, Color.white, true);
            float height = fill(card);
            CityUiKit.TopRow(card, y + 28, height, 20, 20);
            return y + 28 + height + 18;
        }

        private float DrawAccountCard(RectTransform card)
        {
            var avatarRect = At(card, "Avatar", 16, 16, 64, 64);
            Sprite avatar = CityIcons.Art("lupik-profile-avatar");
            if (avatar != null) Pic(avatarRect, avatar, Color.white);
            else Disc(avatarRect, SoftGreen);
            SayAt(card, 92, 20, 220, 26, DisplayName, 20, true, kit.Ink).richText = false;
            string phone = PlayerPrefs.GetString(AuthIdKey, "");
            SayAt(card, 92, 48, 220, 20, string.IsNullOrEmpty(phone) ? "Гость" : phone, 13, false, kit.Muted);

            float y = 96f;
            if (!editName)
            {
                var edit = Slot(card, "EditName", y, 40, 16, 16);
                kit.Button(edit, "Изменить имя", () =>
                {
                    editName = true;
                    nameDraft = DisplayName;
                    RenderPage();
                }, false, 14);
                return y + 40 + 16;
            }

            var field = Slot(card, "NameField", y, 44, 16, 16);
            var input = CreateInput(field, nameDraft, "Как тебя зовут?");
            input.onValueChanged.AddListener(value => nameDraft = value);
            var buttons = Slot(card, "NameButtons", y + 54, 40, 16, 16);
            var cancel = CityUiKit.Rect("Cancel", buttons);
            CityUiKit.RowFraction(cancel, 0, .5f, 4);
            kit.Button(cancel, "Отмена", () => { editName = false; RenderPage(); }, false, 14);
            var save = CityUiKit.Rect("Save", buttons);
            CityUiKit.RowFraction(save, .5f, 1, 4);
            kit.Button(save, "Сохранить", () =>
            {
                string value = (nameDraft ?? "").Trim();
                if (value.Length > 0) SettingsPrefs.PlayerName = value;
                editName = false;
                RenderPage();
            }, true, 14);
            return y + 54 + 40 + 16;
        }

        // Статус и подключение берём из игры (демо-режим: операции банка эмулируются)
        private float DrawSmileCard(RectTransform card)
        {
            bool connected = game.IsSmilePayConnected;
            var statusRow = RowItem(card, 0, "logo_mark", "Оплата улыбкой",
                connected ? "Демо подключено" : "Пока не подключена", false);
            Disc(AtRight(statusRow, "State", 16, 22, 12, 12), connected ? kit.Accent : kit.Muted);

            var how = RowItem(card, 56, null, "Как это работает", "", true);
            RowLink(how, 56, () => { showSmileHow = !showSmileHow; RenderPage(); });

            float height = 112f;
            if (showSmileHow)
            {
                const string steps = "После демоподключения отмечай дни с оплатой улыбкой. Условия тестовых бонусов указаны в разделе «Бонусы».";
                float textHeight = TextHeight(steps, 14, 318);
                Write(Slot(card, "Steps", height + 4, textHeight, 16, 16), steps, 14, false, BodyText);
                height += textHeight + 8;
            }

            if (!connected)
            {
                var connect = Slot(card, "Connect", height + 4, 40, 16, 16);
                kit.Button(connect, "Условия и подключение (демо)", OpenSmilePayOffer, true, 14);
                height += 40 + 16;
            }
            return height;
        }

        // Настоящие уведомления и виджет — через сервис game.Notifications
        private float DrawNotifyCard(RectTransform card)
        {
            var notifications = game.Notifications;
            if (!notifications.Available)
            {
                RowItem(card, 0, null, "Уведомления", "Доступны на Android-устройстве", false);
                return 56f;
            }

            bool enabled = notifications.Enabled;
            bool allowed = notifications.Allowed;
            var master = RowItem(card, 0, null, "Напоминания от Лупика", "Про серию, дело дня и награды", false);
            master.name = "ToggleNotifications";
            Switch(master, 16, 14, enabled, value =>
            {
                notificationMessage = "";
                notifications.SetEnabled(value);
            });
            float y = 56f;

            if (enabled && !allowed)
            {
                var permission = RowItem(card, y, null, "Разрешить в настройках Android", "Без этого уведомления не придут", true);
                permission.name = "SystemNotificationSettings";
                RowLink(permission, 56, notifications.OpenSystemSettings);
                y += 56f;
            }

            if (enabled && allowed)
            {
                var test = RowItem(card, y, null, "Тестовое уведомление", "Проверить, что всё работает", true);
                test.name = "TestNotification";
                RowLink(test, 56, () =>
                {
                    notificationMessage = notifications.SendTest()
                        ? "Загляни в шторку и нажми на сообщение Лупика."
                        : "Проверь разрешение Android.";
                    RenderPage();
                });
                y += 56f;
            }

            var widget = RowItem(card, y, null, "Добавить виджет", "Бюро улыбок на домашнем экране", true);
            widget.name = "PinWidget";
            RowLink(widget, 56, () =>
            {
                notificationMessage = notifications.RequestPinWidget()
                    ? "Подтверди добавление виджета на домашнем экране."
                    : "Удерживай пустое место на домашнем экране → «Виджеты» → «Бюро улыбок».";
                RenderPage();
            });
            y += 56f;

            if (notificationMessage.Length > 0)
            {
                var note = CityUiKit.Rect("Message", card);
                CityUiKit.TopRow(note, y + 4, 36, 16, 16);
                Write(note, notificationMessage, 12, false, kit.Muted);
                y += 44f;
            }
            return y;
        }

        private float DrawBackendCard(RectTransform card)
        {
            var backend = game.Backend;
            backendStatusLabel = Write(Slot(card, "BackendStatus", 12, 24, 16, 16),
                backend.Status, 13, true, kit.Ink);
            var input = CreateInput(Slot(card, "BackendAddress", 42, 44, 16, 16),
                backend.Address, "http://192.168.1.10:8000", 64, TouchScreenKeyboardType.URL);
            kit.Button(Slot(card, "BackendApply", 94, 42, 16, 16), "Применить адрес", () =>
            {
                if (backend.Configure(input.text))
                {
                    input.text = backend.Address;
                    RefreshBackendStatus();
                }
                else
                {
                    ShowNote("Укажи адрес сервера в локальной сети");
                }
            }, false, 14);
            Write(Slot(card, "BackendHint", 144, 38, 16, 16),
                "Пустой адрес отключает синхронизацию.", 11, false, kit.Muted);
            return 182f;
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
            var music = RowItem(card, 0, null, "Музыка", "", false);
            Switch(music, 16, 14, SettingsPrefs.Music, value => SettingsPrefs.Music = value);
            var sounds = RowItem(card, 56, null, "Звуки", "", true);
            Switch(sounds, 16, 14, SettingsPrefs.Sounds, value => SettingsPrefs.Sounds = value);

            DrawAudioVolume(card, 112, "Громкость музыки", SettingsPrefs.MusicVolume,
                value => SettingsPrefs.MusicVolume = value);
            DrawAudioVolume(card, 182, "Громкость эффектов", SettingsPrefs.EffectsVolume, value =>
            {
                SettingsPrefs.EffectsVolume = value;
                BureauAudio.Play(BureauCue.Button);
            });
            var haptics = RowItem(card, 252, null, "Вибрация", "", true);
            Switch(haptics, 16, 14, PuzzleFeedback.Haptics, PuzzleFeedback.SetHaptics);

            var motion = RowItem(card, 308, null, "Сокращённая анимация", "Если укачивает", true);
            Switch(motion, 16, 14, PlayerPrefs.GetInt(MotionKey, 0) != 0, value =>
            {
                PlayerPrefs.SetInt(MotionKey, value ? 1 : 0);
                PlayerPrefs.Save();
                ApplyMotionSetting();
            });

            // Размер текста
            var size = RowItem(card, 364, null, "Размер текста", "", true, 84f);
            CityUiKit.TopRow((RectTransform)size.Find("Title"), 10, 22, 16, 16);
            var segments = Slot(size, "Sizes", 40, 36, 16, 16);
            string[] names = { "Обычный", "Крупный", "Очень крупный" };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                var cell = CityUiKit.Rect("Size" + i, segments);
                CityUiKit.RowFraction(cell, i / 3f, (i + 1) / 3f, 3);
                kit.Button(cell, names[i], () =>
                {
                    SettingsPrefs.TextSizeIndex = index;
                    CityUiKit.TextScale = SettingsPrefs.TextScale;
                    RenderPage();
                }, SettingsPrefs.TextSizeIndex == index, 11);
            }
            return 448f;
        }

        private void DrawAudioVolume(RectTransform card, float y, string title, float value, Action<float> changed)
        {
            var row = RowItem(card, y, null, title, "", true, 70f);
            CityUiKit.TopRow((RectTransform)row.Find("Title"), 8, 22, 16, 16);
            CreateSlider(Slot(row, "Slider", 34, 28, 4, 4), value, changed);
        }

        private float DrawHelpCard(RectTransform card)
        {
            float y = 0f;
            for (int i = 0; i < FaqQuestions.Length; i++)
            {
                int index = i;
                var row = RowItem(card, y, null, FaqQuestions[i], "", i > 0);
                RowLink(row, 56, () => { openFaq = openFaq == index ? -1 : index; RenderPage(); });
                y += 56f;
                if (openFaq == i)
                {
                    float textHeight = TextHeight(FaqAnswers[i], 13, 318);
                    Write(Slot(card, "Answer", y, textHeight, 16, 16), FaqAnswers[i], 13, false, BodyText);
                    y += textHeight + 12f;
                }
            }

            var support = RowItem(card, y, null, "Связаться с поддержкой", "", true);
            RowLink(support, 56, () => ShowNote("Чат поддержки появится в полной версии"));
            y += 56f;
            var about = RowItem(card, y, null, "О приложении", "", true);
            Write(AtRight(about, "Version", 16, 18, 120, 20), Application.version, 13, false, kit.Muted, TextAlignmentOptions.Right);
            return y + 56f;
        }

        private float DrawDataCard(RectTransform card)
        {
            float y = 0f;
            var privacy = RowItem(card, y, null, "Конфиденциальность", "Как мы используем данные", false);
            RowLink(privacy, 56, () => { showPrivacy = !showPrivacy; RenderPage(); });
            y += 56f;
            if (showPrivacy)
            {
                const string text = "Прогресс игры хранится на этом устройстве. При включённом демосервере игровой прогресс также отправляется в локальную сеть под случайным идентификатором.";
                float textHeight = TextHeight(text, 13, 318);
                Write(Slot(card, "Privacy", y, textHeight, 16, 16), text, 13, false, BodyText);
                y += textHeight + 12f;
            }

            var reset = RowItem(card, y, null, "Сбросить прогресс", "Начать игру заново", true, 56f, Danger);
            RowLink(reset, 56, () => ShowConfirm("Сбросить прогресс?",
                "Монеты, опыт, серия и достижения будут удалены. Это нельзя отменить.", "Сбросить", () => ResetAndReload(false)));
            y += 56f;
            var wipe = RowItem(card, y, null, "Удалить мои данные", "Прогресс, настройки и выход из аккаунта", true, 56f, Danger);
            RowLink(wipe, 56, () => ShowConfirm("Удалить все данные?",
                "Прогресс и настройки на этом устройстве будут удалены, ты выйдешь из аккаунта.", "Удалить", () => ResetAndReload(true)));
            return y + 56f;
        }

        // ------------------------------------------------------------------
        // Сброс данных
        // ------------------------------------------------------------------

        private void ResetAndReload(bool everything)
        {
            if (quests != null) quests.Changed -= Refresh;
            Ulybograd.Core.Services.SaveService.DeleteSave();
            if (everything) PlayerPrefs.DeleteAll();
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

        // Строка внутри карточки: значок, название, подпись. Справа место под переключатель/стрелку.
        private RectTransform RowItem(RectTransform card, float y, string icon, string title, string subtitle,
            bool divider, float height = 56f, Color? titleColor = null)
        {
            var row = Slot(card, "Row", y, height, 0, 0);
            if (divider)
            {
                var line = CityUiKit.Rect("Divider", row);
                line.anchorMin = new Vector2(0, 1);
                line.anchorMax = new Vector2(1, 1);
                line.offsetMin = new Vector2(16, -1);
                line.offsetMax = new Vector2(-16, 0);
                CityUiKit.Image(line, kit.Outline);
            }

            float left = 16f;
            if (icon != null)
            {
                IconAt(row, icon, icon == "logo_mark" ? Color.white : kit.Accent, 16, (height - 24) / 2f, 24);
                left = 52f;
            }

            bool hasSubtitle = !string.IsNullOrEmpty(subtitle);
            var titleRect = CityUiKit.Rect("Title", row);
            CityUiKit.TopRow(titleRect, hasSubtitle ? 9 : (height - 22) / 2f, 22, left, 72);
            Write(titleRect, title, 15, true, titleColor ?? kit.Ink);
            if (hasSubtitle)
            {
                var subtitleRect = CityUiKit.Rect("Subtitle", row);
                CityUiKit.TopRow(subtitleRect, 31, 18, left, 72);
                Write(subtitleRect, subtitle, 11, false, kit.Muted);
            }
            return row;
        }

        // Строка-ссылка: вся строка нажимается, справа стрелка
        private void RowLink(RectTransform row, float height, Action click)
        {
            var hit = CityUiKit.Image(row, new Color(1, 1, 1, 0), null, true);
            Tappable(row, hit, click);
            Pic(AtRight(row, "Chevron", 16, (height - 14) / 2f, 14, 14), CityIcons.Get("icon_chevron"), kit.Muted);
        }

        private void Switch(RectTransform parent, float right, float y, bool value, Action<bool> changed)
        {
            var rect = AtRight(parent, "Switch", right, y, 48, 28);
            var track = kit.Box(rect, value ? kit.Accent : new Color32(0xCF, 0xD6, 0xD2, 255), false, true);
            var knobRect = CityUiKit.Rect("Knob", rect);
            knobRect.anchorMin = knobRect.anchorMax = new Vector2(0, .5f);
            knobRect.sizeDelta = new Vector2(22, 22);
            CityUiKit.Image(knobRect, Color.white, CityIcons.Circle);

            void Apply()
            {
                track.color = value ? kit.Accent : new Color32(0xCF, 0xD6, 0xD2, 255);
                knobRect.anchoredPosition = new Vector2(value ? 35f : 13f, 0);
            }

            Apply();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = track;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() =>
            {
                value = !value;
                Apply();
                changed(value);
            });
        }

        private Slider CreateSlider(RectTransform rect, float value, Action<float> changed)
        {
            var track = CityUiKit.Rect("Track", rect);
            CityUiKit.Stretch(track, 12, 10, 12, 10);
            kit.Box(track, new Color32(0xE8, 0xF3, 0xEC, 255));
            var fillArea = CityUiKit.Rect("FillArea", rect);
            CityUiKit.Stretch(fillArea, 12, 10, 12, 10);
            var fill = CityUiKit.Rect("Fill", fillArea);
            CityUiKit.Stretch(fill);
            kit.Box(fill, kit.Accent);
            var handleArea = CityUiKit.Rect("HandleArea", rect);
            CityUiKit.Stretch(handleArea, 12, 0, 12, 0);
            var handle = CityUiKit.Rect("Handle", handleArea);
            handle.sizeDelta = new Vector2(26, 26);
            var knob = CityUiKit.Image(handle, kit.Accent, CityIcons.Circle, true);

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
            var overlay = CityUiKit.Rect("Dialog", root);
            CityUiKit.Stretch(overlay);
            overlay.SetAsLastSibling();
            CityUiKit.Image(overlay, new Color(0.06f, 0.18f, 0.12f, 0.6f), null, true);

            const float width = 310f;
            float textHeight = TextHeight(text, 14, width - 40);
            float height = 18 + 26 + 8 + textHeight + 18 + 44 + 18;
            var card = CityUiKit.Rect("Card", overlay);
            card.anchorMin = card.anchorMax = new Vector2(.5f, .5f);
            card.sizeDelta = new Vector2(width, height);
            kit.Box(card, Color.white, false, true);
            SayAt(card, 20, 18, width - 40, 26, title, 19, true, kit.Ink);
            SayAt(card, 20, 52, width - 40, textHeight, text, 14, false, BodyText);

            float half = (width - 40f - 8f) / 2f;
            var cancel = At(card, "Cancel", 20, height - 18 - 44, half, 44);
            kit.Button(cancel, "Отмена", () => Destroy(overlay.gameObject), false, 15);
            var ok = At(card, "Ok", 20 + half + 8f, height - 18 - 44, half, 44);
            var button = kit.Button(ok, confirmLabel, () =>
            {
                Destroy(overlay.gameObject);
                confirmed();
            }, true, 15);
            ((Image)button.targetGraphic).color = Danger;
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
