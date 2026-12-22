using System;
using System.Collections.Generic;
using Core.Audio;
using Core.DragDrop;
using Core.Services;
using Core.VFX;
using TidyRoom.Data;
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
        public int AwardedCoins { get; private set; }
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

        private IAdsService adsService;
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

        private void Awake()
        {
            DraggableItem2D.InputLocked = false;
            Core.CameraTools.CameraController2D.IsDraggingItem = false;
            adsService = new MockAdsService();
            analyticsService = new MockAnalyticsService();

            if (LevelSessionContext.SelectedLevel != null)
            {
                currentLevel = LevelSessionContext.SelectedLevel;
                timedModeEnabled = LevelSessionContext.TimedMode;
            }

            if (currentLevel != null)
            {
                SpawnBackgroundsFromLevelData(currentLevel);

                if (FindObjectsByType<DropZone2D>(FindObjectsSortMode.None).Length == 0)
                {
                    SpawnZonesFromLevelData(currentLevel);
                }

                if (FindObjectsByType<StainCleaner>(FindObjectsSortMode.None).Length == 0)
                {
                    SpawnStainsFromLevelData(currentLevel);
                }

                if (FindObjectsByType<DraggableItem2D>(FindObjectsSortMode.None).Length == 0)
                {
                    SpawnItemsFromLevelData(currentLevel);
                }
            }

        }

        private void Start()
        {
            // Gather items, stains, hidden story items, and dustbins in the scene
            items.AddRange(FindObjectsByType<DraggableItem2D>(FindObjectsSortMode.None));
            stains.AddRange(FindObjectsByType<StainCleaner>(FindObjectsSortMode.None));
            hiddenItems.AddRange(FindObjectsByType<HiddenStoryItem>(FindObjectsSortMode.None));
            dustbins.AddRange(FindObjectsByType<DustbinController>(FindObjectsSortMode.None));

            foreach (DraggableItem2D item in items)
            {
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
                socket.sprite = PlaceholderSpriteFactory.GetCircleSprite();
                socket.transform.position = new Vector3(i - 2.5f, -3.58f, .5f);
                socket.transform.localScale = Vector3.one * (.96f / socket.sprite.bounds.size.x);
                socket.color = new Color(1f, .94f, .82f, .88f);
                socket.sortingOrder = 6;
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
                hintSystem.Initialize(levelId, adsService, analyticsService);
            }

            if (petController != null)
            {
                petController.Initialize(items);
            }

            if (timedModeEnabled && currentLevel != null)
            {
                remainingTime = currentLevel.timedModeSeconds;
            }

            if (Camera.main != null) beforePhoto = RoomPhotos.Capture();
            lastInteractionTime = Time.time;
            if (levelId == "level_01_bedroom")
            {
                ShowGuidedHandHint();
            }

            NotifyProgress();
            PromptOrder();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && !levelFinished)
            {
                FindFirstObjectByType<TidyRoom.UI.GameHUD>()?.HandleBack();
                return;
            }

            if (levelFinished || isPaused) return;

            if (!idleWiggleShown && Time.time - lastInteractionTime >= 6f)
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
                AudioManager.Instance?.PlaySFX(rejectSfx);
                OnStatusMessage?.Invoke("Time's up! Want to try again?");
                TidyRoom.UI.CatMascotController.Instance?.React("So close!",3);
                OnLevelFailed?.Invoke();
            }
        }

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
            items.Remove(last);
            items.Insert(0, last);
            InitializeItemTrayQueue();
            placedItemsCount = Mathf.Max(0, placedItemsCount - 1);

            if (prevZone != null)
            {
                DustbinController bin = prevZone.GetComponent<DustbinController>();
                bin?.UnregisterTrashAdded();
            }

            AudioManager.Instance?.PlaySFX(rejectSfx);
            OnStatusMessage?.Invoke($"Returned {last.displayName}.");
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

            if (NextInOrder() == null) { ShowStainScrubPrompt(); return; }
            if (ProgressionManager.Instance != null && !ProgressionManager.Instance.TrySpendCoins(20))
            {
                OnStatusMessage?.Invoke("A hint costs 20 coins.");
                return;
            }

            hintsUsedCount++;
            hintSystem.RequestHint(items, msg =>
            {
                OnStatusMessage?.Invoke(msg);
                ShowGuidedHandHint();
            });
        }

        private void ShowGuidedHandHint()
        {
            if (handPointer == null)
            {
                handPointer = new GameObject("TutorialHandPointer").AddComponent<TutorialHandPointer>();
            }

            foreach (DraggableItem2D item in items)
            {
                if (item == null || !item.isActiveAndEnabled || item.IsPlaced || item.validZoneIds.Count == 0) continue;
                string targetId = item.validZoneIds[0];
                foreach (DropZone2D zone in FindObjectsByType<DropZone2D>(FindObjectsSortMode.None))
                {
                    if (zone.zoneId == targetId)
                    {
                        handPointer.ShowGlide(item.transform.position, zone.transform.position, 2);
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
        }

        private void SpawnBackgroundsFromLevelData(LevelData data)
        {
            if (Camera.main != null)
            {
                Camera.main.backgroundColor = data.roomBackgroundColor;
            }

            if (beforeAfterController == null)
            {
                beforeAfterController = FindFirstObjectByType<BeforeAfterController>();
                if (beforeAfterController == null)
                {
                    GameObject ctrlGo = new GameObject("BeforeAfterController");
                    beforeAfterController = ctrlGo.AddComponent<BeforeAfterController>();
                }
            }

            Color messyTint = data.backgroundMessy == data.backgroundClean && data.backgroundMessy != null
                ? new Color(0.84f, 0.80f, 0.76f)
                : data.roomBackgroundColor;
            SpriteRenderer messyRenderer = CreateBackgroundRenderer("RoomBackground_Messy", data.backgroundMessy, messyTint, -20);
            Color cleanTint = data.backgroundClean != null
                ? Color.white
                : Color.Lerp(data.roomBackgroundColor, Color.white, 0.35f);
            SpriteRenderer cleanRenderer = CreateBackgroundRenderer("RoomBackground_Clean", data.backgroundClean, cleanTint, -19);

            beforeAfterController.SetRenderers(messyRenderer, cleanRenderer);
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
                GameObject go = new GameObject($"Zone_{zoneData.zoneId}");
                go.transform.position = new Vector3(zoneData.position.x, zoneData.position.y, 1f);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = zoneData.isDustbin && dustbinSprite != null
                    ? dustbinSprite
                    : PlaceholderSpriteFactory.GetSquareSprite();
                sr.sortingOrder = zoneData.isDustbin ? 2 : 0;

                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = true;

                DropZone2D zone = go.AddComponent<DropZone2D>();
                zone.snapRadius = zoneData.snapRadius;
                float idleAlpha = zoneData.isDustbin && dustbinSprite != null ? 0.95f : 0.02f;
                Color zoneColor = zoneData.isDustbin && dustbinSprite != null ? Color.white : zoneData.placeholderColor;
                zone.Configure(zoneData.zoneId, zoneData.label, zoneData.size, zoneColor, sr, idleAlpha, zoneData.behavior, zoneData.customSlots);


                if (zoneData.isDustbin)
                {
                    go.AddComponent<DustbinController>();
                }
            }
        }

        private void SpawnStainsFromLevelData(LevelData data)
        {
            foreach (StainData stainData in data.stains)
            {
                GameObject go = new GameObject($"Stain_{stainData.stainId}");
                go.transform.position = new Vector3(stainData.position.x, stainData.position.y, 0.2f);
                go.transform.localScale = new Vector3(stainData.size.x, stainData.size.y, 1f);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = stainData.sprite != null ? stainData.sprite : PlaceholderSpriteFactory.GetStainSprite();
                sr.color = stainData.sprite != null ? Color.white : stainData.placeholderColor;
                sr.sortingOrder = 5;

                go.AddComponent<BoxCollider2D>();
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
                GameObject go = new GameObject($"Item_{itemData.itemId}");
                go.transform.position = new Vector3(itemData.startPosition.x, itemData.startPosition.y, 0f);
                go.transform.localScale = new Vector3(itemData.itemSize.x, itemData.itemSize.y, 1f);
                go.transform.rotation = Quaternion.Euler(0f, 0f, itemData.isHiddenStoryItem ? itemData.startRotationZ : 0f);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = itemData.sprite != null ? itemData.sprite : PlaceholderSpriteFactory.GetSquareSprite();
                sr.color = itemData.sprite != null ? Color.white : itemData.placeholderColor;
                sr.sortingOrder = itemData.isHiddenStoryItem ? 8 : 10;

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
                    HiddenStoryItem hidden = go.AddComponent<HiddenStoryItem>();
                    hidden.Configure(itemData.itemId, itemData.storySnippet);
                }
                else
                {
                    DraggableItem2D draggable = go.AddComponent<DraggableItem2D>();
                    draggable.CategoryHint = itemData.category.ToString();
                    draggable.FreePlacement = data.number == 24;
                    if (data.Ordered) draggable.CanPlace = () => NextInOrder() == draggable;
                    draggable.FoldedSprite = itemData.foldedSprite;
                    draggable.FoldOnPlacement = itemData.category == ItemCategory.Clothes;
                    draggable.Initialize(itemData.itemId, itemData.displayName, itemData.validZoneIds, itemData.allowRotation);
                    if (itemData.allowRotation) draggable.StartSideways();
                }
            }
        }

        private void HandleHiddenStoryItemFound(HiddenStoryItem hidden)
        {
            AudioManager.Instance?.PlaySFX(placeSfx);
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
                    JuiceEffects.SpawnSparkles(next.transform.position, PlaceholderSpriteFactory.GetSparkleSprite(), Color.white);
                    return;
                }
            }
        }

        private DraggableItem2D NextInOrder() => items.Find(i => !i.IsPlaced);

        private void PromptOrder()
        {
            var next = NextInOrder();
            if (next != null && currentLevel != null && currentLevel.Ordered)
                OnStatusMessage?.Invoke($"{currentLevel.mechanicTag}   /   Next: {next.displayName}");
        }

        private void HandleItemSelected(DraggableItem2D item)
        {
            selectedItem = item;
            handPointer?.Hide();
            AudioManager.Instance?.PlaySFX(pickSfx);
            RegisterInteraction();
            OnItemSelected?.Invoke(item);
            if (item != null && item.validZoneIds.Count > 0)
            {
                OnStatusMessage?.Invoke(item.NeedsTurn ? "Tap Rotate to straighten the remote." : item.FreePlacement ? "Decorate anywhere in the room!" : $"{item.CategoryHint}   /   {item.validZoneIds[0].Replace('_', ' ')}");
            }
        }

        private void HandleItemPlaced(DraggableItem2D item, DropZone2D zone)
        {
            RegisterInteraction();
            placedItemsCount++;
            streakCount++;
            placementHistory.Push(item);
            AudioManager.Instance?.PlaySFX(placeSfx);
            JuiceEffects.SpawnSparkles(item.PlacedPosition, PlaceholderSpriteFactory.GetSparkleSprite(), new Color(1f, 0.90f, 0.42f));

            string comboMsg = (streakCount > 0 && streakCount % 3 == 0) ? " Great! +10" : " +10";
            DustbinController bin = zone.GetComponent<DustbinController>();
            if (bin != null)
            {
                bin.RegisterTrashAdded();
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
            AudioManager.Instance?.PlaySFX(placeSfx);
            JuiceEffects.SpawnSparkles(stain.transform.position, PlaceholderSpriteFactory.GetCircleSprite(), new Color(0.55f, 0.92f, 1f));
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

            List<string> remainingItems = new List<string>();
            foreach (DraggableItem2D it in items)
            {
                if (it != null && !it.IsPlaced) remainingItems.Add(it.itemId);
            }
            List<string> remainingStains = new List<string>();
            foreach (StainCleaner st in stains)
            {
                if (st != null && !st.IsCleaned) remainingStains.Add(st.gameObject.name);
            }
            Debug.Log($"[LevelManager] Progress {done}/{total} | Remaining items: [{string.Join(", ", remainingItems)}] | Remaining stains: [{string.Join(", ", remainingStains)}]");

            // If all items are placed and only stains remain, guide player with "Scrub!" hand!
            if (remainingItems.Count == 0 && remainingStains.Count > 0)
            {
                OnStatusMessage?.Invoke("Scrub the stain!");
                TidyRoom.UI.CatMascotController.Instance?.React("Scrub scrub!");
                ShowStainScrubPrompt();
                return;
            }

            if (total == 0 || remainingItems.Count != 0 || remainingStains.Count != 0) return;

            // Per GAME_SPEC.md: win = all items placed AND all stains cleaned.
            // Dustbins auto-empty on completion.
            levelFinished = true;
            DraggableItem2D.InputLocked = true;
            foreach (var bin in dustbins) bin.Empty();
            AudioManager.Instance?.PlaySFX(winSfx);
            JuiceEffects.SpawnConfetti(new Vector3(0f, 1.5f, 0f), PlaceholderSpriteFactory.GetSparkleSprite());
            TidyRoom.UI.CatMascotController.Instance?.React("Spotless!");

            List<ClueEntry> clues = currentLevel != null ? currentLevel.clues : new List<ClueEntry>();
            LevelScoreResult result = scoringSystem.Evaluate(items, clues, hiddenStoryFound, mistakeCount, hintsUsedCount);

            string levelId = currentLevel != null ? currentLevel.levelId : "level_custom";
            int coinReward = currentLevel != null ? currentLevel.coinReward : 50;

            bool daily = LevelSessionContext.IsDailyChallenge;
            var progress = ProgressionManager.Instance;
            if (daily)
            {
                string key = $"daily_{System.DateTime.Today:yyyyMMdd}";
                coinReward = progress != null && !progress.IsDailyCompleted(key) ? 75 : 0;
                if (coinReward > 0) progress.MarkDailyCompleted(key);
            }
            AwardedCoins = coinReward;
            analyticsService.LogLevelComplete(levelId, result.stars, result.totalScore);
            if (ProgressionManager.Instance != null)
            {
                if (daily)
                {
                    progress.Data.coins += coinReward;
                    progress.SaveProgress();
                }
                else
                {
                    if (!progress.IsLevelCompleted(levelId)) TidyRoom.UI.LevelSelectUI.RememberWin(levelId);
                    progress.RecordLevelComplete(levelId, result.stars, result.totalScore, coinReward);
                }
            }

            if (beforeAfterController != null)
            {
                beforeAfterController.SetReveal(1f);
            }

            StartCoroutine(ShowWin(result));
        }

        private System.Collections.IEnumerator ShowWin(LevelScoreResult result)
        {
            yield return new WaitForSecondsRealtime(.48f);
            try { if (currentLevel != null && beforePhoto != null) RoomPhotos.Save(currentLevel.number, beforePhoto); }
            catch (Exception e) { Debug.LogWarning(e.Message); }
            OnLevelFinished?.Invoke(result);
        }
    }
}
