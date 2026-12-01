using System;
using System.IO;
using UnityEngine;
using Ulybograd.Core.Data;

namespace Ulybograd.Core.Services
{
    // Сервис локального сохранения и загрузки прогресса игрока
    public static class SaveService
    {
        private static string SavePath =>
            Path.Combine(Application.persistentDataPath, "save.json");

        // Сохраняет текущее состояние игрока в json
        public static void Save(PlayerData data)
        {
            try
            {
                // Сериализуем объект PlayerData в json
                string json = JsonUtility.ToJson(data, true);

                File.WriteAllText(SavePath, json);

                Debug.Log("Game saved: " + SavePath);
            }
            catch (Exception e)
            {
                Debug.LogError("Save error: " + e.Message);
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

        public static void DeleteSave()
        {
            if (File.Exists(SavePath))
            {
                File.Delete(SavePath);
                Debug.Log("Save deleted.");
            }
        }
    }
}
