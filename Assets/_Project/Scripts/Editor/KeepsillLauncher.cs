#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;
using UnityEngine;

namespace TidyRoom.Editor
{
    // This Unity version still emits a stock mdpi fallback on API 26+.
    // Keep that resource consistent for installers and apply a safe inset
    // to the adaptive symbol, including its monochrome silhouette.
    public sealed class KeepsillLauncher : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 100;
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string res=Path.GetFullPath(Path.Combine(path,"../launcher/src/main/res"));
            var fallback=Path.Combine(res,"mipmap-mdpi/app_icon.png");
            var adaptive=Path.Combine(res,"mipmap-anydpi-v26/app_icon.xml");
            if(File.Exists(fallback))
                File.Copy(Path.Combine(Application.dataPath,"_Project/Resources/Tidy/Keepsill.png"),fallback,true);
            if(!File.Exists(adaptive)) return;
            string xml=File.ReadAllText(adaptive);
            foreach(string tag in new[]{"foreground","monochrome"})
            {
                string drawable="android:drawable=\"@mipmap/ic_launcher_foreground\"";
                xml=xml.Replace("<"+tag+" "+drawable+" />","<"+tag+"><inset android:inset=\"10%\" "+drawable+" /></"+tag+">");
            }
            File.WriteAllText(adaptive,xml);
        }
    }
}
#endif
