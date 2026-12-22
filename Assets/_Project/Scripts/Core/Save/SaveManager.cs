using System.IO;
using UnityEngine;

namespace Core.Save
{
    /// <summary>
    /// Reusable offline JSON save/load helper.
    /// Saves safely to Application.persistentDataPath on Android and Windows.
    /// </summary>
    public static class SaveManager
    {
        public static void Save<T>(T data, string fileName = "save.json")
        {
            string path = GetPath(fileName);
            string json = JsonUtility.ToJson(data, prettyPrint: true);
            File.WriteAllText(path, json);
            Debug.Log($"[SaveManager] Saved to {path}");
        }

        public static T Load<T>(string fileName = "save.json") where T : new()
        {
            string path = GetPath(fileName);
            if (!File.Exists(path))
            {
                return new T();
            }

            string json = File.ReadAllText(path);
            T data = JsonUtility.FromJson<T>(json);
            return data != null ? data : new T();
        }

        public static void Delete(string fileName = "save.json")
        {
            string path = GetPath(fileName);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        private static string GetPath(string fileName)
        {
            return Path.Combine(Application.persistentDataPath, fileName);
        }
    }
}
