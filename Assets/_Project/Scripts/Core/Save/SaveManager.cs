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
            try
            {
                string temp=path+".new";
                File.WriteAllText(temp,json);
                if(File.Exists(path))
                {
                    try { File.Replace(temp,path,path+".bak"); }
                    catch(System.PlatformNotSupportedException)
                    {
                        File.Copy(path,path+".bak",true);
                        File.Copy(temp,path,true);
                        File.Delete(temp);
                    }
                }
                else File.Move(temp,path);
            }
            catch (System.Exception ex) when (ex is IOException || ex is System.UnauthorizedAccessException)
            {
                // Lack of storage must never strand a completed puzzle.
                Debug.LogWarning("Unable to save progress. "+ex.Message);
            }
        }

        public static bool Exists(string fileName)
        {
            var path=GetPath(fileName);
            return File.Exists(path) || File.Exists(path+".bak") || File.Exists(path+".new");
        }

        public static T Load<T>(string fileName = "save.json") where T : new()
        {
            string path=GetPath(fileName);
            foreach(string candidate in new[]{path,path+".new",path+".bak"})
            {
                if(!File.Exists(candidate)) continue;
                try
                {
                    var json=File.ReadAllText(candidate);
                    if(string.IsNullOrWhiteSpace(json) || !json.TrimEnd().EndsWith("}"))
                        throw new System.ArgumentException("Incomplete save");
                    T data=JsonUtility.FromJson<T>(json);
                    if(data!=null) return data;
                }
                catch(System.ArgumentException ex)
                {
                    Debug.LogWarning("Invalid save preserved at "+candidate+" — "+ex.Message);
                    File.Move(candidate,candidate+".invalid-"+System.Guid.NewGuid().ToString("N"));
                }
                catch(System.Exception ex) when(ex is IOException || ex is System.UnauthorizedAccessException)
                {
                    Debug.LogWarning("Cannot read "+candidate+" — "+ex.Message);
                }
            }
            return new T();
        }

        public static void Delete(string fileName = "save.json")
        {
            string path = GetPath(fileName);
            foreach(var candidate in new[]{path,path+".bak",path+".new"})
                if(File.Exists(candidate)) File.Delete(candidate);
        }

#if UNITY_EDITOR
        private static string batchDirectory;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetDirectory() => batchDirectory=null;
#endif
        public static string GetPath(string fileName)
        {
#if UNITY_EDITOR
            // Batch Play Mode uses the real file and JSON code paths but can
            // never read or overwrite a developer's normal playthrough.
            if (Application.isBatchMode || UnityEditor.SessionState.GetBool("TidyRoom.FlowCheck",false) || batchDirectory!=null)
            {
                if (string.IsNullOrEmpty(batchDirectory))
                {
                    batchDirectory=Path.GetFullPath(Path.Combine("Logs","PolishQA","Saves",System.Guid.NewGuid().ToString("N")));
                    Directory.CreateDirectory(batchDirectory);
                }
                return Path.Combine(batchDirectory,fileName);
            }
#endif
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            // The Windows profile directory was derived from the old product name.
            var old=Path.Combine(Path.GetDirectoryName(Application.persistentDataPath),"Tidy Room");
            if(!File.Exists(Path.Combine(Application.persistentDataPath,"tidy_room_save.json")) &&
                File.Exists(Path.Combine(old,"tidy_room_save.json"))) return Path.Combine(old,fileName);
#endif
            return Path.Combine(Application.persistentDataPath, fileName);
        }
    }
}
