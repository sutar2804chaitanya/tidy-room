using System;
using System.Collections.Generic;
using Core.Audio;
using Core.DragDrop;
using Core.Services;
using Core.VFX;
using TidyRoom.Data;
using TidyRoom.UI;
using UnityEngine;

namespace TidyRoom.Gameplay
{
    /// <summary>
    /// Connects all gameplay systems for a single level:
    /// - Spawns items from LevelData
    /// - Tracks progress & stains
    /// - Runs hints, scoring, optional pet, analytics, and saving
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        [Header("Level Config")]
        public LevelData currentLevel;
        public bool timedModeEnabled;
        [SerializeField] Color contactShadow = new Color(.29f,.13f,.075f,.34f);
        public int AwardedCoins { get; private set; }
        public RoomComesAlive FinishedRoom { get; private set; }
        public bool HasBin => dustbins.Count!=0;
        public bool HasKeepsake => hiddenStoryFound;
        public int ItemsPlaced => placedItemsCount;
        public int TotalItems => items.Count;
        private readonly HashSet<string> counted = new HashSet<string>();

        [Header("Optional References")]
        [SerializeField] private HintSystem hintSystem;
        [SerializeField] private GentlePetController petController;
        [SerializeField] private BeforeAfterController beforeAfterController;
        [SerializeField] private Sprite dustbinSprite;
        [SerializeField] private AudioClip placeSfx;
        [SerializeField] private AudioClip rejectSfx;
        [SerializeField] private AudioClip winSfx;
        [SerializeField] private AudioClip pickSfx;

        public event Action<int, int> OnProgressChanged;
        public event Action<int, int, int, int, int> OnGoalsUpdated;
        public event Action<string> OnStatusMessage;
        public event Action<LevelScoreResult> OnLevelFinished;
        public event Action OnLevelFailed;
        public event Action<DraggableItem2D> OnItemSelected;
        public event Action<float> OnTimerUpdated;

        private readonly List<DraggableItem2D> items = new List<DraggableItem2D>();
        private readonly Queue<DraggableItem2D> trayQueue = new Queue<DraggableItem2D>();
        private const int MaxVisibleTrayItems = 6;
        private readonly List<StainCleaner> stains = new List<StainCleaner>();
        private readonly List<HiddenStoryItem> hiddenItems = new List<HiddenStoryItem>();
        private readonly List<DustbinController> dustbins = new List<DustbinController>();
        private readonly Stack<DraggableItem2D> placementHistory = new Stack<DraggableItem2D>();
        private readonly ScoringSystem scoringSystem = new ScoringSystem();

        private IAnalyticsService analyticsService;
        private DraggableItem2D selectedItem;
        private TutorialHandPointer handPointer;

        private int placedItemsCount;
        private int cleanedStainsCount;
        private int mistakeCount;
        private int hintsUsedCount;
        private int streakCount;
        private float lastInteractionTime;
        private bool idleWiggleShown;
        private bool hiddenStoryFound;
        private bool levelFinished;
        private bool isPaused;
        private float remainingTime;

        private byte[] beforePhoto;
        private readonly SpriteRenderer[] sockets = new SpriteRenderer[MaxVisibleTrayItems];
        private Core.CameraTools.CameraController2D layout;
        private TidyRoom.UI.GameHUD hud;
        private readonly List<DropZone2D> zones = new List<DropZone2D>();

        private void LayoutTray()
        {
            for (int i = 0; i < sockets.Length; i++)
                sockets[i].transform.position = new Vector3(i - 2.5f, layout.TrayY, .5f);
            foreach (var item in items) item.SetTrayHeight(layout.TrayY);
        }

        void OnDestroy()
        {
            if (layout) layout.LayoutChanged -= LayoutTray;
            foreach(var item in items) if(item)
            {
                item.OnSelected-=HandleItemSelected;
                item.OnPlaced-=HandleItemPlaced;
                item.OnRejected-=HandleItemRejected;
            }
            foreach(var stain in stains) if(stain) stain.OnCleaned-=HandleStainCleaned;
            foreach(var hidden in hiddenItems) if(hidden) hidden.OnFound-=HandleHiddenStoryItemFound;
            foreach(var bin in dustbins) if(bin) bin.OnEmptied-=HandleDustbinEmptied;
        }

        readonly Dictionary<string,Component> identities=new Dictionary<string,Component>();
        bool initialized;
        IEnumerable<T> InRoom<T>() where T:Component
        {
            foreach(var obj in FindObjectsByType<T>(FindObjectsInactive.Include))
                if(obj.gameObject.scene==gameObject.scene) yield return obj;
        }

        bool Register(string key,Component source)
        {
            if(identities.TryAdd(key,source)) return true;
            var other=identities[key];
            if(source!=this || other==this)
                Debug.LogError($"[Placement] {gameObject.scene.name}/{currentLevel.name} duplicate {key}: {other.name} ({other.GetEntityId()}) and {source.name} ({source.GetEntityId()}) at {source.transform.position}. Existing objects retained.",source);
            return false;
        }

        private void Awake()
        {
            foreach(var other in InRoom<LevelManager>())
                if(other!=this && other.initialized)
                {
                    Debug.LogError($"[Placement] Duplicate managers in {gameObject.scene.name}: {other.GetEntityId()} and {GetEntityId()}. Skipping second initialization.",this);
                    enabled=false;
                    return;
                }
            initialized=true;
            Application.targetFrameRate = 60;
            DraggableItem2D.InputLocked = false;
            Core.CameraTools.CameraController2D.IsDraggingItem = false;
            analyticsService = new MockAnalyticsService();

            if (LevelSessionContext.SelectedLevel != null)
            {
                currentLevel = LevelSessionContext.SelectedLevel;
                timedModeEnabled = LevelSessionContext.TimedMode;
            }

            if (currentLevel != null)
            {
                foreach(var z in InRoom<DropZone2D>()) Register("zone/"+z.zoneId,z);
                foreach(var p in InRoom<DraggableItem2D>()) Register("item/"+p.itemId,p);
                foreach(var p in InRoom<HiddenStoryItem>()) Register("item/"+p.storyId,p);
                foreach(var stain in InRoom<StainCleaner>()) Register(stain.name,stain);
                SpawnBackgroundsFromLevelData(currentLevel);
                SpawnZonesFromLevelData(currentLevel);
                SpawnStainsFromLevelData(currentLevel);
                SpawnItemsFromLevelData(currentLevel);
            }

        }

        private void Start()
        {
            JuiceEffects.Prepare(gameObject,PlaceholderSpriteFactory.GetSparkleSprite(),RoomSprites.Halo);
            hud = FindAnyObjectByType<GameHUD>();
            layout = Camera.main.GetComponent<Core.CameraTools.CameraController2D>();
            zones.AddRange(InRoom<DropZone2D>());
            items.AddRange(InRoom<DraggableItem2D>());
            stains.AddRange(InRoom<StainCleaner>());
            hiddenItems.AddRange(InRoom<HiddenStoryItem>());
            dustbins.AddRange(InRoom<DustbinController>());

            float playWidth=layout ? layout.PlayWidth : Camera.main.orthographicSize*2*Camera.main.aspect;
            var roomSlots=new List<Rect>();
            PackingGrid shared=null;
            if(currentLevel && currentLevel.UsesRoomGrid)
            {
                var dimensions=currentLevel.roomGrid;
                if(dimensions.x<=0 || dimensions.y<=0) dimensions=new Vector2Int(9,8);
                var extent=(Vector2)dimensions*(playWidth/dimensions.x);
                shared=new PackingGrid(new Rect(-extent*.5f,extent),dimensions);
            }
            zones.Sort((a,b)=>string.CompareOrdinal(a.zoneId,b.zoneId));
            foreach(var zone in zones)
            {
                if(shared!=null) zone.Grid=shared;
                float width=0;
                int capacity=0;
                foreach(var item in items)
                {
                    if(!item.validZoneIds.Contains(zone.zoneId)) continue;
                    var size=item.GetComponent<SpriteRenderer>().bounds.size;
                    width=Mathf.Max(width,Mathf.Max(size.x,size.y));
                    capacity++;
                }
                var surface=currentLevel ? PlacementGeometry.Lookup(currentLevel.number,zone.zoneId) : null;
                // Only legacy/custom rooms without painted geometry need square packing.
                if(capacity>0 && (surface?.lines?.Length??0)==0) zone.PlanSlots(roomSlots,width,capacity,playWidth);
                zone.BindSupport(surface,new Rect(-playWidth/2,-playWidth/2,playWidth,playWidth));
            }

            foreach (DraggableItem2D item in items)
            {
                item.Zones = zones;
                item.ContactShadow = contactShadow;
                item.OnSelected += HandleItemSelected;
                item.OnPlaced += HandleItemPlaced;
                item.OnRejected += HandleItemRejected;
            }

            items.Sort((a,b) => a.transform.position.y != b.transform.position.y
                ? b.transform.position.y.CompareTo(a.transform.position.y)
                : a.transform.position.x.CompareTo(b.transform.position.x));
            InitializeItemTrayQueue();
            for (int i = 0; i < MaxVisibleTrayItems; i++)
            {
                var socket = new GameObject("Tray socket").AddComponent<SpriteRenderer>();
                sockets[i] = socket;
                socket.sprite = PlaceholderSpriteFactory.GetCircleSprite();
                socket.transform.position = new Vector3(i - 2.5f, -3.58f, .5f);
                socket.transform.localScale = Vector3.one * (.96f / socket.sprite.bounds.size.x);
                socket.color = new Color(1f, .94f, .82f, .88f);
                socket.sortingOrder = 6;
            }
            if (layout)
            {
                layout.LayoutChanged += LayoutTray;
                LayoutTray();
            }

            foreach (StainCleaner stain in stains)
            {
                stain.OnCleaned += HandleStainCleaned;
            }

            foreach (HiddenStoryItem hidden in hiddenItems)
            {
                hidden.OnFound += HandleHiddenStoryItemFound;
            }

            foreach (DustbinController bin in dustbins)
            {
                bin.OnEmptied += HandleDustbinEmptied;
            }

            string levelId = currentLevel != null ? currentLevel.levelId : "level_custom";
            analyticsService.LogLevelStart(levelId);

            if (hintSystem != null)
            {
                hintSystem.Initialize(levelId, analyticsService, zones);
            }

            if (petController != null)
            {
                petController.Initialize(items);
            }

            if (timedModeEnabled && currentLevel != null)
            {
                remainingTime = currentLevel.timedModeSeconds;
            }

            var decor=FindAnyObjectByType<RoomDecorDisplay>();
            if (decor) decor.Initialize(levelId,dustbins.Exists(b=>b.transform.position.x>0),
                zones.Exists(z=>z.zoneId=="tub"),currentLevel ? currentLevel.posterAnchor : Vector2.up);
            FinishedRoom=GetComponent<RoomComesAlive>() ?? gameObject.AddComponent<RoomComesAlive>();
            FinishedRoom.Initialize(decor,items,zones,currentLevel ? currentLevel.number : 0);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            PlacementAudit.Validate(this,false);
#endif
            if (Camera.main && currentLevel)
            {
                try { beforePhoto = RoomPhotos.Capture(); }
                catch (Exception ex) { Debug.LogWarning("Room photo unavailable. "+ex.Message); }
            }
            lastInteractionTime = Time.time;
            if(hud && currentLevel && ProgressionManager.Instance && !LevelSessionContext.IsDailyChallenge)
                hud.gameObject.AddComponent<PipGuide>().Begin(this);

            NotifyProgress();
            PromptOrder();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && !levelFinished)
            {
                hud?.HandleBack();
                return;
            }

            if (levelFinished || isPaused) return;

            if (GuidedHints && !idleWiggleShown && Time.time - lastInteractionTime >= 6f)
            {
                idleWiggleShown = true;
                WiggleFirstUnplacedItem();
            }

            if (!timedModeEnabled) return;

            remainingTime = Mathf.Max(0f, remainingTime - Time.deltaTime);
            OnTimerUpdated?.Invoke(remainingTime);

            if (remainingTime <= 0f)
            {
                levelFinished = true;
                DraggableItem2D.InputLocked = true;
                selectedItem?.CancelDrag();
                handPointer?.Hide();
                hintSystem?.ClearHint();
                AudioManager.Instance?.TimeUp();
                OnStatusMessage?.Invoke("Time's up! Want to try again?");
                TidyRoom.UI.CatMascotController.Instance?.React("So close!",3);
                OnLevelFailed?.Invoke();
            }
        }

        private bool GuidedHints => !ProgressionManager.Instance || ProgressionManager.Instance.Data.hintsEnabled;
        private void WiggleFirstUnplacedItem()
        {
            foreach (DraggableItem2D item in items)
            {
                if (item != null && item.isActiveAndEnabled && !item.IsPlaced)
                {
                    item.WiggleHint();
                    return;
                }
            }
        }

        private void RegisterInteraction()
        {
            lastInteractionTime = Time.time;
            idleWiggleShown = false;
        }

        public void SetPaused(bool paused)
        {
            if (levelFinished) return;
            if (paused)
            {
                handPointer?.Hide();
                selectedItem?.CancelDrag();
            }
            isPaused = paused;
            DraggableItem2D.InputLocked = paused;
        }

        public void UndoLastPlacement()
        {
            if (levelFinished || isPaused || Core.CameraTools.CameraController2D.IsDraggingItem || placementHistory.Count == 0)
            {
                OnStatusMessage?.Invoke("Nothing to undo.");
                return;
            }

            DraggableItem2D last = placementHistory.Pop();
            if (last == null || !last.IsPlaced) return;

            DropZone2D prevZone = last.PlacedZone;
            last.UndoPlacement();
            // Preserve the designed order when a placement is undone.
            InitializeItemTrayQueue();
            placedItemsCount = Mathf.Max(0, placedItemsCount - 1);

            if (prevZone != null)
            {
                DustbinController bin = prevZone.GetComponent<DustbinController>();
                bin?.UnregisterTrashAdded();
            }

            AudioManager.Instance?.PlaySFX(rejectSfx);
            OnStatusMessage?.Invoke($"Returned {last.displayName}.");
            PromptOrder();
            NotifyProgress();
        }

        public void RotateSelectedItem()
        {
            if (selectedItem != null && !selectedItem.IsPlaced)
            {
                selectedItem.Rotate90();
            }
        }

        public void RequestHint()
        {
            if (hintSystem == null || levelFinished || isPaused) return;
            RegisterInteraction();

            var next=NextRequired;
            if (!next)
            {
                OnStatusMessage?.Invoke("Rub each mark until it disappears.");
                ShowStainScrubPrompt();
                return;
            }
            if (next.FreePlacement)
            {
                OnStatusMessage?.Invoke("Decorate anywhere in the room!");
                next.WiggleHint();
                return;
            }
            if (next.NeedsTurn)
            {
                HandleItemSelected(next);
                next.WiggleHint();
                return;
            }
            var pm=ProgressionManager.Instance;
            bool free=pm && !pm.Data.freeHintUsed;
            if (pm && !pm.UseHint())
            {
                OnStatusMessage?.Invoke("A hint costs 20 coins.");
                return;
            }

            if(!free) hintsUsedCount++;
            hintSystem.RequestHint(next, msg =>
            {
                OnStatusMessage?.Invoke(msg);
                ShowGuidedHandHint();
            });
        }

        public bool WelcomeGift {get;private set;}
        public bool GuidePaused => isPaused || levelFinished;
        public int Scrubbed => cleanedStainsCount;
        public StainCleaner FirstStain => stains.Find(s=>s && !s.IsCleaned);
        public bool ShowingHand => handPointer && handPointer.gameObject.activeInHierarchy;
        public void StopGuide() => handPointer?.Hide();
        public void GuideScrub() => ShowStainScrubPrompt();
        public Vector3 GuideTarget(DraggableItem2D item)
        {
            if(item.validZoneIds.Count>0)
                foreach(var zone in zones)
                    if(zone.zoneId==(item.SuggestedZoneId??item.validZoneIds[0])) return zone.Aim(item,out _);
            return item.transform.position;
        }
        public void GuideDrag() => ShowGuidedHandHint(true);

        private void ShowGuidedHandHint(bool teaching=false)
        {
            if (handPointer == null)
            {
                handPointer = new GameObject("TutorialHandPointer").AddComponent<TutorialHandPointer>();
            }

            foreach (DraggableItem2D item in items)
            {
                if (item == null || !item.isActiveAndEnabled || item.IsPlaced || item.validZoneIds.Count == 0) continue;
                string targetId = item.SuggestedZoneId ?? item.validZoneIds[0];
                foreach (DropZone2D zone in zones)
                {
                    if (zone.zoneId == targetId)
                    {
                        var goal=zone.Aim(item,out _);
                        if(teaching) zone.HintGlow(goal);
                        handPointer.ShowGlide(item.transform.position, goal, 2);
                        return;
                    }
                }
            }
        }

        public void MarkHiddenStoryFound(string storyId, string snippet = "")
        {
            hiddenStoryFound = true;
            if (ProgressionManager.Instance != null)
            {
                string title = currentLevel != null ? currentLevel.levelTitle : "Room";
                ProgressionManager.Instance.UnlockStory(storyId, title, snippet);
            }
            OnStatusMessage?.Invoke("Hidden memory found!");
            NotifyProgress();
        }

        private void SpawnBackgroundsFromLevelData(LevelData data)
        {
            if (Camera.main != null)
            {
                Camera.main.backgroundColor = data.roomBackgroundColor;
            }

            if (beforeAfterController == null)
            {
                beforeAfterController = FindAnyObjectByType<BeforeAfterController>();
                if (beforeAfterController == null)
                {
                    GameObject ctrlGo = new GameObject("BeforeAfterController");
                    beforeAfterController = ctrlGo.AddComponent<BeforeAfterController>();
                }
            }

            Color messyTint = data.backgroundMessy == data.backgroundClean && data.backgroundMessy != null
                ? new Color(0.84f, 0.80f, 0.76f)
                : data.roomBackgroundColor;
            SpriteRenderer messyRenderer = CreateBackgroundRenderer("RoomBackground_Messy", data.backgroundMessy, messyTint, RoomOrder.Messy);
            Color cleanTint = data.backgroundClean != null
                ? Color.white
                : Color.Lerp(data.roomBackgroundColor, Color.white, 0.35f);
            SpriteRenderer cleanRenderer = CreateBackgroundRenderer("RoomBackground_Clean", data.backgroundClean, cleanTint, RoomOrder.Clean);

            beforeAfterController.SetRenderers(messyRenderer, cleanRenderer);
            beforeAfterController.BindForeground(data.number);
            beforeAfterController.SetReveal(0f);
        }

        private SpriteRenderer CreateBackgroundRenderer(string objName, Sprite sprite, Color tint, int sortingOrder)
        {
            GameObject go = new GameObject(objName);
            go.transform.position = new Vector3(0f, 0f, 5f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite != null ? sprite : PlaceholderSpriteFactory.GetSquareSprite();
            sr.color = tint;
            sr.sortingOrder = sortingOrder;

            if (sprite == null)
            {
                go.transform.localScale = new Vector3(7f, 12f, 1f);
            }
            else
            {
                float targetHeight = 11.2f;
                float targetWidth = 6.5f;
                Vector2 spriteSize = sprite.bounds.size;
                if (spriteSize.x > 0.01f && spriteSize.y > 0.01f)
                {
                    float scale = Mathf.Max(targetWidth / spriteSize.x, targetHeight / spriteSize.y);
                    go.transform.localScale = new Vector3(scale, scale, 1f);
                }
            }

            return sr;
        }

        private void SpawnZonesFromLevelData(LevelData data)
        {
            foreach (DropZoneData zoneData in data.zones)
            {
                if (!data.items.Exists(i=>i.validZoneIds.Contains(zoneData.zoneId))) continue;
                if(!Register("zone/"+zoneData.zoneId,this)) continue;
                GameObject go = new GameObject($"Zone_{zoneData.zoneId}");
                go.transform.position = new Vector3(zoneData.position.x, zoneData.position.y, 1f);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = zoneData.isDustbin ? RoomSprites.Get(Prop.Bin) : PlaceholderSpriteFactory.GetSquareSprite();
                sr.sortingOrder = zoneData.isDustbin ? RoomOrder.Bin : 0;

                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = true;

                DropZone2D zone = go.AddComponent<DropZone2D>();
                zone.snapRadius = zoneData.snapRadius;
                float idleAlpha = zoneData.isDustbin ? 1f : 0f;
                Color zoneColor = zoneData.isDustbin ? Color.white : zoneData.placeholderColor;
                zone.Configure(zoneData.zoneId, zoneData.label, zoneData.size, zoneColor, sr, idleAlpha, zoneData.behavior, zoneData.customSlots);
                if(zoneData.gridSize.x>0 && zoneData.gridSize.y>0)
                    zone.Grid=new PackingGrid(zone.Bounds,zoneData.gridSize);


                if (zoneData.isDustbin)
                {
                    RoomSprites.Shadow(go.transform, 1.15f,.32f,-.37f,1);
                    go.AddComponent<DustbinController>();
                }
            }
        }

        private void SpawnStainsFromLevelData(LevelData data)
        {
            int index=0;
            foreach (StainData stainData in data.stains)
            {
                if(!Register("Stain_"+stainData.stainId,this)) continue;
                GameObject go = new GameObject($"Stain_{stainData.stainId}");
                go.transform.position = new Vector3(stainData.position.x, stainData.position.y, 0.2f);
                go.transform.localScale = new Vector3(stainData.size.x, stainData.size.y, 1f);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                bool dust = data.number!=3 && data.number!=22 && index++%2==1;
                sr.sprite = RoomSprites.Get(dust ? Prop.Dust : Prop.Mud);
                sr.color = Color.white;
                sr.sortingOrder = RoomOrder.Stains;
                RoomSprites.Shadow(go.transform, 1.23f, .36f, dust ? -.26f : -.15f, 19);

                var touch = go.AddComponent<BoxCollider2D>();
                touch.size = new Vector2(1.14f,1.12f);
                StainCleaner cleaner = go.AddComponent<StainCleaner>();
                cleaner.SetBaseColor(sr.color);
            }
        }

        private void SpawnItemsFromLevelData(LevelData data)
        {
            if (Camera.main != null)
            {
                Camera.main.backgroundColor = data.roomBackgroundColor;
            }

            foreach (RoomItemData itemData in data.items)
            {
                if(!Register("item/"+itemData.itemId,this)) continue;
                GameObject go = new GameObject($"Item_{itemData.itemId}");
                go.transform.position = new Vector3(itemData.startPosition.x, itemData.startPosition.y, 0f);
                go.transform.localScale = new Vector3(itemData.itemSize.x, itemData.itemSize.y, 1f);
                go.transform.rotation = Quaternion.Euler(0f, 0f, itemData.isHiddenStoryItem ? itemData.startRotationZ : 0f);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = itemData.sprite != null ? itemData.sprite : PlaceholderSpriteFactory.GetSquareSprite();
                sr.color = itemData.sprite != null ? Color.white : itemData.placeholderColor;
                sr.sortingOrder = itemData.isHiddenStoryItem ? RoomOrder.Memory : RoomOrder.Tray;

                if (itemData.sprite != null && sr.sprite.bounds.size.x > 0.01f && sr.sprite.bounds.size.y > 0.01f)
                {
                    float maxDim = Mathf.Min(0.78f, Mathf.Max(itemData.itemSize.x, itemData.itemSize.y));
                    float spriteMax = Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y);
                    float s = maxDim / spriteMax;
                    go.transform.localScale = new Vector3(s, s, 1f);
                }

                go.AddComponent<BoxCollider2D>();

                if (itemData.isHiddenStoryItem)
                {
                    var touch=go.GetComponent<BoxCollider2D>();
                    touch.size = new Vector2(.84f/go.transform.localScale.x,.84f/go.transform.localScale.y);
                    HiddenStoryItem hidden = go.AddComponent<HiddenStoryItem>();
                    hidden.Configure(itemData.itemId, itemData.storySnippet);
                }
                else
                {
                    DraggableItem2D draggable = go.AddComponent<DraggableItem2D>();
                    draggable.Category=itemData.category;
                    var clue=data.clues?.Find(entry=>entry.targetItemId==itemData.itemId);
                    draggable.SuggestedZoneId=clue?.preferredZoneId ?? itemData.validZoneIds[0];
                    var target=data.zones.Find(z=>z.zoneId==draggable.SuggestedZoneId);
                    string category=itemData.category==ItemCategory.ArtSupplies ? "Art supplies" :
                        itemData.category==ItemCategory.Decor ? itemData.displayName : itemData.category.ToString();
                    var support=PlacementGeometry.Lookup(data.number,target.zoneId);
                    var row=support?.lines==null ? null : System.Array.Find(support.lines,l=>l.Allows(sr.sprite.name));
                    string label=string.IsNullOrEmpty(row?.label) ? target.label : row.label;
                    draggable.CategoryHint = $"{category}   /   {label}";
                    draggable.FreePlacement = data.UsesRoomGrid;
                    if (data.Ordered) draggable.CanPlace = () => AcceptsNext(draggable);
                    draggable.FoldedSprite = itemData.foldedSprite;
                    draggable.FoldOnPlacement = itemData.category == ItemCategory.Clothes;
                    draggable.Initialize(itemData.itemId, itemData.displayName, itemData.validZoneIds, itemData.allowRotation);
                    draggable.SetFootprint(itemData.footprint);
                    if (itemData.allowRotation && target.gridSize==Vector2Int.zero && !draggable.FreePlacement)
                        draggable.StartSideways();
                }
            }
        }

        private void HandleHiddenStoryItemFound(HiddenStoryItem hidden)
        {
            AudioManager.Instance?.PlaySFX(placeSfx);
            HapticManager.LightImpact();
            JuiceEffects.SpawnSparkles(hidden.transform.position,RoomArt.Gold);
            MarkHiddenStoryFound(hidden.storyId, hidden.storySnippet);
            if (!string.IsNullOrEmpty(hidden.storySnippet))
            {
                OnStatusMessage?.Invoke($"Memory: {hidden.storySnippet}");
            }
        }

        private void HandleDustbinEmptied(DustbinController bin)
        {
            AudioManager.Instance?.PlaySFX(placeSfx);
            OnStatusMessage?.Invoke("Dustbin emptied!");
            NotifyProgress();
            CheckCompletion();
        }

        private void InitializeItemTrayQueue()
        {
            trayQueue.Clear();
            int visible = 0;
            foreach (DraggableItem2D item in items)
            {
                if (item == null || item.IsPlaced) continue;
                if (visible < MaxVisibleTrayItems)
                {
                    item.gameObject.SetActive(true);
                    item.SetTraySlot(visible++);
                }
                else
                {
                    item.gameObject.SetActive(false);
                    trayQueue.Enqueue(item);
                }
            }
        }

        private void RevealNextQueuedItem(int slot)
        {
            while (trayQueue.Count > 0)
            {
                DraggableItem2D next = trayQueue.Dequeue();
                if (next != null && !next.IsPlaced)
                {
                    next.gameObject.SetActive(true);
                    next.SetTraySlot(slot);
                    JuiceEffects.SpawnSparkles(next.transform.position,Color.white,4);
                    return;
                }
            }
        }

        public DraggableItem2D NextRequired => items.Find(i => !i.IsPlaced);

        private bool AcceptsNext(DraggableItem2D item)
        {
            var expected = NextRequired;
            if (expected==item) return true;
            return expected && expected.OriginalArt==item.OriginalArt && expected.validZoneIds[0]==item.validZoneIds[0];
        }

        private void CommitOrder(DraggableItem2D item)
        {
            var expected=items.Find(i=>!i.IsPlaced || i==item);
            if(expected==item) return;
            // Identical copies in the queue are interchangeable. Move the
            // chosen copy into the expected position before advancing.
            int a=items.IndexOf(expected), b=items.IndexOf(item);
            items[a]=item;
            items[b]=expected;
        }

        private void PromptOrder()
        {
            var next = NextRequired;
            if (next != null && currentLevel != null && currentLevel.Ordered)
                OnStatusMessage?.Invoke($"{currentLevel.mechanicTag}   /   Next: {next.displayName}");
        }

        private void HandleItemSelected(DraggableItem2D item)
        {
            selectedItem = item;
            hintSystem?.ClearHint();
            handPointer?.Hide();
            AudioManager.Instance?.PlaySFX(pickSfx);
            RegisterInteraction();
            OnItemSelected?.Invoke(item);
            if (item != null && item.validZoneIds.Count > 0)
            {
                OnStatusMessage?.Invoke(item.NeedsTurn ? "Tap Rotate to straighten the remote." : item.FreePlacement ? "Decorate anywhere in the room!" : item.CategoryHint);
            }
        }

        private void HandleItemPlaced(DraggableItem2D item, DropZone2D zone)
        {
            if(currentLevel && currentLevel.Ordered) CommitOrder(item);
            RegisterInteraction();
            placedItemsCount++;
            streakCount++;
            placementHistory.Push(item);
            AudioManager.Instance?.PlaySFX(placeSfx);


            string comboMsg = streakCount % 3 == 0 ? " Great!" : "";
            DustbinController bin = zone.GetComponent<DustbinController>();
            if (bin != null)
            {
                bin.RegisterTrashAdded(item);
                OnStatusMessage?.Invoke($"Tossed {item.displayName}!{comboMsg}");
            }
            else if (zone.behavior == ZoneBehavior.Container)
            {
                OnStatusMessage?.Invoke($"Tucked {item.displayName} into {zone.label}!{comboMsg}");
            }
            else
            {
                OnStatusMessage?.Invoke($"Placed {item.displayName}!{comboMsg}");
            }

            TidyRoom.UI.CatMascotController.Instance?.React(streakCount % 3 == 0 ? "Great!" : "Lovely!");
            if (counted.Add(item.itemId)) ProgressionManager.Instance?.IncrementWeeklyItemsCleaned(1);
            selectedItem = null;
            OnItemSelected?.Invoke(null);
            RevealNextQueuedItem(item.TraySlot);
            PromptOrder();
            NotifyProgress();
            CheckCompletion();
        }

        private void HandleItemRejected(DraggableItem2D item)
        {
            RegisterInteraction();
            mistakeCount++;
            streakCount = 0;
            AudioManager.Instance?.PlaySFX(rejectSfx);
            OnStatusMessage?.Invoke(item.NeedsTurn ? "Tap Rotate, then drag the remote to the table." : $"Try another spot for {item.displayName}.");
            TidyRoom.UI.CatMascotController.Instance?.React("Try again!",2);
            PromptOrder();
        }

        private void HandleStainCleaned(StainCleaner stain)
        {
            cleanedStainsCount++;
            AudioManager.Instance?.Clean();
            JuiceEffects.Puff(stain.transform.position);
            JuiceEffects.SpawnSparkles(stain.transform.position,new Color(.55f,.92f,1f));
            HapticManager.LightImpact();
            OnStatusMessage?.Invoke("Sparkling clean!");
            TidyRoom.UI.CatMascotController.Instance?.React("So shiny!");
            ProgressionManager.Instance?.IncrementWeeklyItemsCleaned(1);
            NotifyProgress();
            CheckCompletion();
        }

        private int CountPendingDustbins()
        {
            int pending = 0;
            foreach (DustbinController bin in dustbins)
            {
                if (bin != null && bin.NeedsEmptying)
                {
                    pending++;
                }
            }
            return pending;
        }

        private void NotifyProgress()
        {
            int pendingBins = CountPendingDustbins();
            int done = placedItemsCount + cleanedStainsCount;
            int total = items.Count + stains.Count;
            if (currentLevel && done>0 && total>0 && !LevelSessionContext.IsDailyChallenge)
                ProgressionManager.Instance?.RecordAttempt(currentLevel.levelId,done/(float)total);
            OnProgressChanged?.Invoke(done, total);
            OnGoalsUpdated?.Invoke(placedItemsCount, items.Count, cleanedStainsCount, stains.Count, pendingBins);
        }

        private void ShowStainScrubPrompt()
        {
            if (handPointer == null)
            {
                handPointer = new GameObject("TutorialHandPointer").AddComponent<TutorialHandPointer>();
            }
            foreach (StainCleaner st in stains)
            {
                if (st != null && !st.IsCleaned)
                {
                    Vector3 p = st.transform.position;
                    handPointer.ShowGlide(p + new Vector3(-0.5f, 0f, 0f), p + new Vector3(0.5f, 0f, 0f), 4);
                    return;
                }
            }
        }


        private void CheckCompletion()
        {
            if (levelFinished) return;

            int done = placedItemsCount + cleanedStainsCount;
            int total = items.Count + stains.Count;

            if (placedItemsCount==items.Count && cleanedStainsCount<stains.Count)
            {
                OnStatusMessage?.Invoke("Rub the marks to clean them.");
                CatMascotController.Instance?.React("Scrub scrub!");
                if (GuidedHints) ShowStainScrubPrompt();
                return;
            }

            if (total == 0 || done != total) return;

            // Per GAME_SPEC.md: win = all items placed AND all stains cleaned.
            // Dustbins auto-empty on completion.
            levelFinished = true;
            DraggableItem2D.InputLocked = true;
            handPointer?.Hide();
            foreach (var socket in sockets) socket.enabled=false;
            foreach (var memory in hiddenItems) memory.gameObject.SetActive(false);
            foreach (var zone in zones) zone.Finish();
            foreach (var bin in dustbins) bin.Empty();
            AudioManager.Instance?.PlaySFX(winSfx);
            JuiceEffects.SpawnConfetti(Vector3.up);
            TidyRoom.UI.CatMascotController.Instance?.React("Spotless!");

            List<ClueEntry> clues = currentLevel != null ? currentLevel.clues : new List<ClueEntry>();
            LevelScoreResult result = scoringSystem.Evaluate(items, clues, hiddenStoryFound, mistakeCount, hintsUsedCount);

            string levelId = currentLevel != null ? currentLevel.levelId : "level_custom";
            int coinReward = currentLevel != null ? currentLevel.coinReward : 50;

            bool daily = LevelSessionContext.IsDailyChallenge;
            var progress = ProgressionManager.Instance;
            if (daily)
            {
                coinReward = progress ? progress.CompleteDaily(LevelSessionContext.DailyKey,
                    DailyChallengeManager.Instance ? DailyChallengeManager.Instance.BonusCoinReward : 75) : 0;
            }
            AwardedCoins = coinReward;
            analyticsService.LogLevelComplete(levelId, result.stars, result.totalScore);
            if (progress && !daily)
            {
                if (!progress.IsLevelCompleted(levelId)) TidyRoom.UI.LevelSelectUI.RememberWin(levelId);
                var arrangement=new RoomArrangement();
                foreach(var item in items) arrangement.pieces.Add(item.Snapshot);
                arrangement.pieces.Sort((a,b)=>string.CompareOrdinal(a.itemId,b.itemId));
                if(currentLevel && currentLevel.number==1)
                {
                    progress.Data.guideStep=6;
                    if(!progress.Data.welcomeClaimed)
                    {
                        progress.Data.welcomeClaimed=WelcomeGift=true;
                        progress.Data.coins+=50;
                    }
                }
                progress.RecordLevelComplete(levelId, result.stars, result.totalScore, coinReward,arrangement);
            }

            if (hud) hud.gameObject.SetActive(false);
            if (petController) petController.enabled=false;
            StartCoroutine(ShowWin(result));
        }

        private System.Collections.IEnumerator ShowWin(LevelScoreResult result)
        {
            yield return FinishedRoom.WarmUp(beforeAfterController);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            PlacementAudit.Validate(this,true);
#endif
            try { if (currentLevel != null && beforePhoto != null) RoomPhotos.Save(currentLevel.number, beforePhoto); }
            catch (Exception e) { Debug.LogWarning(e.Message); }
            beforePhoto=null;
            OnLevelFinished?.Invoke(result);
        }
    }
}
