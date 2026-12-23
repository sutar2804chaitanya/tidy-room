using System.IO;
using UnityEngine;

namespace Core.Save
{
    /// <summary>
    /// Reusable offline JSON save/load helper.
    /// Saves safely to Application.persistentDataPath on Android and Windows.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class SaveManager
    {
        public static void Save<T>(T data, string fileName = "save.json")
        {
            string path = GetPath(fileName);
            string json = JsonUtility.ToJson(data);
            try { File.WriteAllText(path, json); }
            catch (System.Exception ex) when (ex is IOException || ex is System.UnauthorizedAccessException)
            {
                // Lack of storage must never strand a completed puzzle.
                Debug.LogWarning("Unable to save progress. "+ex.Message);
            }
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

#if UNITY_EDITOR
        private static string batchDirectory;
#endif
        public static string GetPath(string fileName)
        {
#if UNITY_EDITOR
            // Batch Play Mode uses the real file and JSON code paths but can
            // never read or overwrite a developer's normal playthrough.
            if (Application.isBatchMode)
            {
                if (string.IsNullOrEmpty(batchDirectory))
                {
                    batchDirectory=Path.GetFullPath(Path.Combine("Logs","PolishQA","Saves",System.Guid.NewGuid().ToString("N")));
                    Directory.CreateDirectory(batchDirectory);
                }
                return Path.Combine(batchDirectory,fileName);
            }
#endif
            return Path.Combine(Application.persistentDataPath, fileName);
        }
    }
}
