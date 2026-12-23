using Core.Save;
using System.IO;
using UnityEngine;

namespace TidyRoom.Gameplay
{
    public static class RoomPhotos
    {
        const int Resolution=840;
        static string PathFor(int number,bool after) =>
            SaveManager.GetPath($"room-{number}-{(after?"after":"before")}.jpg");

        public static byte[] Capture()
        {
            var cam=Camera.main;
            var old=RenderTexture.active;
            int layers=cam.cullingMask;
            var previous=cam.targetTexture;
            var target=RenderTexture.GetTemporary(Resolution,Resolution,24);
            var photo=new Texture2D(Resolution,Resolution,TextureFormat.RGB24,false);
            float size=cam.orthographicSize;
            var position=cam.transform.position;
            try
            {
                // Ignore temporary guidance and particles in saved photographs.
                cam.cullingMask=layers & ~Physics.IgnoreRaycastLayer;
                cam.transform.position=new Vector3(0,0,position.z);
                cam.targetTexture=target;
                cam.aspect=1;
                cam.orthographicSize=3.1f;
                cam.Render();
                RenderTexture.active=target;
                photo.ReadPixels(new Rect(0,0,Resolution,Resolution),0,0);
                return photo.EncodeToJPG(90);
            }
            finally
            {
                cam.cullingMask=layers;
                cam.targetTexture=previous;
                cam.ResetAspect();
                cam.orthographicSize=size;
                cam.transform.position=position;
                RenderTexture.active=old;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(photo);
            }
        }

        public static void Save(int number,byte[] before)
        {
            byte[] after=Capture();
            try
            {
                File.WriteAllBytes(PathFor(number,false),before);
                File.WriteAllBytes(PathFor(number,true),after);
            }
            catch(System.Exception ex) when (ex is IOException || ex is System.UnauthorizedAccessException)
            { Debug.LogWarning(ex.Message); }
        }

        public static void UpdateAfter(int number)
        {
            string path=PathFor(number,true);
            byte[] photo=Capture();
            File.WriteAllBytes(path,photo);
        }

        // Called only from the player's second, explicit reset confirmation.
        public static void Clear(int count)
        {
            for(int number=1;number<=count;number++)
            {
                try
                {
                    File.Delete(PathFor(number,false));
                    File.Delete(PathFor(number,true));
                }
                catch(System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException)
                {
                    Debug.LogWarning("Unable to remove room photo. "+e.Message);
                }
            }
        }

        public static Texture2D Read(int number,bool after)
        {
            string path=PathFor(number,after);
            byte[] bytes;
            try { bytes=File.Exists(path)?File.ReadAllBytes(path):null; }
            catch (System.Exception ex) when (ex is IOException || ex is System.UnauthorizedAccessException)
            {
                Debug.LogWarning(ex.Message);
                return null;
            }
            if(bytes==null) return null;
            var tex=new Texture2D(2,2,TextureFormat.RGB24,false);
            if(tex.LoadImage(bytes,true)) return tex;
            Object.Destroy(tex);
            return null;
        }
    }
}
