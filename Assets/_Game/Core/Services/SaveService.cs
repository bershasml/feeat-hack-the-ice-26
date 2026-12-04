using System;
using System.IO;
using UnityEngine;
using Ulybograd.Core.Data;

namespace Ulybograd.Core.Services
{
    // Сервис локального сохранения и загрузки прогресса игрока
    public static class SaveService
    {
        private static readonly object SaveGate = new object();
        internal static long Revision { get; private set; }

        private static string SavePath =>
            Path.Combine(Application.persistentDataPath, "save.json");

        // Сохраняет текущее состояние игрока в json
        public static void Save(PlayerData data) => TrySave(data);

        internal static bool TryPersist(PlayerData data, Action<PlayerData> save)
        {
            if (save == null)
            {
                return TrySave(data);
            }

            save(data);
            return true;
        }

        public static bool TrySave(PlayerData data)
        {
            lock (SaveGate)
            {
                string pending = SavePath + ".tmp";
                try
                {
                    string json = JsonUtility.ToJson(data, true);
                    File.WriteAllText(pending, json);
                    if (File.Exists(SavePath))
                        File.Replace(pending, SavePath, null);
                    else
                        File.Move(pending, SavePath);
                    Revision++;
                    return true;
                }
                catch (Exception e)
                {
                    Debug.LogError("Save error: " + e.Message);
                    return false;
                }
            }
        }

        // Загружает сохранённые данные игрока
        public static PlayerData Load()
        {
            if (!File.Exists(SavePath))
            {
                Debug.Log("No save found. Creating new player.");

                // Первый запуск игры, создаём начальные данные
                return new PlayerData();
            }

            try
            {
                // Читаем содержимое файла в строку
                string json = File.ReadAllText(SavePath);

                // Десериализуем JSON обратно в объект PlayerData
                PlayerData data = new PlayerData();
                JsonUtility.FromJsonOverwrite(json, data);

                Debug.Log("Game loaded.");

                // Возвращаем загруженные данные
                return data ?? new PlayerData();
            }
            catch (Exception e)
            {
                // Если сохранение повреждено или недоступно, создаем новые данные
                Debug.LogError("Load error: " + e.Message);

                return new PlayerData();
            }
        }

#if UNITY_EDITOR
        public static bool TryResetTutorial()
        {
            lock (SaveGate)
            {
                if (!File.Exists(SavePath))
                {
                    return true;
                }

                try
                {
                    var data = new PlayerData();
                    JsonUtility.FromJsonOverwrite(File.ReadAllText(SavePath), data);
                    if (!data.onboardingSeen)
                    {
                        return true;
                    }

                    data.onboardingSeen = false;
                    return TrySave(data);
                }
                catch (Exception exception)
                {
                    Debug.LogError("Не удалось сбросить обучение: " + exception.Message);
                    return false;
                }
            }
        }
#endif

        public static void DeleteSave()
        {
            lock (SaveGate)
            {
                File.Delete(SavePath);
                File.Delete(SavePath + ".tmp");
                BackendService.ForgetProfile();
                Debug.Log("Save deleted.");
            }
        }
    }
}
