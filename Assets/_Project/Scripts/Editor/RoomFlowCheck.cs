using System;
using System.Linq;
using System.Reflection;
using Core.DragDrop;
using TidyRoom.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;

namespace TidyRoom.Editor
{
    // Run with -batchmode -executeMethod TidyRoom.Editor.RoomFlowCheck.Run (without -quit).
    // The Editor harness intentionally retains its test phase across a Play Mode restart.
    [InitializeOnLoad, Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class RoomFlowCheck
    {
        const string Key = "TidyRoom.FlowCheck";
        static int room = 1;
        static bool CollectionOnly => SessionState.GetBool(Key+".Collection",false);
        static float started, firstPulse;
        static bool sawBounce,sawPulse;
        static int journalFrames;
        public static void CheckCollection()
        {
            SessionState.SetBool(Key+".Collection",true);
            Run();
        }
        static bool waitingForLoss, menuTested, waitingForWin;
        static int coins, alternateDrops, scrubs, trayChecks;
        static bool restartedRoom;
        static string dailyRoom;
        static System.Collections.IEnumerator visitChecks;
        static double deadline, resultsReady;
        static LevelManager previous;

        static RoomFlowCheck()
        {
            if (SessionState.GetBool(Key, false)) Subscribe();
            if(!Application.isBatchMode) EditorApplication.playModeStateChanged+=state=>{
                if(state!=PlayModeStateChange.EnteredEditMode) return;
                string scene=SessionState.GetString(Key+".Previous","");
                SessionState.EraseString(Key+".Previous");
                SessionState.EraseBool(Key);
                EditorApplication.update-=Tick;
                if(System.IO.File.Exists(scene)) EditorSceneManager.OpenScene(scene);
            };
        }

        static void Subscribe()
        {
            deadline = EditorApplication.timeSinceStartup + 420;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        public static void RebuildAndRun()
        {
            TidyRoomSceneBuilder.SetupCompleteProject();
            ExportIcon();
            Run();
        }

        static void ExportIcon()
        {
            System.IO.Directory.CreateDirectory("Store");
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Resources/Tidy/Keepsill.png");
            var previous=RenderTexture.active;
            var target=RenderTexture.GetTemporary(512,512);
            Graphics.Blit(icon,target);
            RenderTexture.active=target;
            var png=new Texture2D(512,512,TextureFormat.RGBA32,false);
            png.ReadPixels(new Rect(0,0,512,512),0,0);
            png.Apply();
            System.IO.File.WriteAllBytes("Store/Icon.png",png.EncodeToPNG());
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(png);
        }

        static void CapturePortrait(int height, string screen = null, int width = 1080, Rect? cutout = null)
        {
            var camera = Camera.main;
            var canvas = (GameObject.Find("GameplayCanvas") ?? GameObject.Find("MainMenuCanvas")).GetComponent<Canvas>();
            var target = RenderTexture.GetTemporary(width,height,24);
            var layout = camera.GetComponent<Core.CameraTools.CameraController2D>();
            var safe = canvas.GetComponentInChildren<Core.UI.SafeAreaFitter>();
            var inset = cutout ?? new Rect(0,0,width,height);
            var old = RenderTexture.active;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            float size = camera.orthographicSize;
            float scale = canvas.scaleFactor;
            try
            {
                camera.targetTexture = target;
                camera.aspect = (float)width / height;
                if(layout) layout.ApplyLayout(width,height,inset);
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1;
                safe.ApplyLayout(width,height,inset);
                Canvas.ForceUpdateCanvases();
                camera.Render();
                CheckText(canvas.transform,screen ?? $"Room{room:00}");
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                if(layout)
                {
                    var bg = GameObject.Find("RoomBackground_Messy").GetComponent<SpriteRenderer>();
                    var min = camera.ViewportToWorldPoint(new Vector3(0,0,10));
                    var max = camera.ViewportToWorldPoint(new Vector3(1,1,10));
                    Require(bg.bounds.min.x<=min.x && bg.bounds.min.y<=min.y &&
                            bg.bounds.max.x>=max.x && bg.bounds.max.y>=max.y, "Uncovered room edge");
                    bool checkTouch=screen==null || screen=="Small" || screen=="Tall" || screen=="Safe" ||
                        screen=="Tablet" || screen=="Timed";
                    if (checkTouch) Physics2D.SyncTransforms();
                    foreach (var item in Object.FindObjectsByType<DraggableItem2D>())
                    {
                        if (item.IsPlaced)
                        {
                            if(screen!=null && screen.StartsWith("After") && item.Placement.support!=null)
                            {
                                var bounds=PlacementGeometry.Visible(item.GetComponent<SpriteRenderer>());
                                Vector2 lo=camera.WorldToScreenPoint(bounds.min);
                                Vector2 hi=camera.WorldToScreenPoint(bounds.max);
                                Require(inset.Contains(lo) && inset.Contains(hi) &&
                                    Mathf.Abs((hi.x-lo.x)/(hi.y-lo.y)-bounds.width/bounds.height)<.001f,
                                    $"Clipped or distorted {item.itemId} on {width}x{height}");
                            }
                            continue;
                        }
                        Vector2 point = camera.WorldToScreenPoint(item.transform.position);
                        Require(inset.Contains(point) && point.y > inset.yMin + 220*canvas.scaleFactor,
                            "Tray outside safe area or behind controls");
                        if (checkTouch)
                        {
                            Vector2 side=camera.WorldToScreenPoint(item.transform.position+Vector3.right*.30f);
                            Vector2 left=point*2-side;
                            Require(inset.Contains(side) && inset.Contains(left) && item.CanGrabAt(point) &&
                                item.CanGrabAt(side) && item.CanGrabAt(left),
                                $"Missed {item.itemId} tray collider on {width}x{height}");
                            trayChecks++;
                        }
                    }
                }
                System.IO.Directory.CreateDirectory("Logs/PolishQA");
                if (screen==null) screen = $"Room{room:00}";
                System.IO.File.WriteAllBytes($"Logs/PolishQA/{screen}-{height}.png", texture.EncodeToPNG());
            }
            finally
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.scaleFactor = scale;
                camera.targetTexture = null;
                camera.ResetAspect();
                camera.orthographicSize = size;
                if(layout) layout.ResetCamera();
                safe.ApplyLayout(Screen.width,Screen.height,Screen.safeArea);
                Canvas.ForceUpdateCanvases();
                RenderTexture.active = old;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(texture);
            }
        }

        static System.Collections.IEnumerator socialTest;
        public static void CheckSocial()
        {
            SessionState.SetBool(Key+".Social",true);
            Run();
        }

        static System.Collections.IEnumerator CheckBoard()
        {
            var pm=ProgressionManager.Instance;
            var start=pm.Data.coins;
            CapturePortrait(1920,"SocialHome");
            CapturePortrait(2400,"TallHome");
            Click("ProfileTab");
            Click("Avatar2");
            pm.LoadProgress();
            Require(pm.Data.avatarIndex==2,"Avatar did not persist");
            CapturePortrait(1920,"Profile");
            Click("HomeTab");
            Click("ContinueRoom");
            Require(GameObject.Find("StartRoom"),"Current room intro missing");
            Click("BackToRooms");
            Click("LevelBackBtn");
            Click("PlayButton");
            Require(GameObject.Find("LevelBtn_1"),"Play did not open My Rooms");
            Click("LevelBackBtn");
            Click("FriendsTab");
            CapturePortrait(1920,"Join");
            Click("SyncBoard");
            while(!GameObject.Find("SyncBoard").GetComponent<Button>().interactable) yield return null;
            Require(GameObject.Find("AddFriend").GetComponent<Button>().interactable,"Failed to join");
            for(int i=0;i<2;i++)
            {
                GameObject.Find("FriendCode").GetComponent<TMPro.TMP_InputField>().text=Environment.GetEnvironmentVariable("TIDY_TEST_CODE");
                Click("AddFriend");
                while(!GameObject.Find("SyncBoard").GetComponent<Button>().interactable) yield return null;
                Require(pm.Data.coins==start+25,"Invite payout");
            }
            Require(GameObject.Find("Leaderboard").GetComponentsInChildren<TMPro.TMP_Text>()
                .Any(t=>t.text.Contains("1 day together")),"Missing shared streak");
            CapturePortrait(1920,"FriendsBoard");
            Click("RanksButton");
            CapturePortrait(1920,"WorldBoard");
            Require(GameObject.Find("Leaderboard").GetComponentsInChildren<TMPro.TMP_Text>()
                .Any(t=>t.text.Contains("Rank 3")),"Expected world rank 3");
            Click("FriendsTab");
            Require(GameObject.Find("Leaderboard").GetComponentsInChildren<TMPro.TMP_Text>()
                .Any(t=>t.text.Contains("Rank 2")),"Expected friends rank 2");
            Click("HomeTab");
            Require(!GameObject.Find("Leaderboard"),"Home did not close rankings");
            Debug.Log("[FlowCheck] PASS five destinations, direct room intro, collection and saved avatar");
            pm.LoadProgress();
            Require(pm.Data.inviteCoinsReceived==25 && pm.Data.coins==start+25,"Invite persistence");
            Debug.Log("[FlowCheck] PASS social join, friend code, duplicate, saved coins and separate world and friend ranks");
        }

        public static void SyncAndTest()
        {
            TidyRoomLevelGenerator.SyncFurniture();
            Run();
        }

        [MenuItem("Tidy Room/Placement/Fill all 24 rooms and capture (Play Mode)")]
        static void FillRooms()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetString(Key+".Previous",UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
            room=1;
            menuTested=waitingForLoss=waitingForWin=restartedRoom=false;
            liveCheck=null;
            visitChecks=settling=null;
            Run();
        }

        public static void Run()
        {

            if(Application.isBatchMode)
            {
                ExportIcon();
                Require(Resources.Load<Sprite>("Tidy/star_badge").name=="star_badge" &&
                    Resources.Load<Sprite>("Tidy/coin_house").name=="coin_house","Currency artwork");
            }
            Require(TidyRoomLevelValidator.ValidateAllLevels(),"Existing scene or room validation failed");
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/00_MainMenu.unity");
            SessionState.SetBool(Key, true);
            Subscribe();
            EditorApplication.EnterPlaymode();
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        static void DrawCanvas(Canvas canvas)
        {
            var cam=Camera.main;
            var restore=cam.targetTexture;
            var target=RenderTexture.GetTemporary(Screen.width,Screen.height,24);
            var mode=canvas.renderMode;
            var oldCamera=canvas.worldCamera;
            var distance=canvas.planeDistance;
            try
            {
                cam.targetTexture=target;
                canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=cam;
                canvas.planeDistance=1;
                Canvas.ForceUpdateCanvases();
                cam.Render();
            }
            finally
            {
                cam.targetTexture=restore;
                canvas.renderMode=mode;
                canvas.worldCamera=oldCamera;
                canvas.planeDistance=distance;
                Canvas.ForceUpdateCanvases();
                RenderTexture.ReleaseTemporary(target);
            }
        }

        static int textChecks;
        static readonly System.Collections.Generic.HashSet<string> overflow = new();

        static void CheckText(Transform panel, string screen)
        {
            foreach(var label in panel.GetComponentsInChildren<TMPro.TMP_Text>())
            {
                if(!label.isActiveAndEnabled || string.IsNullOrWhiteSpace(label.text) || label.color.a<.05f) continue;
                label.ForceMeshUpdate();
                var box=label.rectTransform.rect;
                var size=label.textBounds.size;
                textChecks++;
                if(label.isTextOverflowing || label.isTextTruncated || size.x>box.width+4 || size.y>box.height+4)
                {
                    string key=label.name+" "+label.text.Replace("\n"," ");
                    if (overflow.Add(key))
                        Debug.Log($"[LayoutCheck] {screen} {key} ink {size.x:F1}x{size.y:F1} box {box.width:F1}x{box.height:F1}");
                }
            }
        }

        static int pointerClicks;
        static void CheckFriends(bool complete)
        {
            Click("ProfileTab");
            Click("FriendsButton");
            var panel=GameObject.Find("FriendsPanel");
            var names=new System.Collections.Generic.HashSet<string>();
            for(int i=0;i<8;i++)
            {
                var labels=panel.GetComponentsInChildren<TMPro.TMP_Text>().Select(t=>t.text).ToArray();
                Require(labels.Contains(complete?"Best friends    3/3 notes":"New faces    0/3 notes"),"Friend rank");
                Require(labels.Count(s=>s.StartsWith("Finish room "))==(complete?0:3),"Note visibility");
                names.Add(labels.Single(s=>new[]{"Maya","Chef Leo","Nora","Sam","Timmy","Alex","Elena","Grandpa Gus"}.Contains(s)));
                if(i==0 || complete) CapturePortrait(1920,complete?"Friend"+i:"LockedFriends");
                Click("NextFriend");
            }
            Require(names.Count==8,"Missing friend");
            Click("PrevFriend");
            Click("FriendsBack");
            Debug.Log("[FlowCheck] PASS eight friends, 24 "+(complete?"earned":"locked")+" notes");
        }

        static void Click(string name)
        {
            var target=GameObject.Find(name);
            Require(target,"Missing control "+name);
            var control=target.GetComponent<Selectable>();
            Require(control && control.IsInteractable(),"Disabled control "+name);
            Canvas.ForceUpdateCanvases();
            var rect=(RectTransform)target.transform;
            var canvas=target.GetComponentInParent<Canvas>();
            // Multiple steps can run in the same Editor tick. Overlay graphics
            // do not have a raycast depth until Unity has actually drawn them.
            var graphic=control.targetGraphic;
            if (graphic && graphic.depth<0) DrawCanvas(canvas);
            var point=RectTransformUtility.WorldToScreenPoint(
                canvas.renderMode==RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,rect.TransformPoint(rect.rect.center));
            var system=EventSystem.current;
            var pointer=new PointerEventData(system){position=point,button=PointerEventData.InputButton.Left};
            var hits=new System.Collections.Generic.List<RaycastResult>();
            system.RaycastAll(pointer,hits);
            var receiver=hits.Count==0 ? null : ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
            Require(receiver==target,$"Blocked control {name} at {point} in {Screen.width}x{Screen.height}. Hit "+
                string.Join(",",hits.Select(h=>h.gameObject.name))+
                $" (depth {graphic.depth}, raycast {graphic.raycastTarget}, culled {graphic.canvasRenderer.cull})");
            ExecuteEvents.Execute(target,pointer,ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(target,pointer,ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(target,pointer,ExecuteEvents.pointerClickHandler);
            pointerClicks++;
        }

        static void VerifyAtlas()
        {
            var atlas=AssetDatabase.LoadAssetAtPath<UnityEngine.U2D.SpriteAtlas>(RoomItemAtlas.AtlasPath);
            Require(EditorSettings.spritePackerMode==SpritePackerMode.SpriteAtlasV2 && atlas,
                "Item sprite atlas disabled or unavailable");
            var items=AssetDatabase.FindAssets("t:Sprite",new[]{"Assets/_Project/Art/Items"})
                .Select(id=>AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(id)))
                .Where(s=>s).ToList();
            var textures=Enumerable.Range(1,24)
                .Select(n=>AssetDatabase.LoadAssetAtPath<TidyRoom.Data.LevelData>($"Assets/_Project/ScriptableObjects/Levels/Level_{n:00}.asset"))
                .SelectMany(l=>new[]{l.backgroundMessy.texture,l.backgroundClean.texture})
                .Distinct().ToList();
            Debug.Log($"[ArtCheck] Editor {EditorUserBuildSettings.activeBuildTarget} room textures "+
                string.Join(", ",textures.GroupBy(t=>t.format).Select(g=>$"{g.Count()} {g.Key}"))+
                $" ({textures.Sum(t=>UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t))/1048576f:0.0} MiB)");
            var importFormats=textures.Select(t=>
            {
                var ti=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t));
                ti.ReadTextureImportInstructions(BuildTarget.Android,out var format,out _,out _);
                return format;
            }).GroupBy(f=>f).ToList();
            Debug.Log("[ArtCheck] Android room import instructions "+string.Join(", ",importFormats.Select(g=>$"{g.Count()} {g.Key}")));
            Require(importFormats.All(g=>g.Key==TextureFormat.ETC2_RGB || g.Key==TextureFormat.ETC_RGB4),
                "Uncompressed Android room import");
            var painting=textures.First(t=>t.name.Contains("_polish"));
            var paintImporter=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(painting));
            Debug.Log($"[ArtCheck] Painting {painting.width}x{painting.height}, Android {paintImporter.GetPlatformTextureSettings("Android").format}, atlas in editor {items.First().texture.format}, desktop ETC2 supported {SystemInfo.SupportsTextureFormat(TextureFormat.ETC2_RGB)}");
            var goods=Resources.Load<Texture2D>("Tidy/RoomGoods");
            Debug.Log($"[ArtCheck] Goods {goods.width}x{goods.height} {goods.format}");
            Require(textures.Count==25 && textures.All(t=>!t.isReadable && t.mipmapCount==1),"Missing, readable or mipmapped background");
            int pages=items.Select(s=>s.texture).Distinct().Count();
            var importer=(UnityEditor.U2D.SpriteAtlasImporter)AssetImporter.GetAtPath(RoomItemAtlas.AtlasPath);
            var mobile=importer.GetPlatformSettings("Android");
            Debug.Log($"[ArtCheck] {items.Count} source sprites, {atlas.spriteCount} packed, {pages} texture pages, Android {mobile.format}");
            Require(items.Count>40 && items.All(s=>atlas.CanBindTo(s)) && pages<=2 &&
                mobile.overridden && mobile.format==TextureImporterFormat.ETC2_RGBA8,"Sprite atlas binding or compression");
        }

        static void OnRestart(PlayModeStateChange state)
        {
            if (state!=PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.playModeStateChanged-=OnRestart;
            SessionState.SetBool(Key+".Restart",true);
            EditorApplication.delayCall+=EditorApplication.EnterPlaymode;
        }

        static bool flightCaptured;
        static System.Collections.IEnumerator liveCheck;
        static System.Collections.IEnumerator CheckHome()
        {
            if(Application.isBatchMode)
            {
                const string file="repair-fixture.json";
                string path=Core.Save.SaveManager.GetPath(file);
                var fixture=new TidyRoom.Data.PlayerSaveData {coins=237,guideVersion=1,guideStep=3,freeHintUsed=true,welcomeClaimed=true};
                Core.Save.SaveManager.Save(fixture,file);
                Core.Save.SaveManager.Save(fixture,file);
                System.IO.File.WriteAllText(path,"{");
                var recovered=Core.Save.SaveManager.Load<TidyRoom.Data.PlayerSaveData>(file);
                Require(recovered.coins==237 && recovered.guideStep==3 && recovered.freeHintUsed && recovered.welcomeClaimed,
                    "Backup recovery failed");
                Debug.Log("[FlowCheck] PASS truncated QA fixture recovered from backup");
            }
            var live=Object.FindAnyObjectByType<TidyRoom.UI.LiveHome>();
            Require(live && !live.Returning,"Missing fresh home");
            CapturePortrait(1920,"LiveHome");
            CapturePortrait(2400,"LiveHome",1080,new Rect(24,86,1056,2180));
            CapturePortrait(1600,"LiveHome",1200);
            Click("HomeLamp");
            Require(!live.LampOn,"Lamp off");
            Click("HomePet");
            Click("HomePlant");
            Click("HomeBooks");
            yield return null;
            Require(live.TouchCount==4,"Home taps");
            Click("HomeLamp");
            Require(live.LampOn,"Lamp on");
            while(live.PlayCount==0) yield return null;
            Debug.Log("[FlowCheck] PASS live home taps, lamp toggle and idle play");
        }

        static void Tick()
        {
            try
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Play Mode timeout");
                if (!Application.isPlaying || Time.frameCount < 3) return;
                if (settling!=null)
                {
                    if (!settling.MoveNext()) settling=null;
                    return;
                }
                if(SessionState.GetBool(Key+".Social",false))
                {
                    if(!GameObject.Find("PlayButton")) return;
                    socialTest ??= CheckBoard();
                    if(!socialTest.MoveNext()) Finish(0);
                    return;
                }
                if (firstVisit!=null)
                {
                    if(!firstVisit.MoveNext()) Finish(0);
                    return;
                }
                if (SessionState.GetBool(Key+".Restart",false))
                {
                    if(!GameObject.Find("PlayButton") || !ProgressionManager.Instance ||
                        !ProgressionManager.Instance.didStart) return;
                    Require(!GameObject.Find("LevelBtn_1") && !DraggableItem2D.InputLocked &&
                        !Core.CameraTools.CameraController2D.IsDraggingItem &&
                        ProgressionManager.Instance.Data.levelProgress.Count==0,
                        "Stale state on re-entering Play Mode");
                    Debug.Log("[FlowCheck] PASS clean Play Mode restart without stale session, input or test profile");
                    room=36;
                    firstVisit=CheckFirstVisit();
                    return;
                }
                if(room==34) return;
                if(room==30)
                {
                    var current=GameObject.Find("LevelBtn_2");
                    if(!current)
                    {
                        var live=Object.FindAnyObjectByType<TidyRoom.UI.LiveHome>();
                        if(!live || !GameObject.Find("HomeBooks")) return;
                        Require(live.Returning,"Missing home reward");
                        if(!flightCaptured && live.FlightTime>.62f)
                        {
                            CapturePortrait(1920,"BookFlight");
                            flightCaptured=true;
                        }
                        if(!live.Restored) return;
                        Require(flightCaptured,"Did not observe the home flight");
                        CapturePortrait(1920,"Restored");
                        Debug.Log("[FlowCheck] PASS post-win flight and brightening");
                        Click("PlayButton");
                        return;
                    }
                    var first=GameObject.Find("LevelBtn_1");
                    Require(first.transform.Find("crown") && GameObject.Find("check"),"Completion badges");
                    Require(current.GetComponent<Button>().interactable && !GameObject.Find("LevelBtn_3").GetComponent<Button>().interactable,"Unlock state");
                    var pulse=current.GetComponentsInChildren<Image>().First(i=>i.name=="play").transform.parent.localScale.x;
                    if(started==0) { started=Time.unscaledTime; firstPulse=pulse; }
                    sawPulse |= Mathf.Abs(pulse-firstPulse)>.01f;
                    sawBounce |= Mathf.Abs(current.transform.localScale.x-1)>.025f;
                    if(++journalFrames<12 || Time.unscaledTime-started<1.2f) return;
                    Require(sawBounce && sawPulse,"Missing animation");
                    CapturePortrait(1920);
                    var scroll=GameObject.Find("LevelScroll").GetComponent<ScrollRect>();
                    scroll.verticalNormalizedPosition=0;
                    Canvas.ForceUpdateCanvases();
                    Require(scroll.content.anchoredPosition.y>5000,"Scroll to finale");
                    room=31;
                    CapturePortrait(1920);
                    Debug.Log("[FlowCheck] PASS return, crown, check, unlock, pulse and finale scroll");
                    Click("LevelBackBtn");
                    var profile=ProgressionManager.Instance;
                    profile.LoadProgress();
                    Click("ProfileTab");
                    Click("FriendsButton");
                    Require(GameObject.Find("FriendsPanel").GetComponentsInChildren<TMPro.TMP_Text>()
                        .Any(t=>t.text=="Friends    1/3 notes"),"First friendship after reload");
                    CapturePortrait(1920,"FirstFriend");
                    Click("FriendsBack");
                    profile.RecordLevelComplete("level_01_bedroom",3,100,0);
                    profile.RecordLevelComplete("level_13_bedroom",3,100,0);
                    profile.LoadProgress();
                    Click("ProfileTab");
                    Click("FriendsButton");
                    Require(GameObject.Find("FriendsPanel").GetComponentsInChildren<TMPro.TMP_Text>()
                        .Any(t=>t.text=="Close friends    2/3 notes"),"Duplicate or missing friendship credit");
                    Click("FriendsBack");
                    Debug.Log("[FlowCheck] PASS first and second friendship ranks, replay and disk reload");
                    // Leave deliberate state in memory, then enter Play Mode again.
                    LevelSessionContext.SetLevel(AssetDatabase.LoadAssetAtPath<TidyRoom.Data.LevelData>(
                        "Assets/_Project/ScriptableObjects/Levels/Level_03.asset"),true);
                    DraggableItem2D.InputLocked=true;
                    Core.CameraTools.CameraController2D.IsDraggingItem=true;
                    room=34;
                    EditorApplication.playModeStateChanged+=OnRestart;
                    EditorApplication.ExitPlaymode();
                    return;
                }
                if (room==35)
                {
                    if(!GameObject.Find("PlayButton") || GameObject.Find("ConfirmReset")) return;
                    var pm=ProgressionManager.Instance;
                    pm.LoadProgress();
                    Require(pm.Data.coins==115 && pm.Data.levelProgress.Count==0 && pm.Data.decorPositions.Count==0 &&
                        pm.Data.unlockedDecorIds.Count==0 && pm.Data.foundStoryIds.Count==0 && !pm.Data.musicEnabled &&
                        !System.IO.File.Exists(Core.Save.SaveManager.GetPath("room-1-after.jpg")),"Reset lost settings or retained data");
                    pm.Data.lastPlayDateKey=DateTime.Today.AddDays(-1).ToString("yyyyMMdd");
                    pm.RefreshCalendar();
                    pm.RefreshCalendar();
                    Require(pm.Data.dailyStreak==2 && pm.Data.coins==135,"Consecutive daily rewards");
                    pm.Data.lastPlayDateKey=DateTime.Today.AddDays(-3).ToString("yyyyMMdd");
                    pm.RefreshCalendar();
                    Require(pm.Data.dailyStreak==1 && pm.Data.coins==150,"Streak expiry");
                    pm.Data.weekStart="expired";
                    pm.Data.weeklyRoomsCompleted=5;
                    pm.Data.weeklyItemsCleaned=20;
                    Require(!pm.ClaimWeeklyItemsMission() && !pm.ClaimWeeklyRoomsMission(),"Expired mission paid");
                    Require(pm.CompleteDaily("daily_expired",75)==0 && pm.Data.coins==150,"Expired daily paid");
                    Require(ProgressionManager.LoginBonus(20)==75,"Streak cap");
                    Debug.Log("[FlowCheck] PASS expired daily and weekly claims, streak cap");
                    Debug.Log("[FlowCheck] PASS cancel and confirm profile reset, music preference, simulated consecutive and missed days");
                    Finish(0);
                    return;
                }
                if (room==33)
                {
                    if (!GameObject.Find("LevelBtn_1")) return;
                    Click("LevelBackBtn");
                    dailyRoom=DailyChallengeManager.Instance.GetTodaysChallenge().levelId;
                    coins=ProgressionManager.Instance.Data.coins;
                    Debug.Log("[FlowCheck] PASS replay after timeout, pause to rooms, then Daily Tidy");
                    room=26;
                    Click("DailyButton");
                    return;
                }
                if(room==28 && GameObject.Find("PlayButton"))
                {
                    var pm=ProgressionManager.Instance;
                    int balance=pm.Data.coins;
                    Click("NavHomeBtn");
                    CapturePortrait(1920,"Ready");
                    Click("ClaimRooms");
                    Click("ClaimItems");
                    balance+=175;
                    Require(!pm.ClaimWeeklyRoomsMission() && !pm.ClaimWeeklyItemsMission(),"Double reward");
                    Require(!GameObject.Find("ClaimRooms").GetComponent<Button>().interactable &&
                        !GameObject.Find("ClaimItems").GetComponent<Button>().interactable,"Claim button still enabled");
                    CapturePortrait(1920,"Claimed");
                    Click("MissionsBack");
                    pm.LoadProgress();
                    Require(pm.Data.levelProgress.Count(l=>l.completed)==24 && pm.Data.foundStoryIds.Distinct().Count()==24 &&
                        pm.Data.coins==balance && pm.Data.decorPositions.Count>=6 && pm.Data.equippedDecorIds.Count==6 &&
                        pm.Data.weeklyItemsMissionClaimed && pm.Data.weeklyRoomsMissionClaimed,
                        "Disk save round trip failed or lost data");
                    Debug.Log("[FlowCheck] PASS progress, purchases, positions, missions and keepsakes reloaded from disk");
                    CheckFriends(true);
                    Click("ProfileTab");
                    Click("NavScrapbookBtn");
                    Require(GameObject.Find("Photo"),"Album missing");
                    CapturePortrait(1920);
                    var slider = GameObject.Find("PhotoSlider").GetComponent<Slider>();
                    CheckComparison(slider,"Album");
                    slider.value=.8f;
                    Require(Mathf.Abs(GameObject.Find("Reveal").GetComponent<RectTransform>().anchorMax.x-.8f)<.01f,"Photo swipe");
                    for(int n=1;n<=24;n++)
                    {
                        Click("NextPhoto");
                        var level=AssetDatabase.LoadAssetAtPath<TidyRoom.Data.LevelData>($"Assets/_Project/ScriptableObjects/Levels/Level_{n:00}.asset");
                        var memory=level.items.Single(i=>i.isHiddenStoryItem);
                        Require(GameObject.Find("MemoryIcon").GetComponent<Image>().sprite==memory.sprite &&
                            GameObject.Find("MemoryStory").GetComponent<TMPro.TMP_Text>().text==memory.storySnippet &&
                            GameObject.Find("Photo").GetComponent<RawImage>().texture.width==840 &&
                            GameObject.Find("Before").GetComponent<RawImage>().texture.height==840,"Album page mismatch in "+n);
                        if (n==3) CapturePortrait(2340,"Album");
                    }
                    Debug.Log("[FlowCheck] PASS 24 photos and corresponding keepsakes");
                    Click("PrevPhoto");
                    Click("ScrapBackBtn");
                    Debug.Log("[FlowCheck] PASS album and weekly claim buttons");
                    Click("ProfileTab");
                    Click("NavSettingsBtn");
                    Click("AskReset");
                    CapturePortrait(1920,"Reset");
                    Click("KeepProgress");
                    Require(pm.Data.coins==balance && pm.Data.levelProgress.Count==24,"Cancel reset changed profile");
                    Click("MusicToggle");
                    Click("AskReset");
                    string path=Core.Save.SaveManager.GetPath("tidy_room_save.json");
                    string isolate=System.IO.Path.GetFullPath("Logs/PolishQA/Saves")+System.IO.Path.DirectorySeparatorChar;
                    Require(path.StartsWith(isolate,StringComparison.OrdinalIgnoreCase),
                        "Only reset a test fixture");
                    room=35;
                    Click("ConfirmStartOver");
                    return;
                }
                if (GameObject.Find("PlayButton") && !menuTested)
                {
                    liveCheck ??= CheckHome();
                    if(liveCheck.MoveNext()) return;
                    menuTested=true;
                    VerifyAtlas();
                    CapturePortrait(1920,"StoreHome");
                    room=0;
                    CapturePortrait(1920);
                    var pm=ProgressionManager.Instance;
                    if(CollectionOnly && !Resources.Load<TextAsset>("Tidy/LeaderboardUrl") &&
                        Environment.GetEnvironmentVariable("TIDY_LOCAL_BOARD")!="1")
                    {
                        Click("FriendsTab");
                        Require(!GameObject.Find("AddFriend"),"Offline invite control");
                        Require(GameObject.Find("FriendsPanel") && !GameObject.Find("RanksButton"),"Offline friends");
                        Click("FriendsBack");
                        Click("NavHomeBtn");
                        Click("MissionsBack");
                        Require(!GameObject.Find("Leaderboard"),"Offline navigation left a blocking page");
                        Debug.Log("[FlowCheck] PASS offline Friends and access to weekly missions");
                    }
                    Click("ProfileTab");
                    CapturePortrait(1920,"Profile");
                    Click("NavSettingsBtn");
                    CapturePortrait(1920,"Settings");
                    var mix = Core.Audio.AudioManager.Instance;
                    Require(mix && mix.MusicSource.clip.length>76 && mix.MusicSource.loop,"Music clip or loop missing");
                    Click("MusicToggle");
                    Require(!pm.Data.musicEnabled && mix.MusicSource.mute && mix.SoundEnabled,"Music off also disabled sound");
                    Click("MusicToggle");
                    Click("SoundToggle");
                    var sfx=(AudioSource)typeof(Core.Audio.AudioManager).GetField("sfxSource",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(mix);
                    Require(!pm.Data.soundEnabled && !mix.SoundEnabled && sfx.mute && !mix.MusicSource.mute,"Sound off also disabled music");
                    foreach(string clip in new[]{"Tap","PipChirp","Bubbles","Star","Coin","Timeout"})
                        Require(Resources.Load<AudioClip>("Tidy/"+clip).length>.1f,"Empty sound "+clip);
                    mix.Clean(); mix.AwardCoins(); mix.AwardStar(); mix.TimeUp();
                    Require(sfx.mute,"New effect bypassed mute");
                    Click("SoundToggle");
                    Click("HapticToggle");
                    Require(!Core.Services.HapticManager.Enabled,"Haptic setting ignored");
                    Click("HapticToggle");
                    Click("HintsToggle");
                    Click("PetToggle");
                    Click("NotificationsToggle");
                    pm.LoadProgress();
                    Require(!pm.Data.hintsEnabled && !pm.Data.petEnabled && pm.Data.notificationsEnabled &&
                        !sfx.mute && Core.Services.HapticManager.Enabled,"Did not retain switches");
                    Click("HintsToggle");
                    Click("PetToggle");
                    Click("NotificationsToggle");
                    Debug.Log("[FlowCheck] PASS looping music, independent effects, all settings and disk persistence");
                    Click("SettingsBackBtn");
                    Click("ProfileTab");
                    Click("NavShopBtn");
                    Click("BuyFairyLights");
                    Require(pm.Data.equippedDecorIds.Count==1,"Decor purchase");
                    CapturePortrait(1920,"Shop");
                    Click("BuyChair");
                    Require(pm.Data.equippedDecorIds.Count==1 && pm.Data.coins>=0,"Overspent coins");
                    Click("BuyFairyLights");
                    Require(pm.Data.equippedDecorIds.Count==0,"Decor unequip");
                    Click("BuyFairyLights");
                    Require(pm.Data.coins==65,"Re-equip charged twice");
                    // Batch-only fixture funds leave room to test the full shop and paid hints.
                    pm.Data.coins+=500;
                    Click("BuyChair");
                    Require(pm.Data.equippedDecorIds.Contains("reading_chair") && pm.Data.coins==465,"Chair purchase");
                    CapturePortrait(1920,"ShopOwned");
                    if (!CollectionOnly)
                    {
                        foreach (string button in new[]{"BuyCozyRug","BuyWallPoster","BuyTable","BuyLamp"})
                            Click(button);
                        Require(pm.Data.coins==150 && pm.Data.equippedDecorIds.Distinct().Count()==6,"Full catalog purchase");
                        CapturePortrait(1920,"ShopAll");
                    }
                    Click("ShopBackBtn");
                    pm.Data.weekStart="old";
                    pm.Data.weeklyItemsCleaned=99;
                    pm.RefreshCalendar();
                    Require(pm.Data.weeklyItemsCleaned==0,"Weekly reset");
                    Click("NavHomeBtn");
                    CapturePortrait(1920,"Missions");
                    Click("MissionsBack");
                    Click("ProfileTab");
                    Click("NavScrapbookBtn");
                    CapturePortrait(1920,"LockedAlbum");
                    Click("ScrapBackBtn");
                    CheckFriends(false);
                    if (CollectionOnly) pm.RecordAttempt("level_01_bedroom",.42f);
                    Click("PlayButton");
                    return;
                }
                if(room==98)
                {
                    if (GameObject.Find("Intro")) return;
                    room=1;
                    Click("LevelBtn_1");
                    Click("StartRoom");
                    return;
                }
                if(room==0)
                {
                    var map=Object.FindAnyObjectByType<TidyRoom.UI.LevelSelectUI>();
                    Require(map && map.IsLevelUnlocked(0) && !map.IsLevelUnlocked(1),"Initial locks");
                    room=99;
                    CapturePortrait(1920,CollectionOnly ? "Partial" : null);
                    var active = GameObject.Find("LevelBtn_1").transform;
                    var window = (RectTransform)active.Find("Picture");
                    var track = (RectTransform)active.Find("CardProgress");
                    Require(track.anchoredPosition.y+track.sizeDelta.y/2 < window.anchoredPosition.y-window.sizeDelta.y/2,"Card picture overlaps progress");
                    if (CollectionOnly)
                    {
                        var fill=(RectTransform)active.Find("CardProgressFill");
                        Require(fill && Mathf.Abs(fill.sizeDelta.x-320*.42f)<.1f &&
                            fill.anchoredPosition.y==track.anchoredPosition.y &&
                            Mathf.Abs(fill.anchoredPosition.x-fill.sizeDelta.x/2-track.anchoredPosition.x+160)<.1f,
                            "Partial progress does not fit its track");
                        Debug.Log("[FlowCheck] PASS partial room progress below the photo at 42%");
                    }
                    Click("RoomSettings");
                    Click("SettingsBackBtn");
                    Click("TimedModeToggle");
                    if(!CollectionOnly) Click("TimedModeToggle");
                    Click("LevelBtn_1");
                    CapturePortrait(1920,"Story");
                    Click("BackToRooms");
                    room=98;
                    return;
                }
                var manager = Object.FindAnyObjectByType<LevelManager>();
                if (!manager || !manager.didStart) return;
                if (waitingForLoss)
                {
                    if (!GameObject.Find("ResultsPanel")) return;
                    Require(!GameObject.Find("NextLevelBtn") && GameObject.Find("ReplayBtn"), "Timeout buttons");
                    Require(GameObject.Find("ResultsPanel").GetComponentsInChildren<TMPro.TMP_Text>().Any(
                        t=>t.text.Contains("1 of 14 items")) && !Core.CameraTools.CameraController2D.IsDraggingItem,
                        "Timeout lost the score or left an item on the pointer");
                    CapturePortrait(1920,"TimeUp");
                    Debug.Log("[FlowCheck] PASS timed loss");
                    waitingForLoss=false;
                    room=32;
                    Click("ReplayBtn");
                    return;
                }
                if (visitChecks!=null)
                {
                    if (visitChecks.MoveNext()) return;
                    visitChecks=null;
                    CheckWin(manager);
                    return;
                }
                if(waitingForWin)
                {
                    if(!GameObject.Find("ResultsPanel")) return;
                    if(room==1 || room==24)
                    {
                        if(resultsReady==0) resultsReady=EditorApplication.timeSinceStartup+1;
                        if(EditorApplication.timeSinceStartup<resultsReady) return;
                    }
                    resultsReady=0;
                    waitingForWin=false;
                    if (room==1 || room==8 || room==18)
                    {
                        visitChecks=CheckStorageTap(manager);
                        return;
                    }
                    CheckWin(manager);
                    return;
                }
                if (gesture!=null)
                {
                    if (gesture.MoveNext()) return;
                    gesture=null;
                    Solve(manager);
                    return;
                }
                if (manager == previous) return;
                previous = manager;
                var id = manager.currentLevel.levelId;
                Debug.Log("[FlowCheck] Enter " + id);
                Require(room>=25 || id.StartsWith($"level_{room:00}"), "Incorrect next level " + id);
                Require(!DraggableItem2D.InputLocked, "Input still locked");
                if (room==1)
                {
                    Require(GameObject.Find("PipGuide"),"Missing Pip on first visit");
                    CapturePortrait(1920,"PipStart");
                }
                if(room==1 && CollectionOnly && !restartedRoom)
                {
                    restartedRoom=true;
                    Require(manager.timedModeEnabled,"Timed toggle did not reach gameplay");
                    CapturePortrait(1920,"Timed");
                    Click("PauseBtn");
                    Click("PauseRestartBtn");
                    return;
                }
                if (room==32)
                {
                    Require(!GameObject.Find("ResultsPanel") && manager.currentLevel.number==24,"Replay after timeout failed");
                    Click("PauseBtn");
                    room=33;
                    Click("PauseHomeBtn");
                    return;
                }
                if(room==26 || room==27)
                    Require(id==dailyRoom && LevelSessionContext.IsDailyChallenge,"Daily Tidy loaded the wrong room");
                if (room == 25)
                {
                    // Time out with one item placed and a second drag in flight.
                    var first=manager.NextRequired;
                    Physics2D.SyncTransforms();
                    Require(first.BeginDrag(Camera.main.WorldToScreenPoint(first.transform.position)), "Timed tray hit");
                    first.MoveDrag(Camera.main.WorldToScreenPoint(new Vector3(-2.48f,1f)));
                    first.EndDrag();
                    var second=manager.NextRequired;
                    Physics2D.SyncTransforms();
                    Require(first.IsPlaced && second.BeginDrag(Camera.main.WorldToScreenPoint(second.transform.position)),
                        "Timed second drag");
                    second.MoveDrag(Camera.main.WorldToScreenPoint(Vector3.up));
                    manager.timedModeEnabled = true;
                    typeof(LevelManager).GetField("remainingTime", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(manager, .001f);
                    waitingForLoss = true;
                    return;
                }
                var data = manager.currentLevel;
                if (data.number!=24)
                {
                    foreach(var location in data.zones.Where(z=>z.behavior!=TidyRoom.Data.ZoneBehavior.Container))
                    {
                        var needed=data.items.Count(i=>i.validZoneIds.Contains(location.zoneId));
                        if(needed>0) Require(location.customSlots.Count>=needed,"Insufficient slots in "+id+" "+location.zoneId);
                    }
                }
                var keepsake=data.items.Single(item=>item.isHiddenStoryItem);
                Require(keepsake.sprite && keepsake.sprite.name==$"keepsake_{data.number:00}" &&
                    !string.IsNullOrWhiteSpace(keepsake.storySnippet),"Keepsake mismatch in "+id);
                Require(data.chapterStory.Contains(data.characterName) && data.clues.Count>0, "Story does not name owner in "+id);
                foreach (var clue in data.clues)
                    Require(data.items.Exists(i=>i.itemId==clue.targetItemId && i.validZoneIds.Contains(clue.preferredZoneId)) &&
                        data.zones.Exists(z=>z.zoneId==clue.preferredZoneId), "Invalid clue "+clue.clueId);
                Click("ClueBtn");
                Require(GameObject.Find("ClueText").GetComponent<TMPro.TMP_Text>().text==data.chapterStory, "Incorrect clue text");
                var clueCard=GameObject.Find("ClueText").transform.parent;
                CheckText(clueCard,"Clues"+room);
                foreach (var entry in data.clues)
                    Require(clueCard.GetComponentsInChildren<TMPro.TMP_Text>().Any(t=>t.text==entry.description),
                        $"Missing clue {entry.clueId} in {data.levelTitle}");
                if(room==3 || room==1) CapturePortrait(1920,"Clues"+room);
                Click("CloseClueBtn");
                Click("PauseBtn");
                if(room==1)
                {
                    CapturePortrait(1920,"Pause");
                    Click("PauseMusic");
                    Require(!ProgressionManager.Instance.Data.musicEnabled,"Pause music preference");
                    Click("PauseMusic");
                    Click("PauseSound");
                    Require(!ProgressionManager.Instance.Data.soundEnabled,"Audio preference");
                    Click("PauseSound");
                }
                Require(DraggableItem2D.InputLocked,"Pause");
                Object.FindAnyObjectByType<TidyRoom.UI.GameHUD>().HandleBack();
                Require(!DraggableItem2D.InputLocked,"Resume");
                if (room == 1)
                {
                    foreach (int height in new[] {1920, 2340, 2400}) CapturePortrait(height);
                    CapturePortrait(1600,"Tablet",1200);
                    CapturePortrait(1280,"Small",720);
                    CapturePortrait(2520,"Tall",1080);
                    CapturePortrait(2400,"Safe",1080,new Rect(24,86,1056,2180));
                }
                if (room > 1 && room<=24) CapturePortrait(1920);
                if(room<=24 && !CollectionOnly)
                {
                    var memory=Object.FindAnyObjectByType<HiddenStoryItem>();
                    Require(memory && memory.GetComponent<SpriteRenderer>().sprite==keepsake.sprite &&
                        memory.storySnippet==keepsake.storySnippet && memory.storyId==keepsake.itemId,"Wrong memory attached to "+id);
                    Physics2D.SyncTransforms();
                    Vector2 target=Camera.main.WorldToScreenPoint(memory.transform.position);
                    Require(!memory.TryFindAt(Camera.main.WorldToScreenPoint(Vector3.down*3.8f)),"Distant keepsake tap");
                    manager.SetPaused(true);
                    Require(!memory.TryFindAt(target),"Paused keepsake tap");
                    manager.SetPaused(false);
                    Require(memory.TryFindAt(target) && !memory.TryFindAt(target) &&
                        ProgressionManager.Instance.Data.foundStoryIds.Contains(memory.storyId),"Keepsake tap "+room);
                }
                if(room==1)
                {
                    Click("PauseBtn");
                    Click("ResumeBtn");
                    Require(!DraggableItem2D.InputLocked,"Resume button failed");
                    if(!CollectionOnly)
                    {
                        int costBefore=ProgressionManager.Instance.Data.coins;
                        Click("HintBtn");
                        Require(ProgressionManager.Instance.Data.freeHintUsed && ProgressionManager.Instance.Data.coins==costBefore,"First hint wasn't free");
                        ProgressionManager.Instance.LoadProgress();
                        Require(ProgressionManager.Instance.Data.freeHintUsed,"Free hint repeated after reload");
                        Click("HintBtn");
                        Require(Object.FindAnyObjectByType<TutorialHandPointer>(),"Paid guide did not appear");
                        CapturePortrait(1920,"Hint");
                        Require(ProgressionManager.Instance.Data.coins==costBefore-20 &&
                            GameObject.Find("GameCoins").GetComponent<TMPro.TMP_Text>().text==(costBefore-20).ToString(),
                            "Hint charge or displayed coins");
                    }
                }
                Physics2D.SyncTransforms();
                var probe=Object.FindAnyObjectByType<DraggableItem2D>();
                var camera=Camera.main;
                var startPoint=camera.WorldToScreenPoint(probe.transform.position);
                Require(probe.BeginDrag(startPoint),"Drag start");
                probe.MoveDrag(camera.WorldToScreenPoint(new Vector3(-2.71f,3.16f,0)));
                probe.EndDrag();
                Require(!probe.IsPlaced && !Core.CameraTools.CameraController2D.IsDraggingItem,"Wrong place accepted");
                Require(probe.BeginDrag(startPoint),"Retry after miss");
                manager.SetPaused(true);
                Require(!Core.CameraTools.CameraController2D.IsDraggingItem && !probe.BeginDrag(startPoint),"Drag continued while paused");
                manager.SetPaused(false);
                Require(!GameObject.Find("Decor_reading_chair"),"Furniture obscures the puzzle");
                if (room==1)
                {
                    gesture=FollowDrag(manager);
                    return;
                }
                Solve(manager);
            }
            catch(Exception ex) { Debug.LogException(ex); Finish(1); }
        }

        static void Finish(int code)
        {
            Debug.Log($"[FlowCheck] {pointerClicks} raycast-checked control presses, {trayChecks} tray colliders checked at three points");
            Debug.Log($"[FlowCheck] {textChecks} label checks, {overflow.Count} distinct text overflows");
            if (overflow.Count!=0) code=1;
            SessionState.EraseBool(Key);
            SessionState.EraseBool(Key+".Collection");
            SessionState.EraseBool(Key+".Restart");
            EditorApplication.update -= Tick;
            if(Application.isBatchMode) EditorApplication.Exit(code);
            else
            {
                Debug.Log($"[FlowCheck] Completed with code {code}. See Logs/PolishQA/AfterNN-1920.png");
                EditorApplication.ExitPlaymode();
            }
        }
    }
}
