using System;
using System.Linq;
using System.Reflection;
using Core.DragDrop;
using TidyRoom.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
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
        static int coins;
        static double deadline;
        static LevelManager previous;

        static RoomFlowCheck()
        {
            if (SessionState.GetBool(Key, false)) Subscribe();
        }

        static void Subscribe()
        {
            deadline = EditorApplication.timeSinceStartup + 120;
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

        static void CapturePortrait(int height)
        {
            var camera = Camera.main;
            var canvas = (GameObject.Find("GameplayCanvas") ?? GameObject.Find("MainMenuCanvas")).GetComponent<Canvas>();
            var target = RenderTexture.GetTemporary(1080, height, 24);
            var old = RenderTexture.active;
            var texture = new Texture2D(1080, height, TextureFormat.RGB24, false);
            float size = camera.orthographicSize;
            float scale = canvas.scaleFactor;
            try
            {
                camera.targetTexture = target;
                camera.aspect = 1080f / height;
                camera.orthographicSize = 3.1f / camera.aspect;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1;
                canvas.scaleFactor = 1;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, 1080, height), 0, 0);
                texture.Apply();
                System.IO.Directory.CreateDirectory("Captures");
                System.IO.File.WriteAllBytes($"Captures/Room{room:00}-{height}.png", texture.EncodeToPNG());
            }
            finally
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.scaleFactor = scale;
                camera.targetTexture = null;
                camera.ResetAspect();
                camera.orthographicSize = size;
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
                    var pulse=GameObject.Find("play").transform.parent.localScale.x;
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
                if(room==28 && GameObject.Find("PlayButton"))
                {
                    GameObject.Find("NavScrapbookBtn").GetComponent<Button>().onClick.Invoke();
                    Require(GameObject.Find("Photo"),"Album missing");
                    CapturePortrait(1920);
                    Debug.Log("[FlowCheck] PASS album");
                    Finish(0);
                    return;
                }
                if (GameObject.Find("PlayButton") && !menuTested)
                {
                    menuTested=true;
                    room=0;
                    CapturePortrait(1920);
                    var pm=ProgressionManager.Instance;
                    GameObject.Find("NavSettingsBtn").GetComponent<Button>().onClick.Invoke();
                    GameObject.Find("SettingsBackBtn").GetComponent<Button>().onClick.Invoke();
                    GameObject.Find("NavShopBtn").GetComponent<Button>().onClick.Invoke();
                    GameObject.Find("BuyFairyLights").GetComponent<Button>().onClick.Invoke();
                    Require(pm.Data.equippedDecorIds.Count==1,"Decor purchase");
                    GameObject.Find("BuyFairyLights").GetComponent<Button>().onClick.Invoke();
                    Require(pm.Data.equippedDecorIds.Count==0,"Decor unequip");
                    GameObject.Find("ShopBackBtn").GetComponent<Button>().onClick.Invoke();
                    pm.Data.weekStart="old";
                    pm.Data.weeklyItemsCleaned=99;
                    pm.RefreshCalendar();
                    Require(pm.Data.weeklyItemsCleaned==0,"Weekly reset");
                    GameObject.Find("NavHomeBtn").GetComponent<Button>().onClick.Invoke();
                    GameObject.Find("SafeAreaPanel/round").SetActive(false);
                    GameObject.Find("PlayButton").GetComponent<Button>().onClick.Invoke();
                    return;
                }
                if(room==0)
                {
                    var map=Object.FindFirstObjectByType<TidyRoom.UI.LevelSelectUI>();
                    Require(map && map.IsLevelUnlocked(0) && !map.IsLevelUnlocked(1),"Initial locks");
                    room=99;
                    CapturePortrait(1920);
                    room=1;
                    GameObject.Find("LevelBtn_1").GetComponent<Button>().onClick.Invoke();
                    GameObject.Find("StartRoom").GetComponent<Button>().onClick.Invoke();
                    return;
                }
                var manager = Object.FindFirstObjectByType<LevelManager>();
                if (!manager || !manager.didStart) return;
                if (waitingForLoss)
                {
                    if (!GameObject.Find("ResultsPanel")) return;
                    Require(!GameObject.Find("NextLevelBtn") && GameObject.Find("ReplayBtn"), "Timeout buttons");
                    Debug.Log("[FlowCheck] PASS timed loss");
                    waitingForLoss=false;
                    room=26;
                    coins=ProgressionManager.Instance.Data.coins;
                    LevelSessionContext.SetLevel(manager.currentLevel,false,true);
                    GameObject.Find("ReplayBtn").GetComponent<Button>().onClick.Invoke();
                    return;
                }
                if(waitingForWin)
                {
                    if(!GameObject.Find("ResultsPanel")) return;
                    waitingForWin=false;
                    CheckWin(manager);
                    return;
                }
                if (manager == previous) return;
                previous = manager;
                var id = manager.currentLevel.levelId;
                Debug.Log("[FlowCheck] Enter " + id);
                Require(room>=25 || id.StartsWith($"level_{room:00}"), "Incorrect next level " + id);
                Require(!DraggableItem2D.InputLocked, "Input still locked");
                if (room == 25)
                {
                    manager.timedModeEnabled = true;
                    typeof(LevelManager).GetField("remainingTime", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(manager, .001f);
                    waitingForLoss = true;
                    return;
                }
                GameObject.Find("ClueBtn").GetComponent<Button>().onClick.Invoke();
                GameObject.Find("CloseClueBtn").GetComponent<Button>().onClick.Invoke();
                GameObject.Find("PauseBtn").GetComponent<Button>().onClick.Invoke();
                if(room==1)
                {
                    var audio=GameObject.Find("PauseSound").GetComponent<Toggle>();
                    audio.isOn=false;
                    Require(!ProgressionManager.Instance.Data.soundEnabled,"Audio preference");
                    audio.isOn=true;
                }
                Require(DraggableItem2D.InputLocked,"Pause");
                Object.FindFirstObjectByType<TidyRoom.UI.GameHUD>().HandleBack();
                Require(!DraggableItem2D.InputLocked,"Resume");
                if (room == 1)
                    foreach (int height in new[] {1920, 2340, 2400}) CapturePortrait(height);
                if (room > 1 && room<=24) CapturePortrait(1920);
                if(room==5)
                {
                    var memory=Object.FindFirstObjectByType<HiddenStoryItem>();
                    memory.SendMessage("OnMouseDown");
                    Require(ProgressionManager.Instance.Data.foundStoryIds.Contains(memory.storyId),"Keepsake");
                }
                if(room==1 && !CollectionOnly) GameObject.Find("HintBtn").GetComponent<Button>().onClick.Invoke();
                var zones = Object.FindObjectsByType<DropZone2D>(FindObjectsSortMode.None);
                int count = 0;
                while (true)
                {
                    var tray = Object.FindObjectsByType<DraggableItem2D>(FindObjectsSortMode.None).Where(i => !i.IsPlaced).ToArray();
                    if (tray.Length == 0) break;
                    Require(tray.Length <= 6 && tray.Select(i => i.TraySlot).Distinct().Count() == tray.Length, "Tray overlap");
                    var item = tray.OrderBy(i=>manager.currentLevel.items.FindIndex(d=>d.itemId==i.itemId)).First();
                    if (item.NeedsTurn)
                    {
                        Physics2D.SyncTransforms();
                        Require(item.BeginDrag(Camera.main.WorldToScreenPoint(item.transform.position)), "Tray hit test");
                        item.EndDrag();
                        GameObject.Find("RotateBtn").GetComponent<Button>().onClick.Invoke();
                        Require(!item.NeedsTurn, "Rotation failed");
                    }
                    Physics2D.SyncTransforms();
                        Require(item.BeginDrag(Camera.main.WorldToScreenPoint(item.transform.position)), "Tray hit test");
                    var destination=zones.First(z => item.validZoneIds.Contains(z.zoneId)).transform.position;
                    item.MoveDrag(Camera.main.WorldToScreenPoint(destination));
                    item.EndDrag();
                    Require(item.IsPlaced && ++count < 100, "Placement failed");
                    if (count == 1) Require(GameObject.Find("MascotIcon").GetComponent<RawImage>().uvRect.x==.5f,"Mascot did not smile");
                    if (count == 1) manager.UndoLastPlacement();
                }
                Require(count > 1, "No items");
                var stains = Object.FindObjectsByType<StainCleaner>(FindObjectsSortMode.None);
                if (stains.Length > 0) Require(!GameObject.Find("ResultsPanel"), "Early victory");
                foreach (var stain in stains)
                {
                    for (int i = 0; i < 10000 && !stain.IsCleaned; i++) stain.SendMessage("ScrubStep");
                    Require(stain.IsCleaned, "Scrub failed");
                }
                waitingForWin=true;
            }
            catch(Exception ex) { Debug.LogException(ex); Finish(1); }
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
                        GameObject.Find("ReplayBtn").GetComponent<Button>().onClick.Invoke();
                    }
                    else
                    {
                        Debug.Log("[FlowCheck] PASS daily and replay");
                        room=28;
                        GameObject.Find("MainMenuBtn").GetComponent<Button>().onClick.Invoke();
                    }
                    return;
                }
                Require(!Object.FindObjectsByType<DustbinController>(FindObjectsSortMode.None).Any(b => b.NeedsEmptying), "Bin full");
                Require(ProgressionManager.Instance.IsLevelCompleted(id), "Progress did not save");
                if(room==1)
                {
                    var slider=GameObject.Find("BeforeAfterSlider").GetComponent<Slider>();
                    slider.value=.33f;
                    Require(Mathf.Abs(GameObject.Find("Reveal").GetComponent<RectTransform>().anchorMax.x-.33f)<.01f,"Album wipe");
                    slider.value=1;
                }
                if(room==5)
                {
                    Require(ProgressionManager.Instance.ClaimWeeklyRoomsMission() && !ProgressionManager.Instance.ClaimWeeklyRoomsMission(),"Room reward");
                    Require(ProgressionManager.Instance.ClaimWeeklyItemsMission() && !ProgressionManager.Instance.ClaimWeeklyItemsMission(),"Item reward");
                }
                Debug.Log("[FlowCheck] PASS " + id);
                if(CollectionOnly)
                {
                    room=30;
                    GameObject.Find("MainMenuBtn").GetComponent<Button>().onClick.Invoke();
                    return;
                }
                room++;
                if(room==25)
                {
                    Require(!GameObject.Find("NextLevelBtn"),"Final Next visible");
                    GameObject.Find("ReplayBtn").GetComponent<Button>().onClick.Invoke();
                    return;
                }
                GameObject.Find("NextLevelBtn").GetComponent<Button>().onClick.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                Finish(1);
            }
        }

        static void Finish(int code)
        {
            SessionState.EraseBool(Key);
            SessionState.EraseBool(Key+".Collection");
            EditorApplication.update -= Tick;
            EditorApplication.Exit(code);
        }
    }
}
