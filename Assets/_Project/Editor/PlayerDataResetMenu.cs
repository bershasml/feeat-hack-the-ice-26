using System;
using DeloUlybki.City;
using DeloUlybki.UI.Screens;
using UnityEditor;
using UnityEngine;
using Ulybograd.Core.Services;

namespace DeloUlybki.Editor
{
    public static class PlayerDataResetMenu
    {
        private const string TutorialMenu = "Tools/Buro Ulybok/Reset Tutorial";
        private const string AllDataMenu = "Tools/Buro Ulybok/Reset All Player Data";

        [MenuItem(TutorialMenu, false, 10)]
        private static void ResetTutorialMenu()
        {
            if (ResetTutorial())
            {
                Debug.Log("Обучение сброшено. Откройте App и запустите Play Mode.");
            }
            else
            {
                EditorUtility.DisplayDialog("Обучение не сброшено", "Проверьте ошибки сохранения в Console.", "ОК");
            }
        }

        [MenuItem(AllDataMenu, false, 21)]
        private static void ResetAllPlayerDataMenu()
        {
            if (!EditorUtility.DisplayDialog("Сбросить данные игрока?",
                "Локальное сохранение и PlayerPrefs этой игры в Unity Editor будут удалены. Действие необратимо.",
                "Сбросить", "Отмена"))
            {
                return;
            }

            try
            {
                ResetAllPlayerData();
                Debug.Log("Данные игрока сброшены. Откройте App и запустите Play Mode.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("Сброс не завершён", "Проверьте ошибки в Console.", "ОК");
            }
        }

        [MenuItem(TutorialMenu, true)]
        [MenuItem(AllDataMenu, true)]
        private static bool CanReset() => !EditorApplication.isPlayingOrWillChangePlaymode;

        internal static bool ResetTutorial()
        {
            if (!SaveService.TryResetTutorial())
            {
                return false;
            }

            PlayerPrefs.DeleteKey(OnboardingScreenController.DoneKey);
            PlayerPrefs.DeleteKey(UIManager.GuideSkippedKey);
            PlayerPrefs.SetInt(UIManager.TutorialReplayKey, 1);
            PlayerPrefs.Save();
            return true;
        }

        internal static void ResetAllPlayerData()
        {
            SaveService.DeleteSave();
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
        }
    }
}
