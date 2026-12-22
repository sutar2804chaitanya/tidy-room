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
    [InitializeOnLoad]
    public static class RoomFlowCheck
    {
        const string Key = "TidyRoom.FlowCheck";
        static int room = 1;
        static bool CollectionOnly => SessionState.GetBool(Key+".Collection",false);
        static float started, firstPulse;
        static bool sawBounce,sawPulse;
        public static void CheckCollection()
        {
            SessionState.SetBool(Key+".Collection",true);
            Run();
        }
        static bool waitingForLoss, menuTested, waitingForWin;
        static int coins, alternateDrops, scrubs;
        static string dailyRoom;
        static double deadline, resultsReady;
        static LevelManager previous;

        static RoomFlowCheck()
        {
            if (SessionState.GetBool(Key, false)) Subscribe();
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
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/UI/TidyIcon.png");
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
                    foreach (var item in Object.FindObjectsByType<DraggableItem2D>())
                    {
                        if (item.IsPlaced) continue;
                        Vector2 point = camera.WorldToScreenPoint(item.transform.position);
                        Require(inset.Contains(point) && point.y > inset.yMin + 220*canvas.scaleFactor,
                            "Tray outside safe area or behind controls");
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

        public static void Run()
        {
            if (!Application.isBatchMode) throw new Exception("Batch only");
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

        static int pointerClicks;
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

        static void Tick()
        {
            try
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Play Mode timeout");
                if (!Application.isPlaying || Time.frameCount < 3) return;
                if(room==30)
                {
                    var current=GameObject.Find("LevelBtn_2");
                    if(!current) return;
                    var first=GameObject.Find("LevelBtn_1");
                    Require(first.transform.Find("crown") && GameObject.Find("check"),"Completion badges");
                    Require(current.GetComponent<Button>().interactable && !GameObject.Find("LevelBtn_3").GetComponent<Button>().interactable,"Unlock state");
                    var pulse=current.GetComponentsInChildren<Image>().First(i=>i.name=="play").transform.parent.localScale.x;
                    if(started==0) { started=Time.unscaledTime; firstPulse=pulse; }
                    sawPulse |= Mathf.Abs(pulse-firstPulse)>.01f;
                    sawBounce |= Mathf.Abs(current.transform.localScale.x-1)>.025f;
                    if(Time.unscaledTime-started<1.2f) return;
                    Require(sawBounce && sawPulse,"Missing animation");
                    CapturePortrait(1920);
                    var scroll=GameObject.Find("LevelScroll").GetComponent<ScrollRect>();
                    scroll.verticalNormalizedPosition=0;
                    Canvas.ForceUpdateCanvases();
                    Require(scroll.content.anchoredPosition.y>5000,"Scroll to finale");
                    room=31;
                    CapturePortrait(1920);
                    Debug.Log("[FlowCheck] PASS return, crown, check, unlock, pulse and finale scroll");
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
                    pm.LoadProgress();
                    Require(pm.Data.levelProgress.Count(l=>l.completed)==24 && pm.Data.foundStoryIds.Distinct().Count()==24 &&
                        pm.Data.coins==balance && pm.Data.decorPositions.Count>=6 && pm.Data.equippedDecorIds.Count==6 &&
                        pm.Data.weeklyItemsMissionClaimed && pm.Data.weeklyRoomsMissionClaimed,
                        "Disk save round trip failed or lost data");
                    Debug.Log("[FlowCheck] PASS progress, purchases, positions, missions and keepsakes reloaded from disk");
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
                    Click("NavHomeBtn");
                    CapturePortrait(1920,"Claimed");
                    Debug.Log("[FlowCheck] PASS album");
                    Finish(0);
                    return;
                }
                if (GameObject.Find("PlayButton") && !menuTested)
                {
                    menuTested=true;
                    VerifyAtlas();
                    room=0;
                    CapturePortrait(1920);
                    var pm=ProgressionManager.Instance;
                    Click("NavSettingsBtn");
                    CapturePortrait(1920,"Settings");
                    var mix = Core.Audio.AudioManager.Instance;
                    Require(mix && mix.MusicSource.clip.length>76 && mix.MusicSource.loop,"Music clip or loop missing");
                    Click("MusicToggle");
                    Require(!pm.Data.musicEnabled && mix.MusicSource.mute && mix.SoundEnabled,"Music off also disabled sound");
                    Click("MusicToggle");
                    Click("SoundToggle");
                    Require(!pm.Data.soundEnabled && !mix.SoundEnabled && !mix.MusicSource.mute,"Sound off also disabled music");
                    Click("SoundToggle");
                    Click("HapticToggle");
                    Require(!Core.Services.HapticManager.Enabled,"Haptic setting ignored");
                    Click("HapticToggle");
                    Debug.Log("[FlowCheck] PASS looping music, independent settings and haptic preference");
                    Click("SettingsBackBtn");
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
                    Click("NavScrapbookBtn");
                    CapturePortrait(1920,"LockedAlbum");
                    Click("ScrapBackBtn");
                    Click("PlayButton");
                    return;
                }
                if(room==0)
                {
                    var map=Object.FindAnyObjectByType<TidyRoom.UI.LevelSelectUI>();
                    Require(map && map.IsLevelUnlocked(0) && !map.IsLevelUnlocked(1),"Initial locks");
                    room=99;
                    CapturePortrait(1920);
                    var active = GameObject.Find("LevelBtn_1").transform;
                    var window = (RectTransform)active.Find("Picture");
                    var track = (RectTransform)active.Find("CardProgress");
                    Require(track.anchoredPosition.y+track.sizeDelta.y/2 < window.anchoredPosition.y-window.sizeDelta.y/2,"Card picture overlaps progress");
                    room=1;
                    Click("LevelBtn_1");
                    CapturePortrait(1920,"Story");
                    Click("StartRoom");
                    return;
                }
                var manager = Object.FindAnyObjectByType<LevelManager>();
                if (!manager || !manager.didStart) return;
                if (waitingForLoss)
                {
                    if (!GameObject.Find("ResultsPanel")) return;
                    Require(!GameObject.Find("NextLevelBtn") && GameObject.Find("ReplayBtn"), "Timeout buttons");
                    CapturePortrait(1920,"TimeUp");
                    Debug.Log("[FlowCheck] PASS timed loss");
                    waitingForLoss=false;
                    room=32;
                    Click("ReplayBtn");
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
                if(room==3 || room==1) CapturePortrait(1920,"Clues"+room);
                Click("CloseClueBtn");
                Click("PauseBtn");
                if(room==1)
                {
                    CapturePortrait(1920,"Pause");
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
                    memory.SendMessage("OnMouseDown");
                    Require(ProgressionManager.Instance.Data.foundStoryIds.Contains(memory.storyId),"Keepsake");
                }
                if(room==1 && !CollectionOnly) Click("HintBtn");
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

        static System.Collections.IEnumerator gesture;

        static System.Collections.IEnumerator FollowDrag(LevelManager manager)
        {
            // Exercise actual LateUpdate, snap and landing across multiple frames.
            var cam=Camera.main;
            var pens=Object.FindObjectsByType<DraggableItem2D>().First(item=>item.itemId=="pens");
            var desk=Object.FindObjectsByType<DropZone2D>().First(z=>z.zoneId=="desk_left");
            var origin=pens.transform.position;
            var destination=desk.transform.position;
            var startScale=pens.transform.localScale;
            var sparkles=GameObject.Find("Sparkles").GetComponent<ParticleSystem>();
            Physics2D.SyncTransforms();
            Require(pens.BeginDrag(cam.WorldToScreenPoint(origin)),"Couldn't pick up pens");
            float clock=Time.captureDeltaTime;
            Time.captureDeltaTime=1f/60;
            int frame=Time.frameCount;
            for(int i=1;i<=24;i++)
            {
                pens.MoveDrag(cam.WorldToScreenPoint(Vector3.Lerp(origin,destination,Mathf.Min(i/17f,1))));
                do { yield return null; } while (Time.frameCount==frame);
                frame=Time.frameCount;
                if(i==9) Require(pens.transform.position.y>origin.y+.3f && pens.transform.position.y<destination.y &&
                    pens.transform.localScale.x>startScale.x*1.06f,"Dragged item did not follow and lift");
            }
            Require(desk.IsHighlighted && !pens.IsPlaced,"Approaching the target did not light it");
            CapturePortrait(1920,"Drag");
            pens.EndDrag();
            Require(pens.IsPlaced && !desk.IsHighlighted,"Release did not clear highlight and snap");
            bool bounced=false, sparkled=false;
            for(int i=0;i<35;i++)
            {
                do { yield return null; } while (Time.frameCount==frame);
                frame=Time.frameCount;
                var s=pens.transform.localScale;
                bounced |= Mathf.Abs(s.x-s.y)>.03f*startScale.x;
                sparkled |= sparkles.particleCount>0;
            }
            Time.captureDeltaTime=clock;
            Require(Vector3.Distance(pens.transform.position,pens.PlacedPosition)<.01f && bounced && sparkled,
                $"Landing failed. Bounce {bounced}, sparkles {sparkled}");
            manager.UndoLastPlacement();
            Require(!pens.IsPlaced && Vector2.Distance(origin,pens.transform.position)<.01f,"Undo did not restore tray");
            Debug.Log("[FlowCheck] PASS multi-frame drag, lift, glow, snap, landing bounce, pooled sparkles and undo");
        }

        static void Solve(LevelManager manager)
        {
            var data=manager.currentLevel;
            var zones=Object.FindObjectsByType<DropZone2D>();
            int count=0;
            var checkedIds=new System.Collections.Generic.HashSet<string>();
            while (true)
            {
                var tray = Object.FindObjectsByType<DraggableItem2D>().Where(i => !i.IsPlaced).ToArray();
                if (tray.Length == 0) break;
                Require(tray.Length <= 6 && tray.Select(i => i.TraySlot).Distinct().Count() == tray.Length, "Tray overlap");
                var item = data.Ordered ? manager.NextRequired : tray.OrderBy(i=>data.items.FindIndex(d=>d.itemId==i.itemId)).First();
                if (room==11 && count==0)
                    item=tray.First(i=>i!=item && i.OriginalArt==item.OriginalArt);
                if (item.NeedsTurn)
                {
                    Physics2D.SyncTransforms();
                    Require(item.BeginDrag(Camera.main.WorldToScreenPoint(item.transform.position)), "Tray hit test");
                    item.EndDrag();
                    Click("RotateBtn");
                    Require(!item.NeedsTurn, "Rotation failed");
                }
                var clue=data.clues.Find(c=>c.targetItemId==item.itemId);
                var zone=zones.First(z=>z.zoneId==(clue?.preferredZoneId ?? item.validZoneIds[0]));
                if (room<=24 && checkedIds.Add(item.itemId))
                {
                    foreach(var alt in item.validZoneIds.Where(candidate=>candidate!=zone.zoneId))
                    {
                        Physics2D.SyncTransforms();
                        Require(item.BeginDrag(Camera.main.WorldToScreenPoint(item.transform.position)),"Alternate drag");
                        var other=zones.Single(z=>z.zoneId==alt);
                        item.MoveDrag(Camera.main.WorldToScreenPoint(other.transform.position));
                        item.EndDrag();
                        Require(item.IsPlaced && item.PlacedZone==other,"Alternate target "+alt+" failed in "+room);
                        manager.UndoLastPlacement();
                        Require(!item.IsPlaced,"Undo alternate target "+alt);
                        alternateDrops++;
                    }
                }
                Physics2D.SyncTransforms();
                Require(item.BeginDrag(Camera.main.WorldToScreenPoint(item.transform.position)), "Tray hit test");
                var destination = item.FreePlacement ? new Vector3(-2.43f+count%6*.92f,1.51f-count/6*.95f) : zone.transform.position;
                item.MoveDrag(Camera.main.WorldToScreenPoint(destination));
                Require(item.FreePlacement || zone.IsHighlighted,"No glow on "+zone.zoneId);
                item.EndDrag();
                Require(item.IsPlaced && ++count < 100, "Placement failed");
                if (count == 1) Require(GameObject.Find("MascotIcon").GetComponent<RawImage>().uvRect.x==.5f,"Mascot did not smile");
                if (count == 1) manager.UndoLastPlacement();
            }
            Require(count > 1, "No items");
            var stains = Object.FindObjectsByType<StainCleaner>();
            if (stains.Length > 0) Require(!GameObject.Find("ResultsPanel"), "Early victory");
            foreach (var stain in stains)
            {
                Physics2D.SyncTransforms();
                var point=Camera.main.WorldToScreenPoint(stain.transform.position);
                stain.ScrubAt(Camera.main.WorldToScreenPoint(Vector3.up*3.7f),1f);
                manager.SetPaused(true);
                stain.ScrubAt(point,1f);
                manager.SetPaused(false);
                Require(stain.CleanProgress==0,"Stationary off-stain or paused input cleaned a stain");
                float alpha=stain.GetComponent<SpriteRenderer>().color.a;
                stain.ScrubAt(point,.18f);
                Require(stain.CleanProgress>0 && stain.CleanProgress<1 &&
                    stain.GetComponent<SpriteRenderer>().color.a<alpha,"Stain did not fade");
                for(int i=0;i<250 && !stain.IsCleaned;i++) stain.ScrubAt(point,1f/60);
                if(room<=24) scrubs++;
                Require(stain.IsCleaned, "Scrub failed");
            }
            Require(Object.FindObjectsByType<ParticleSystem>().Length==3,"Effect pool grew during play");
            waitingForWin=true;
        }

        static void CheckComparison(Slider slider,string screen)
        {
            Click("ViewBefore");
            Require(slider.value==1 && GameObject.Find("Reveal").GetComponent<RectTransform>().anchorMax.x==1,screen+" before");
            Click("ViewAfter");
            Require(slider.value==0 && GameObject.Find("Reveal").GetComponent<RectTransform>().anchorMax.x==0,screen+" after");
            CapturePortrait(1920,screen+"After");
            Click("ViewAfter");
            Require(slider.value>.2f && slider.value<.8f,screen+" comparison reset");
        }

        static void CheckWin(LevelManager manager)
        {
            try
            {
                string id=manager.currentLevel.levelId;
                Require(GameObject.Find("Comparison") && DraggableItem2D.InputLocked, "Missing win or photos");
                if(room>=26)
                {
                    Require(ProgressionManager.Instance.Data.coins==coins+75,"Daily award");
                    Require(!GameObject.Find("NextLevelBtn"),"Daily next");
                    if(room==26)
                    {
                        room++;
                        Click("ReplayBtn");
                    }
                    else
                    {
                        Debug.Log("[FlowCheck] PASS daily and replay");
                        room=28;
                        Click("MainMenuBtn");
                    }
                    return;
                }
                Require(!Object.FindObjectsByType<DustbinController>().Any(b => b.NeedsEmptying), "Bin full");
                Require(ProgressionManager.Instance.IsLevelCompleted(id), "Progress did not save");
                var saved = ProgressionManager.Instance.Data.levelProgress.Find(p=>p.levelId==id);
                Require(saved.bestScore==100,"Placed objects did not satisfy clues in "+id+" score "+saved.bestScore);
                CheckFinishedRoom(manager);
                if(room==1)
                {
                    CapturePortrait(1920,"Win");
                    var slider=GameObject.Find("BeforeAfterSlider").GetComponent<Slider>();
                    CheckComparison(slider,"Win");
                    slider.value=.33f;
                    Require(Mathf.Abs(GameObject.Find("Reveal").GetComponent<RectTransform>().anchorMax.x-.33f)<.01f,"Album wipe");
                    slider.value=1;
                }
                if(room==5)
                {
                    Require(ProgressionManager.Instance.ClaimWeeklyRoomsMission() && !ProgressionManager.Instance.ClaimWeeklyRoomsMission(),"Room reward");
                    Require(ProgressionManager.Instance.ClaimWeeklyItemsMission() && !ProgressionManager.Instance.ClaimWeeklyItemsMission(),"Item reward");
                }
                if(room==5) ProgressionManager.Instance.SetPetEnabled(false);
                if(room==6) ProgressionManager.Instance.SetPetEnabled(true);
                Debug.Log("[FlowCheck] PASS " + id);
                if(CollectionOnly)
                {
                    room=30;
                    Click("MainMenuBtn");
                    return;
                }
                room++;
                if(room==25)
                {
                    Require(!GameObject.Find("NextLevelBtn"),"Final Next visible");
                    Debug.Log($"[FlowCheck] PASS {alternateDrops} alternate destinations and {scrubs} stain hit tests");
                    Click("ReplayBtn");
                    return;
                }
                Click("NextLevelBtn");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                Finish(1);
            }
        }

        static void CheckFinishedRoom(LevelManager manager)
        {
            var pm=ProgressionManager.Instance;
            var scene=manager.FinishedRoom;
            var cam=Camera.main;
            var chair=GameObject.Find("Decor_reading_chair");
            var lights=GameObject.Find("Decor_fairy_lights");
            Require(scene && !scene.Exploring && chair && lights,"Equipped furniture missing");
            Require(Object.FindAnyObjectByType<BeforeAfterController>().RevealValue==1,"Lighting not warmed");
            Require(scene.PetArrived==pm.Data.petEnabled,"Pet setting ignored");
            foreach (var id in pm.Data.equippedDecorIds)
                Require(GameObject.Find("Decor_"+id),"Missing "+id);
            Require(!Object.FindAnyObjectByType<HiddenStoryItem>(),"Uncollected keepsake in clean photograph");
            Require(lights.GetComponentsInChildren<SpriteRenderer>().Length>=18,"Missing string lights");
            foreach (var bin in Object.FindObjectsByType<DustbinController>())
                Require(Vector2.Distance(bin.transform.position,chair.transform.position)>1.15f,"Furniture overlaps bin");
            foreach (var item in Object.FindObjectsByType<DraggableItem2D>())
            {
                var bounds=item.GetComponent<SpriteRenderer>().bounds;
                Require(bounds.max.x<3.11f && bounds.min.x> -3.11f && bounds.max.y<3.1f && bounds.min.y> -3.1f,
                    "Item off-screen in "+manager.currentLevel.levelTitle+" "+item.itemId+" at "+bounds);
            }
            int money=pm.Data.coins, weekly=pm.Data.weeklyItemsCleaned;
            Vector2 Screen(Vector3 p) => cam.WorldToScreenPoint(p);
            Require(!scene.Press(Screen(chair.transform.position)),"Furniture touched behind popup");
            Click("ExploreRoom");
            Require(scene.Exploring && !GameObject.Find("ResultsPanel") && DraggableItem2D.InputLocked,"Visit did not start");
            CapturePortrait(1920,$"After{room:00}");
            if(room==1)
            {
                CapturePortrait(2400,"Visit");
                foreach(var id in pm.Data.equippedDecorIds)
                {
                    var piece=GameObject.Find("Decor_"+id).transform;
                    var place=piece.position;
                    var delta=new Vector3(.11f,place.y>0 ? -.21f : .21f,0);
                    Require(scene.Press(Screen(place)),"Furniture cannot be pressed "+id);
                    scene.Move(Screen(place+delta));
                    scene.Release(Screen(place+delta));
                    Require(Vector2.Distance(piece.position,place+delta)<.02f,"Failed to move "+id);
                    scene.Press(Screen(piece.position));
                    scene.Release(Screen(place));
                    Require(Vector2.Distance(piece.position,place)<.02f,"Cannot move back "+id);
                }
                Debug.Log("[FlowCheck] PASS moving all equipped decor and returning each piece to its default");
                Vector2 press=Screen(chair.transform.position);
                Require(scene.Press(press),"No grab");
                var beyond=Screen(new Vector3(5f,-4.5f,0));
                scene.Move(beyond);
                scene.Release(beyond);
                Require(Mathf.Abs(chair.transform.position.x-2.31f)<.02f &&
                    Mathf.Abs(chair.transform.position.y+2.30f)<.02f,"Chair escaped room edge");
                Require(scene.Press(Screen(chair.transform.position)),"Clamped chair cannot be reached");
                var destination=new Vector3(2.24f,-1.64f,0);
                scene.Move(Screen(destination));
                scene.Release(Screen(destination));
                var saved=pm.DecorLocation(manager.currentLevel.levelId,"reading_chair",Vector2.zero);
                Require(Vector2.Distance(saved,destination)<.015f && Vector2.Distance(chair.transform.position,destination)<.015f,
                    "Moved chair did not save");
                var restored=JsonUtility.FromJson<TidyRoom.Data.PlayerSaveData>(JsonUtility.ToJson(pm.Data));
                Require(restored.decorPositions.Exists(p=>p.decorId=="reading_chair" && Mathf.Abs(p.x-saved.x)<.01f),
                    "Furniture save did not round-trip");
                CapturePortrait(1920,"Moved");
                var cat=GameObject.Find("Pip").transform;
                var spot=Screen(cat.position+Vector3.up*.4f);
                scene.Press(spot);
                scene.Release(spot);
                Require(!scene.PetArrived,"Kitten didn't respond");
            }
            if (room==2)
                Require(Mathf.Abs(chair.transform.position.x-2.12f)<.01f,"Decor location leaked into another room");
            var placed=Object.FindObjectsByType<DraggableItem2D>().FirstOrDefault(i=>i.IsPlaced);
            var tap=Screen(placed ? placed.transform.position : lights.transform.position);
            int n=scene.Reactions;
            Require(scene.Press(tap),"Room object out of reach");
            scene.Release(tap);
            Require(scene.Reactions==n+1,"Room tap ignored");
            Click("RoomResults");
            Require(scene.PetArrived==pm.Data.petEnabled,"Unsettled kitten in album photo");
            Require(!scene.Exploring && GameObject.Find("ResultsPanel") && pm.Data.coins==money &&
                pm.Data.weeklyItemsCleaned==weekly,"Room visit changed rewards or exit failed");
        }

        static void Finish(int code)
        {
            Debug.Log($"[FlowCheck] {pointerClicks} raycast-checked control presses");
            SessionState.EraseBool(Key);
            SessionState.EraseBool(Key+".Collection");
            EditorApplication.update -= Tick;
            EditorApplication.Exit(code);
        }
    }
}
