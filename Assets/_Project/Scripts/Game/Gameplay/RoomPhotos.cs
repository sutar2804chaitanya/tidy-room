using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TidyRoom.Gameplay
{
    public static class RoomPhotos
    {
        static readonly Dictionary<string,byte[]> testPhotos=new Dictionary<string,byte[]>();
        static string PathFor(int number,bool after) =>
            Path.Combine(Application.persistentDataPath,$"room-{number}-{(after?"after":"before")}.jpg");

        public static byte[] Capture()
        {
            var cam=Camera.main;
            var old=RenderTexture.active;
            var previous=cam.targetTexture;
            var target=RenderTexture.GetTemporary(360,480,24);
            var photo=new Texture2D(360,480,TextureFormat.RGB24,false);
            float size=cam.orthographicSize;
            var position=cam.transform.position;
            try
            {
                cam.transform.position=new Vector3(0,0,position.z);
                cam.targetTexture=target;
                cam.aspect=.75f;
                cam.orthographicSize=3.1f/.75f;
                cam.Render();
                RenderTexture.active=target;
                photo.ReadPixels(new Rect(0,0,360,480),0,0);
                photo.Apply();
                return photo.EncodeToJPG(88);
            }
            finally
            {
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
            if(Application.isBatchMode)
            {
                testPhotos[PathFor(number,false)]=before;
                testPhotos[PathFor(number,true)]=after;
                return;
            }
            try
            {
                File.WriteAllBytes(PathFor(number,false),before);
                File.WriteAllBytes(PathFor(number,true),after);
            }
            catch(IOException ex) { Debug.LogWarning(ex.Message); }
        }

        public static Texture2D Read(int number,bool after)
        {
            string path=PathFor(number,after);
            byte[] bytes;
            if(Application.isBatchMode) testPhotos.TryGetValue(path,out bytes);
            else bytes=File.Exists(path)?File.ReadAllBytes(path):null;
            if(bytes==null) return null;
            var tex=new Texture2D(2,2);
            if(tex.LoadImage(bytes)) return tex;
            Object.Destroy(tex);
            return null;
        }
    }
}
