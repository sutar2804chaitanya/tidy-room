using System.Collections.Generic;
using Core.Audio;
using Core.CameraTools;
using Core.UI;
using TidyRoom.Data;
using TidyRoom.Gameplay;
using TidyRoom.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TidyRoom.Editor
{
    /// <summary>
    /// One-click Unity Editor builder that generates Levels 1-6, builds both
    /// 00_MainMenu and 01_Gameplay scenes with wired UI, and registers them in Build Settings.
    /// </summary>
    public static class TidyRoomSceneBuilder
    {
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string LevelsFolder = "Assets/_Project/ScriptableObjects/Levels";
        private const string MainMenuPath = ScenesFolder + "/00_MainMenu.unity";
        private const string GameplayPath = ScenesFolder + "/01_Gameplay.unity";

        [MenuItem("Tidy Room/Setup Complete Project (Levels + Scenes)")]
        public static void SetupCompleteProject()
        {
            TidyRoomLevelGenerator.GenerateAllLevels();
            EnsureFolder(ScenesFolder);

            List<LevelData> levels = LoadAllLevels();
            BuildMainMenuScene(levels);
            BuildGameplayScene(levels);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuPath, true),
                new EditorBuildSettingsScene(GameplayPath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TidyRoom] Complete! Open 00_MainMenu and press Play to test.");
        }

        private static List<LevelData> LoadAllLevels()
        {
            string[] names =
            {
                "Level_01_Bedroom.asset",
                "Level_02_Kitchen.asset",
                "Level_03_Bathroom.asset",
                "Level_04_LivingRoom.asset",
                "Level_05_Office.asset",
                "Level_06_KidsRoom.asset",
                "Level_07_ArtStudio.asset",
                "Level_08_Greenhouse.asset"
            };

            List<LevelData> list = new List<LevelData>();
            foreach (string file in names)
            {
                LevelData lvl = AssetDatabase.LoadAssetAtPath<LevelData>($"{LevelsFolder}/{file}");
                if (lvl != null) list.Add(lvl);
            }
            return list;
        }

        private static void BuildMainMenuScene(List<LevelData> levels)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateCamera(new Color(0.98f, 0.95f, 0.90f));
            CreateEventSystem();

            // Persistent Managers
            new GameObject("ProgressionManager").AddComponent<ProgressionManager>();

            GameObject audioGo = new GameObject("AudioManager");
            AudioSource musicSrc = audioGo.AddComponent<AudioSource>();
            AudioSource sfxSrc = audioGo.AddComponent<AudioSource>();
            AudioManager audioMgr = audioGo.AddComponent<AudioManager>();
            SetField(audioMgr, "musicSource", musicSrc);
            SetField(audioMgr, "sfxSource", sfxSrc);

            GameObject dailyGo = new GameObject("DailyChallengeManager");
            DailyChallengeManager dailyMgr = dailyGo.AddComponent<DailyChallengeManager>();
            SetObjectList(dailyMgr, "challengePool", levels);

            // Canvas + SafeArea
            RectTransform safeArea = CreateCanvasWithSafeArea("MainMenuCanvas");

            // Main Menu Panel with Illustrated Cartoon Room Background
            GameObject mainPanel = CreatePanel("MainMenuPanel", safeArea, new Color(0.99f, 0.97f, 0.93f, 1f));
            Sprite splashSprite = TidyRoomLevelGenerator.LoadSpriteAt("Assets/_Project/Art/UI/splash_bg.jpg");
            if (splashSprite != null)
            {
                Image bgImg = mainPanel.GetComponent<Image>();
                bgImg.sprite = splashSprite;
                bgImg.color = Color.white;
                bgImg.preserveAspect = false;
            }
            MainMenuUI mainMenuUI = mainPanel.AddComponent<MainMenuUI>();

            // Top Resource Bar (Lives + Coins)
            GameObject topBar = CreateBox("TopBar", mainPanel.transform, new Vector2(0, 820), new Vector2(980, 110), new Color(0.15f, 0.20f, 0.35f, 0.78f));
            Text livesTxt = CreateLabel("LivesText", topBar.transform, "5 Full", 32, new Vector2(-230, 0), new Vector2(280, 70), Color.white);
            Text coinsTxt = CreateLabel("CoinsText", topBar.transform, "100", 34, new Vector2(230, 0), new Vector2(280, 70), new Color(1f, 0.88f, 0.35f));

            // Title Banner
            GameObject titleCard = CreateBox("TitleCard", mainPanel.transform, new Vector2(0, 560), new Vector2(820, 210), new Color(0.92f, 0.24f, 0.22f, 0.94f));
            CreateLabel("Title", titleCard.transform, "TIDY ROOM\nEvery Mess Has a Story", 46, Vector2.zero, new Vector2(780, 180), Color.white);

            // Primary Action Buttons
            Button playBtn = CreateButton("PlayButton", mainPanel.transform, "Play Rooms (1-8)", new Vector2(0, -340), new Vector2(580, 125), new Color(0.24f, 0.76f, 0.34f));
            Button dailyBtn = CreateButton("DailyButton", mainPanel.transform, "Daily Challenge", new Vector2(0, -490), new Vector2(520, 95), new Color(0.95f, 0.62f, 0.18f));
            Text dailyTxt = CreateLabel("DailyStatusText", mainPanel.transform, "Daily: +75 Coins", 26, new Vector2(0, -575), new Vector2(500, 45), Color.white);

            // Bottom Navigation Bar (Shop | Home | Scrapbook | Settings)
            GameObject navBar = CreateBox("BottomNavBar", mainPanel.transform, new Vector2(0, -790), new Vector2(1040, 140), new Color(0.16f, 0.45f, 0.88f, 0.96f));
            Button shopBtn = CreateButton("NavShopBtn", navBar.transform, "Shop", new Vector2(-360, 0), new Vector2(210, 95), new Color(0.95f, 0.68f, 0.22f));
            CreateButton("NavHomeBtn", navBar.transform, "Home", new Vector2(-120, 0), new Vector2(210, 95), new Color(0.24f, 0.76f, 0.34f));
            Button scrapBtn = CreateButton("NavScrapbookBtn", navBar.transform, "Stories", new Vector2(120, 0), new Vector2(210, 95), new Color(0.75f, 0.48f, 0.88f));
            Button settingsBtn = CreateButton("NavSettingsBtn", navBar.transform, "Settings", new Vector2(360, 0), new Vector2(210, 95), new Color(0.32f, 0.60f, 0.95f));

            // Settings Panel (Music, Sound, Haptic, Hints, Gentle Pet, Notifications)
            GameObject settingsPanel = CreatePanel("SettingsPanel", safeArea, new Color(0.10f, 0.24f, 0.62f, 0.98f));
            CreateLabel("SettingsTitle", settingsPanel.transform, "Settings", 52, new Vector2(0, 740), new Vector2(700, 100), new Color(1f, 0.85f, 0.28f));
            Toggle musicToggle = CreateToggle("MusicToggle", settingsPanel.transform, "Music", new Vector2(0, 500), Color.white);
            Toggle soundToggle = CreateToggle("SoundToggle", settingsPanel.transform, "Sound", new Vector2(0, 390), Color.white);
            Toggle hapticToggle = CreateToggle("HapticToggle", settingsPanel.transform, "Haptic Vibration", new Vector2(0, 280), Color.white);
            Toggle hintsToggle = CreateToggle("HintsToggle", settingsPanel.transform, "Guided Hints", new Vector2(0, 170), Color.white);
            Toggle petToggle = CreateToggle("PetToggle", settingsPanel.transform, "Gentle Pet", new Vector2(0, 60), Color.white);
            Toggle notifToggle = CreateToggle("NotificationsToggle", settingsPanel.transform, "Notifications", new Vector2(0, -50), Color.white);
            Button settingsBackBtn = CreateButton("SettingsBackBtn", settingsPanel.transform, "Back", new Vector2(0, -480), new Vector2(380, 100), new Color(0.24f, 0.76f, 0.34f));
            settingsPanel.SetActive(false);

            SetField(mainMenuUI, "dailyChallengeManager", dailyMgr);
            SetField(mainMenuUI, "coinsText", coinsTxt);
            SetField(mainMenuUI, "livesText", livesTxt);
            SetField(mainMenuUI, "dailyStatusText", dailyTxt);
            SetField(mainMenuUI, "petToggle", petToggle);
            SetField(mainMenuUI, "soundToggle", soundToggle);
            SetField(mainMenuUI, "musicToggle", musicToggle);
            SetField(mainMenuUI, "hapticToggle", hapticToggle);
            SetField(mainMenuUI, "hintsToggle", hintsToggle);
            SetField(mainMenuUI, "notificationsToggle", notifToggle);

            // Level Select Panel (2-Column Grid for 8 Rooms)
            GameObject levelPanel = CreatePanel("LevelSelectPanel", safeArea, new Color(0.96f, 0.95f, 0.98f, 1f));
            LevelSelectUI levelSelectUI = levelPanel.AddComponent<LevelSelectUI>();
            SetObjectList(levelSelectUI, "levels", levels);

            CreateLabel("LevelSelectTitle", levelPanel.transform, "Choose a Room (1-8)", 46, new Vector2(0, 740), new Vector2(850, 100));
            Toggle timedToggle = CreateToggle("TimedModeToggle", levelPanel.transform, "Timed Mode", new Vector2(0, 610));
            UnityEventTools.AddPersistentListener(timedToggle.onValueChanged, levelSelectUI.SetTimedMode);

            for (int i = 0; i < levels.Count; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float x = col == 0 ? -245f : 245f;
                float y = 420f - row * 190f;
                Button lvlBtn = CreateButton($"LevelBtn_{i + 1}", levelPanel.transform, $"{i + 1}. {levels[i].levelTitle}", new Vector2(x, y), new Vector2(450, 145), new Color(0.28f, 0.62f, 0.88f));
                UnityEventTools.AddIntPersistentListener(lvlBtn.onClick, levelSelectUI.SelectLevelByIndex, i);
            }
            Button levelBackBtn = CreateButton("LevelBackBtn", levelPanel.transform, "Back", new Vector2(0, -640), new Vector2(360, 95), new Color(0.75f, 0.75f, 0.78f));
            levelPanel.SetActive(false);

            // Decor Shop Panel
            GameObject shopPanel = CreatePanel("DecorShopPanel", safeArea, new Color(0.98f, 0.95f, 0.92f, 1f));
            DecorShopUI shopUI = shopPanel.AddComponent<DecorShopUI>();
            CreateLabel("ShopTitle", shopPanel.transform, "Decoration Shop", 46, new Vector2(0, 700), new Vector2(800, 100));
            Text shopCoins = CreateLabel("ShopCoins", shopPanel.transform, "0", 34, new Vector2(0, 580), new Vector2(400, 60));
            Text shopFeedback = CreateLabel("ShopFeedback", shopPanel.transform, "Unlock cozy items for your rooms!", 28, new Vector2(0, -280), new Vector2(800, 80));
            SetField(shopUI, "coinsText", shopCoins);
            SetField(shopUI, "feedbackText", shopFeedback);

            Button d1 = CreateButton("BuyFairyLights", shopPanel.transform, "Fairy Lights (50)", new Vector2(0, 340), new Vector2(560, 100), new Color(0.95f, 0.82f, 0.42f));
            Button d2 = CreateButton("BuyCozyRug", shopPanel.transform, "Cozy Rug (75)", new Vector2(0, 200), new Vector2(560, 100), new Color(0.88f, 0.65f, 0.58f));
            Button d3 = CreateButton("BuyWallPoster", shopPanel.transform, "Art Poster (100)", new Vector2(0, 60), new Vector2(560, 100), new Color(0.62f, 0.82f, 0.92f));
            UnityEventTools.AddIntPersistentListener(d1.onClick, shopUI.BuyDecorByIndex, 0);
            UnityEventTools.AddIntPersistentListener(d2.onClick, shopUI.BuyDecorByIndex, 1);
            UnityEventTools.AddIntPersistentListener(d3.onClick, shopUI.BuyDecorByIndex, 2);
            PopulateDecorCatalog(shopUI);
            Button shopBackBtn = CreateButton("ShopBackBtn", shopPanel.transform, "Back", new Vector2(0, -520), new Vector2(360, 90), new Color(0.75f, 0.75f, 0.78f));
            shopPanel.SetActive(false);

            // Scrapbook Panel
            GameObject scrapPanel = CreatePanel("ScrapbookPanel", safeArea, new Color(0.97f, 0.94f, 0.98f, 1f));
            ScrapbookUI scrapUI = scrapPanel.AddComponent<ScrapbookUI>();
            CreateLabel("ScrapTitle", scrapPanel.transform, "Story Scrapbook", 46, new Vector2(0, 700), new Vector2(800, 100));
            Text storiesTxt = CreateLabel("StoriesList", scrapPanel.transform, "No memories yet.", 28, new Vector2(0, 100), new Vector2(860, 900));
            SetField(scrapUI, "storiesListText", storiesTxt);
            Button scrapBackBtn = CreateButton("ScrapBackBtn", scrapPanel.transform, "Back", new Vector2(0, -520), new Vector2(360, 90), new Color(0.75f, 0.75f, 0.78f));
            scrapPanel.SetActive(false);

            // Wire panel switching buttons
            UnityEventTools.AddPersistentListener(dailyBtn.onClick, mainMenuUI.OnDailyChallengePressed);
            UnityEventTools.AddBoolPersistentListener(playBtn.onClick, levelPanel.SetActive, true);
            UnityEventTools.AddBoolPersistentListener(levelBackBtn.onClick, levelPanel.SetActive, false);
            UnityEventTools.AddBoolPersistentListener(shopBtn.onClick, shopPanel.SetActive, true);
            UnityEventTools.AddBoolPersistentListener(shopBackBtn.onClick, shopPanel.SetActive, false);
            UnityEventTools.AddBoolPersistentListener(scrapBtn.onClick, scrapPanel.SetActive, true);
            UnityEventTools.AddBoolPersistentListener(scrapBackBtn.onClick, scrapPanel.SetActive, false);
            UnityEventTools.AddBoolPersistentListener(settingsBtn.onClick, settingsPanel.SetActive, true);
            UnityEventTools.AddBoolPersistentListener(settingsBackBtn.onClick, settingsPanel.SetActive, false);

            EditorSceneManager.SaveScene(scene, MainMenuPath);
        }

        private static void BuildGameplayScene(List<LevelData> levels)
        {
            LevelData fallbackLevel = levels != null && levels.Count > 0 ? levels[0] : null;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Camera cam = CreateCamera(new Color(0.97f, 0.94f, 0.89f));
            cam.gameObject.AddComponent<CameraController2D>();
            CreateEventSystem();

            GameObject lmGo = new GameObject("LevelManager");
            LevelManager levelManager = lmGo.AddComponent<LevelManager>();
            HintSystem hintSystem = new GameObject("HintSystem").AddComponent<HintSystem>();
            GentlePetController petController = new GameObject("GentlePetController").AddComponent<GentlePetController>();
            BeforeAfterController beforeAfter = new GameObject("BeforeAfterController").AddComponent<BeforeAfterController>();
            new GameObject("RoomDecorDisplay").AddComponent<RoomDecorDisplay>();

            levelManager.currentLevel = fallbackLevel;
            SetField(levelManager, "hintSystem", hintSystem);
            SetField(levelManager, "petController", petController);
            SetField(levelManager, "beforeAfterController", beforeAfter);

            RectTransform safeArea = CreateCanvasWithSafeArea("GameplayCanvas");

            // HUD
            GameObject hudGo = new GameObject("HUD", typeof(RectTransform));
            hudGo.transform.SetParent(safeArea, false);
            StretchFull(hudGo.GetComponent<RectTransform>());
            GameHUD hud = hudGo.AddComponent<GameHUD>();

            GameObject topHud = CreateBox("TopHudBar", hudGo.transform, new Vector2(0, 810), new Vector2(1020, 170), new Color(0.16f, 0.34f, 0.68f, 0.92f));
            Text titleTxt = CreateLabel("TitleText", topHud.transform, "Maya's Cozy Bedroom", 32, new Vector2(0, 48), new Vector2(560, 50), Color.white);
            Slider progBar = CreateSlider("ProgressBar", topHud.transform, new Vector2(-40, -10), new Vector2(560, 34));
            Text progressTxt = CreateLabel("ProgressText", topHud.transform, "0 / 9", 28, new Vector2(310, -10), new Vector2(140, 45), new Color(1f, 0.88f, 0.35f));
            Text timerTxt = CreateLabel("TimerText", topHud.transform, "02:00", 28, new Vector2(390, 48), new Vector2(170, 45), Color.white);
            Text statusTxt = CreateLabel("StatusText", hudGo.transform, "Drag items to their spots • Scrub stains • Empty dustbin", 26, new Vector2(0, 680), new Vector2(960, 65), new Color(0.18f, 0.16f, 0.14f));

            Button homeBtn = CreateButton("HomeBtn", topHud.transform, "Home", new Vector2(-395, 25), new Vector2(160, 75), new Color(0.92f, 0.45f, 0.32f));
            Button rotateBtn = CreateButton("RotateBtn", hudGo.transform, "Rotate 90°", new Vector2(-310, -800), new Vector2(270, 100), new Color(0.28f, 0.62f, 0.92f));
            Button hintBtn = CreateButton("HintBtn", hudGo.transform, "Hint", new Vector2(0, -800), new Vector2(250, 100), new Color(0.95f, 0.68f, 0.22f));
            Button clueBtn = CreateButton("ClueBtn", hudGo.transform, "Clues", new Vector2(310, -800), new Vector2(250, 100), new Color(0.28f, 0.74f, 0.46f));

            GameObject cluePanel = CreatePanel("CluePanel", safeArea, new Color(1f, 0.98f, 0.92f, 0.97f));
            Text clueTxt = CreateLabel("ClueText", cluePanel.transform, "Clues...", 32, new Vector2(0, 80), new Vector2(840, 600));
            Button closeClueBtn = CreateButton("CloseClueBtn", cluePanel.transform, "Got It!", new Vector2(0, -340), new Vector2(340, 95), new Color(0.24f, 0.76f, 0.34f));
            UnityEventTools.AddPersistentListener(closeClueBtn.onClick, hud.OnToggleCluePanel);
            cluePanel.SetActive(false);

            SetField(hud, "levelManager", levelManager);
            SetField(hud, "titleText", titleTxt);
            SetField(hud, "progressBar", progBar);
            SetField(hud, "progressText", progressTxt);
            SetField(hud, "statusText", statusTxt);
            SetField(hud, "timerText", timerTxt);
            SetField(hud, "clueText", clueTxt);
            SetField(hud, "cluePanel", cluePanel);

            UnityEventTools.AddPersistentListener(homeBtn.onClick, hud.OnHomeClicked);
            UnityEventTools.AddPersistentListener(rotateBtn.onClick, hud.OnRotateClicked);
            UnityEventTools.AddPersistentListener(hintBtn.onClick, hud.OnHintClicked);
            UnityEventTools.AddPersistentListener(clueBtn.onClick, hud.OnToggleCluePanel);

            // Results Panel
            GameObject resultsPanel = CreatePanel("ResultsPanel", safeArea, new Color(0.99f, 0.97f, 0.94f, 0.97f));
            ResultsUI resultsUI = resultsPanel.AddComponent<ResultsUI>();

            Text resTitleTxt = CreateLabel("ResultsTitleText", resultsPanel.transform, "Room Tidy!", 54, new Vector2(0, 560), new Vector2(760, 110), new Color(0.20f, 0.68f, 0.34f));
            Text starsTxt = CreateLabel("StarsText", resultsPanel.transform, "3 / 3 Stars", 46, new Vector2(0, 420), new Vector2(700, 90));
            Text breakdownTxt = CreateLabel("ScoreBreakdownText", resultsPanel.transform, "Total: 100%", 32, new Vector2(0, 210), new Vector2(780, 270));
            CreateLabel("BeforeAfterLabel", resultsPanel.transform, "Slide Before / After", 26, new Vector2(0, 5), new Vector2(500, 45));
            Slider baSlider = CreateSlider("BeforeAfterSlider", resultsPanel.transform, new Vector2(0, -60), new Vector2(680, 50));
            Button nextBtn = CreateButton("NextLevelBtn", resultsPanel.transform, "Next Level", new Vector2(0, -210), new Vector2(520, 110), new Color(0.24f, 0.76f, 0.34f));
            Button replayBtn = CreateButton("ReplayBtn", resultsPanel.transform, "Replay", new Vector2(-190, -350), new Vector2(300, 95), new Color(0.32f, 0.65f, 0.92f));
            Button menuBtn = CreateButton("MainMenuBtn", resultsPanel.transform, "Main Menu", new Vector2(190, -350), new Vector2(300, 95), new Color(0.75f, 0.75f, 0.78f));

            SetField(resultsUI, "levelManager", levelManager);
            SetField(resultsUI, "beforeAfterController", beforeAfter);
            SetField(resultsUI, "panelRoot", resultsPanel);
            SetField(resultsUI, "titleText", resTitleTxt);
            SetField(resultsUI, "starsText", starsTxt);
            SetField(resultsUI, "scoreBreakdownText", breakdownTxt);
            SetField(resultsUI, "beforeAfterSlider", baSlider);
            SetField(resultsUI, "nextLevelButton", nextBtn);
            SetObjectList(resultsUI, "orderedLevels", levels);

            UnityEventTools.AddPersistentListener(nextBtn.onClick, resultsUI.OnNextLevelClicked);
            UnityEventTools.AddPersistentListener(replayBtn.onClick, resultsUI.OnReplayClicked);
            UnityEventTools.AddPersistentListener(menuBtn.onClick, resultsUI.OnMainMenuClicked);
            resultsPanel.SetActive(false);

            EditorSceneManager.SaveScene(scene, GameplayPath);
        }

        private static void PopulateDecorCatalog(DecorShopUI shopUI)
        {
            SerializedObject so = new SerializedObject(shopUI);
            SerializedProperty prop = so.FindProperty("catalog");
            prop.arraySize = 3;
            SetDecorEntry(prop.GetArrayElementAtIndex(0), "fairy_lights", "Fairy Lights", 50);
            SetDecorEntry(prop.GetArrayElementAtIndex(1), "cozy_rug", "Cozy Rug", 75);
            SetDecorEntry(prop.GetArrayElementAtIndex(2), "wall_poster", "Art Poster", 100);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetDecorEntry(SerializedProperty elem, string id, string name, int cost)
        {
            elem.FindPropertyRelative("decorId").stringValue = id;
            elem.FindPropertyRelative("displayName").stringValue = name;
            elem.FindPropertyRelative("coinCost").intValue = cost;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static Camera CreateCamera(Color bgColor)
        {
            GameObject camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.5f;
            cam.backgroundColor = bgColor;
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();
            return cam;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.AddComponent<Image>().color = color;
            return go;
        }

        private static void CreateEventSystem()
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        private static RectTransform CreateCanvasWithSafeArea(string name)
        {
            GameObject canvasGo = new GameObject(name);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject safeGo = new GameObject("SafeAreaPanel", typeof(RectTransform));
            safeGo.transform.SetParent(canvasGo.transform, false);
            RectTransform rt = safeGo.GetComponent<RectTransform>();
            StretchFull(rt);
            safeGo.AddComponent<SafeAreaFitter>();
            return rt;
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            StretchFull(go.GetComponent<RectTransform>());
            Image img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private static Text CreateLabel(string name, Transform parent, string text, int fontSize, Vector2 pos, Vector2 size, Color? textColor = null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Text t = go.AddComponent<Text>();
            t.text = text;
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = fontSize;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = textColor ?? new Color(0.20f, 0.18f, 0.16f);
            return t;
        }

        private static Button CreateButton(string name, Transform parent, string label, Vector2 pos, Vector2 size, Color bgColor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            Button btn = go.AddComponent<Button>();
            Text t = CreateLabel("Label", go.transform, label, 30, Vector2.zero, size);
            t.color = Color.white;
            return btn;
        }

        private static Toggle CreateToggle(string name, Transform parent, string label, Vector2 pos, Color? labelColor = null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(460, 60);
            Toggle toggle = go.AddComponent<Toggle>();

            GameObject bg = new GameObject("Background", typeof(RectTransform));
            bg.transform.SetParent(go.transform, false);
            bg.GetComponent<RectTransform>().anchoredPosition = new Vector2(-180, 0);
            bg.GetComponent<RectTransform>().sizeDelta = new Vector2(48, 48);
            Image bgImg = bg.AddComponent<Image>();
            bgImg.color = new Color(0.82f, 0.82f, 0.84f);

            GameObject check = new GameObject("Checkmark", typeof(RectTransform));
            check.transform.SetParent(bg.transform, false);
            check.GetComponent<RectTransform>().sizeDelta = new Vector2(32, 32);
            Image checkImg = check.AddComponent<Image>();
            checkImg.color = new Color(0.24f, 0.76f, 0.34f);

            toggle.targetGraphic = bgImg;
            toggle.graphic = checkImg;

            Text t = CreateLabel("Label", go.transform, label, 28, new Vector2(40, 0), new Vector2(360, 60), labelColor);
            t.alignment = TextAnchor.MiddleLeft;
            return toggle;
        }

        private static Slider CreateSlider(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Slider slider = go.AddComponent<Slider>();

            GameObject bg = new GameObject("Background", typeof(RectTransform));
            bg.transform.SetParent(go.transform, false);
            StretchFull(bg.GetComponent<RectTransform>());
            bg.AddComponent<Image>().color = new Color(0.82f, 0.82f, 0.84f);

            GameObject handle = new GameObject("Handle", typeof(RectTransform));
            handle.transform.SetParent(go.transform, false);
            handle.GetComponent<RectTransform>().sizeDelta = new Vector2(44, 60);
            Image handleImg = handle.AddComponent<Image>();
            handleImg.color = new Color(0.35f, 0.68f, 0.90f);
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.targetGraphic = handleImg;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            return slider;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void SetField(Object target, string fieldName, Object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetObjectList<T>(Object target, string fieldName, List<T> items) where T : Object
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.arraySize = items.Count;
                for (int i = 0; i < items.Count; i++)
                {
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
