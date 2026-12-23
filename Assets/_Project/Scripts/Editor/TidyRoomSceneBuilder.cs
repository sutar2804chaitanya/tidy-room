using System.Collections.Generic;
using Core.Audio;
using Core.CameraTools;
using Core.UI;
using TMPro;
using TidyRoom.Data;
using TidyRoom.Gameplay;
using TidyRoom.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TidyRoom.Editor
{
    /// <summary>
    /// One-click Unity Editor builder that:
    /// - Generates procedural WAV SFX & music
    /// - Generates all 24 progressive LevelData assets
    /// - Builds 00_MainMenu and 01_Gameplay with TextMeshPro UI, Goal Cards, Undo, Pause, and 24-level map
    /// - Configures Android PlayerSettings (API 24+, IL2CPP, ARM64, Portrait, AAB)
    /// - Validates all 24 levels for reachability & completeness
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
            GlossyUIArtGenerator.GenerateAllUISprites();
            ProceduralAudioGenerator.GenerateAllAudio();
            TidyRoomLevelGenerator.GenerateAllLevels();
            EnsureFolder(ScenesFolder);

            BuildMainMenuScene();
            BuildGameplayScene();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuPath, true),
                new EditorBuildSettingsScene(GameplayPath, true)
            };

            ConfigureAndroidBuildSettings();
            bool valid = TidyRoomLevelValidator.ValidateAllLevels();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[TidyRoom] Setup Complete! Validated: {valid}");
        }

        public static void BuildAndroidBundle()
        {
            ConfigureAndroidBuildSettings();
            System.IO.Directory.CreateDirectory("Builds");
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes=new[]{MainMenuPath, GameplayPath},
                locationPathName="Builds/Keepsill.aab",
                target=BuildTarget.Android,
                options=BuildOptions.None
            });
            if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.Exception($"Android bundle failed: {result.summary.totalErrors} errors.");
        }

        public static void BuildEmulator()
        {
            ConfigureAndroidBuildSettings();
            var android=UnityEditor.Build.NamedBuildTarget.Android;
            string previous=PlayerSettings.GetApplicationIdentifier(android);
            try
            {
                // Local install only. Never touch an installed player profile.
                PlayerSettings.SetApplicationIdentifier(android,"local.keepsill.playcheck");
                PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
                EditorUserBuildSettings.buildAppBundle=false;
                System.IO.Directory.CreateDirectory("Builds");
                var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    scenes=new[]{MainMenuPath,GameplayPath},locationPathName="Builds/Keepsill-QA.apk",
                    target=BuildTarget.Android,options=BuildOptions.None
                });
                if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)
                    throw new System.Exception("Emulator build failed");
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(android,previous);
                PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
                EditorUserBuildSettings.buildAppBundle=true;
            }
        }

        private static void ConfigureAndroidBuildSettings()
        {
            Texture2D appIcon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Resources/Tidy/Keepsill.png");
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown,new[]{appIcon}, IconKind.Any);
#if UNITY_ANDROID
            var platform=UnityEditor.Build.NamedBuildTarget.Android;
            var adaptive=UnityEditor.Android.AndroidPlatformIconKind.Adaptive;
            var sizes=PlayerSettings.GetPlatformIcons(platform,adaptive);
            var teal=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/UI/KeepsillTeal.png");
            var symbol=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/UI/KeepsillForeground.png");
            if(!teal || !symbol || sizes.Length==0) throw new System.Exception("Missing Android launcher layers");
            foreach(var size in sizes)
            {
                size.SetTexture(teal,0);
                size.SetTexture(symbol,1);
            }
            PlayerSettings.SetPlatformIcons(platform,adaptive,sizes);
#endif
            PlayerSettings.productName = "Keepsill";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = true;
        }

        private static List<LevelData> LoadAllLevels()
        {
            string[] guids = AssetDatabase.FindAssets("t:LevelData", new[] { LevelsFolder });
            List<string> paths = new List<string>();
            foreach (string guid in guids)
            {
                paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            }
            paths.Sort();

            List<LevelData> list = new List<LevelData>();
            foreach (string p in paths)
            {
                LevelData lvl = AssetDatabase.LoadAssetAtPath<LevelData>(p);
                if (lvl != null) list.Add(lvl);
            }
            return list;
        }

        private static void BuildMainMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            List<LevelData> levels = LoadAllLevels();

            CreateCamera(new Color(0.98f, 0.95f, 0.90f));
            CreateEventSystem();

            new GameObject("ProgressionManager").AddComponent<ProgressionManager>();

            GameObject audioGo = new GameObject("AudioManager");
            AudioSource musicSrc = audioGo.AddComponent<AudioSource>();
            AudioSource sfxSrc = audioGo.AddComponent<AudioSource>();
            AudioManager audioMgr = audioGo.AddComponent<AudioManager>();
            SetField(audioMgr, "musicSource", musicSrc);
            SetField(audioMgr, "sfxSource", sfxSrc);
            SetField(audioMgr, "defaultMusicClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/bgm_cozy.wav"));

            GameObject dailyGo = new GameObject("DailyChallengeManager");
            DailyChallengeManager dailyMgr = dailyGo.AddComponent<DailyChallengeManager>();
            SetObjectList(dailyMgr, "challengePool", levels);

            RectTransform safeArea = CreateCanvasWithSafeArea("MainMenuCanvas");

            // Main Menu Panel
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

            // Top Bar (Lives, Stars, Coins)
            GameObject topBar = CreateBox("TopBar", mainPanel.transform, new Vector2(0, 820), new Vector2(1000, 110), new Color(0.14f, 0.22f, 0.42f, 0.85f));
            TMP_Text livesTxt = CreateLabel("LivesText", topBar.transform, "5 Full", 28, new Vector2(-320, 0), new Vector2(240, 70), Color.white);
            TMP_Text starsTxt = CreateLabel("StarsText", topBar.transform, "0 Stars", 28, new Vector2(0, 0), new Vector2(260, 70), new Color(1f, 0.92f, 0.45f));
            TMP_Text coinsTxt = CreateLabel("CoinsText", topBar.transform, "100", 30, new Vector2(320, 0), new Vector2(240, 70), new Color(1f, 0.86f, 0.30f));

            // Title Card
            GameObject titleCard = CreateBox("TitleCard", mainPanel.transform, new Vector2(0, 560), new Vector2(840, 210), new Color(0.92f, 0.24f, 0.22f, 0.94f));
            CreateLabel("Title", titleCard.transform, "KEEPSILL\nRoom Stories", 44, Vector2.zero, new Vector2(800, 180), Color.white);

            // Play & Daily
            Button playBtn = CreateButton("PlayButton", mainPanel.transform, "PLAY", new Vector2(0, -340), new Vector2(600, 125), new Color(0.24f, 0.76f, 0.34f));
            Button dailyBtn = CreateButton("DailyButton", mainPanel.transform, "Daily Tidy", new Vector2(0, -490), new Vector2(540, 95), new Color(0.95f, 0.62f, 0.18f));
            CreateBox("DailyReward", mainPanel.transform, new Vector2(0,-578), new Vector2(410,61), new Color(.42f,.28f,.52f,.94f));
            TMP_Text dailyTxt = CreateLabel("DailyStatusText", mainPanel.transform, "Daily: +75 Coins", 26, new Vector2(0, -575), new Vector2(500, 45), Color.white);

            // Bottom Nav Bar
            GameObject navBar = CreateBox("BottomNavBar", mainPanel.transform, new Vector2(0, -790), new Vector2(1040, 140), new Color(0.16f, 0.45f, 0.88f, 0.96f));
            Button shopBtn = CreateButton("NavShopBtn", navBar.transform, "Shop", new Vector2(-360, 0), new Vector2(210, 95), new Color(0.95f, 0.68f, 0.22f));
            CreateButton("NavHomeBtn", navBar.transform, "Missions", new Vector2(-120, 0), new Vector2(210, 95), new Color(0.24f, 0.76f, 0.34f));
            Button scrapBtn = CreateButton("NavScrapbookBtn", navBar.transform, "Album", new Vector2(120, 0), new Vector2(210, 95), new Color(0.75f, 0.48f, 0.88f));
            Button settingsBtn = CreateButton("NavSettingsBtn", navBar.transform, "Settings", new Vector2(360, 0), new Vector2(210, 95), new Color(0.32f, 0.60f, 0.95f));

            // Settings Panel
            GameObject settingsPanel = CreatePanel("SettingsPanel", safeArea, new Color(0.10f, 0.24f, 0.62f, 0.98f));
            CreateLabel("SettingsTitle", settingsPanel.transform, "Settings", 50, new Vector2(0, 740), new Vector2(700, 100), new Color(1f, 0.85f, 0.28f));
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
            SetField(mainMenuUI, "starsText", starsTxt);
            SetField(mainMenuUI, "streakText", livesTxt);
            SetField(mainMenuUI, "dailyStatusText", dailyTxt);
            SetField(mainMenuUI, "petToggle", petToggle);
            SetField(mainMenuUI, "soundToggle", soundToggle);
            SetField(mainMenuUI, "musicToggle", musicToggle);
            SetField(mainMenuUI, "hapticToggle", hapticToggle);
            SetField(mainMenuUI, "hintsToggle", hintsToggle);
            SetField(mainMenuUI, "notificationsToggle", notifToggle);

            // Level Select Panel ("MY ROOMS" Warm Peach Polaroid Collection)
            GameObject levelPanel = CreatePanel("LevelSelectPanel", safeArea, new Color(0.97f, 0.79f, 0.63f, 1f));
            LevelSelectUI levelSelectUI = levelPanel.AddComponent<LevelSelectUI>();
            SetObjectList(levelSelectUI, "levels", levels);
            SetField(mainMenuUI, "rooms", levelSelectUI);
            SetField(mainMenuUI, "teddy", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/UI/TeddyFaces.png"));
            settingsPanel.transform.SetAsLastSibling();
            Button gear = CreateButton("RoomSettings", levelPanel.transform, "Settings", new Vector2(380,790), new Vector2(205,100), Color.blue);
            UnityEventTools.AddBoolPersistentListener(gear.onClick, settingsPanel.SetActive, true);

            CreateLabel("LevelSelectTitle", levelPanel.transform, "MY ROOMS", 52, new Vector2(0, 785), new Vector2(850, 90), new Color(0.29f, 0.17f, 0.37f));
            Toggle timedToggle = CreateToggle("TimedModeToggle", levelPanel.transform, "Timed Mode", new Vector2(0, 675), new Color(0.29f, 0.17f, 0.37f));
            UnityEventTools.AddPersistentListener(timedToggle.onValueChanged, levelSelectUI.SetTimedMode);

            RectTransform contentRoot = CreateScrollGrid("LevelScroll", levelPanel.transform, new Vector2(0, -25), new Vector2(980, 1200));
            List<Button> levelButtons = new List<Button>();
            for (int i = 0; i < levels.Count; i++)
            {
                Button lvlBtn = CreateButton($"LevelBtn_{i + 1}", contentRoot, $"{i + 1}. {levels[i].levelTitle}", Vector2.zero, new Vector2(455, 165), new Color(1f, 0.97f, 0.92f));
                Image cardImg = lvlBtn.GetComponent<Image>();
                Sprite creamCard = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/panel_cream.png");
                if (creamCard != null)
                {
                    cardImg.sprite = creamCard;
                    cardImg.type = Image.Type.Sliced;
                    cardImg.color = Color.white;
                }
                GameObject thumbGo = new GameObject("RoomThumb", typeof(RectTransform), typeof(Image));
                thumbGo.transform.SetParent(lvlBtn.transform, false);
                thumbGo.transform.SetAsFirstSibling();
                RectTransform trt = thumbGo.GetComponent<RectTransform>();
                trt.anchorMin = new Vector2(0f, 0.5f);
                trt.anchorMax = new Vector2(0f, 0.5f);
                trt.anchoredPosition = new Vector2(58, 0);
                trt.sizeDelta = new Vector2(86, 114);
                Image thumbImg = thumbGo.GetComponent<Image>();
                thumbImg.sprite = levels[i].backgroundClean;
                thumbImg.preserveAspect = true;

                TMP_Text btnLbl = lvlBtn.GetComponentInChildren<TMP_Text>();
                if (btnLbl != null)
                {
                    btnLbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(45, 0);
                    btnLbl.GetComponent<RectTransform>().sizeDelta = new Vector2(310, 120);
                }

                UnityEventTools.AddIntPersistentListener(lvlBtn.onClick, levelSelectUI.SelectLevelByIndex, i);
                levelButtons.Add(lvlBtn);
            }
            SetObjectList(levelSelectUI, "levelButtons", levelButtons);
            Button levelBackBtn = CreateButton("LevelBackBtn", levelPanel.transform, "Back", new Vector2(0, -760), new Vector2(360, 95), new Color(0.75f, 0.75f, 0.78f));
            levelPanel.SetActive(false);

            // Decor Shop Panel
            GameObject shopPanel = CreatePanel("DecorShopPanel", safeArea, new Color(0.98f, 0.95f, 0.92f, 1f));
            DecorShopUI shopUI = shopPanel.AddComponent<DecorShopUI>();
            CreateLabel("ShopTitle", shopPanel.transform, "Decoration Shop", 46, new Vector2(0, 700), new Vector2(800, 100));
            TMP_Text shopCoins = CreateLabel("ShopCoins", shopPanel.transform, "0", 34, new Vector2(0, 580), new Vector2(400, 60));
            TMP_Text shopFeedback = CreateLabel("ShopFeedback", shopPanel.transform, "Unlock cozy items for your rooms!", 28, new Vector2(0, -280), new Vector2(800, 80));
            SetField(shopUI, "coinsText", shopCoins);
            SetField(shopUI, "feedbackText", shopFeedback);

            Button d1 = CreateButton("BuyFairyLights", shopPanel.transform, "Fairy Lights (50)", new Vector2(0, 340), new Vector2(560, 100), new Color(0.95f, 0.82f, 0.42f));
            Button d2 = CreateButton("BuyCozyRug", shopPanel.transform, "Cozy Rug (75)", new Vector2(0, 200), new Vector2(560, 100), new Color(0.88f, 0.65f, 0.58f));
            Button d3 = CreateButton("BuyWallPoster", shopPanel.transform, "Art Poster (100)", new Vector2(0, 60), new Vector2(560, 100), new Color(0.62f, 0.82f, 0.92f));
            UnityEventTools.AddIntPersistentListener(d1.onClick, shopUI.BuyDecorByIndex, 0);
            UnityEventTools.AddIntPersistentListener(d2.onClick, shopUI.BuyDecorByIndex, 1);
            UnityEventTools.AddIntPersistentListener(d3.onClick, shopUI.BuyDecorByIndex, 2);
            PopulateDecorCatalog(shopUI);
            Button shopBackBtn = CreateButton("ShopBackBtn", shopPanel.transform, "Back", new Vector2(0, -830), new Vector2(360, 90), new Color(0.75f, 0.75f, 0.78f));
            shopPanel.SetActive(false);

            // Scrapbook Panel
            GameObject scrapPanel = CreatePanel("ScrapbookPanel", safeArea, new Color(0.97f, 0.94f, 0.98f, 1f));
            ScrapbookUI scrapUI = scrapPanel.AddComponent<ScrapbookUI>();
            CreateLabel("ScrapTitle", scrapPanel.transform, "Room Album", 46, new Vector2(0, 700), new Vector2(800, 100));
            TMP_Text storiesTxt = CreateLabel("StoriesList", scrapPanel.transform, "No memories yet.", 28, new Vector2(0, 100), new Vector2(860, 900));
            SetField(scrapUI, "storiesListText", storiesTxt);
            SetObjectList(scrapUI, "levels", levels);
            Button scrapBackBtn = CreateButton("ScrapBackBtn", scrapPanel.transform, "Back", new Vector2(0, -830), new Vector2(360, 90), new Color(0.75f, 0.75f, 0.78f));
            scrapPanel.SetActive(false);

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

        private static void BuildGameplayScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            List<LevelData> levels = LoadAllLevels();
            LevelData fallbackLevel = levels != null && levels.Count > 0 ? levels[0] : null;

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
            SetField(levelManager, "dustbinSprite", TidyRoomLevelGenerator.LoadSpriteAt("Assets/_Project/Art/Items/ui_dustbin.png"));
            SetField(levelManager, "pickSfx", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/sfx_pick.wav"));
            SetField(levelManager, "placeSfx", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/sfx_place.wav"));
            SetField(levelManager, "rejectSfx", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/sfx_reject.wav"));
            SetField(levelManager, "winSfx", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/sfx_win.wav"));

            RectTransform safeArea = CreateCanvasWithSafeArea("GameplayCanvas");

            // HUD
            GameObject hudGo = new GameObject("HUD", typeof(RectTransform));
            hudGo.transform.SetParent(safeArea, false);
            StretchFull(hudGo.GetComponent<RectTransform>());
            GameHUD hud = hudGo.AddComponent<GameHUD>();

            GameObject topHud = CreateBox("TopHudBar", hudGo.transform, new Vector2(0, 790), new Vector2(1020, 220), new Color(0.16f, 0.34f, 0.68f, 0.93f));
            TMP_Text titleTxt = CreateLabel("TitleText", topHud.transform, "Maya's Morning Bedroom", 30, new Vector2(0, 75), new Vector2(580, 48), Color.white);
            Slider progBar = CreateSlider("ProgressBar", topHud.transform, new Vector2(-50, 25), new Vector2(520, 28));
            progBar.interactable = false;
            progBar.handleRect.gameObject.SetActive(false);
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(progBar.transform, false);
            fill.GetComponent<Image>().color = new Color(.4f,.95f,.61f);
            progBar.fillRect = fill.GetComponent<RectTransform>();
            StretchFull(progBar.fillRect);
            TMP_Text progressTxt = CreateLabel("ProgressText", topHud.transform, "0 / 9", 26, new Vector2(290, 25), new Vector2(130, 42), new Color(1f, 0.88f, 0.35f));
            TMP_Text timerTxt = CreateLabel("TimerText", topHud.transform, "02:00", 26, new Vector2(400, 75), new Vector2(160, 42), Color.white);

            // Goal Cards inside TopHudBar
            GameObject g1 = CreateBox("GoalItems", topHud.transform, new Vector2(-280, -48), new Vector2(240, 82), new Color(0.24f, 0.48f, 0.86f, 1f));
            TMP_Text itemsGoalTxt = CreateLabel("ItemsGoalText", g1.transform, "Items\n0/8", 22, Vector2.zero, new Vector2(220, 74), Color.white);
            GameObject g2 = CreateBox("GoalStains", topHud.transform, new Vector2(0, -48), new Vector2(240, 82), new Color(0.24f, 0.48f, 0.86f, 1f));
            TMP_Text stainsGoalTxt = CreateLabel("StainsGoalText", g2.transform, "Stains\n0/1", 22, Vector2.zero, new Vector2(220, 74), Color.white);
            GameObject g3 = CreateBox("GoalDustbin", topHud.transform, new Vector2(280, -48), new Vector2(240, 82), new Color(0.24f, 0.48f, 0.86f, 1f));
            TMP_Text dustbinGoalTxt = CreateLabel("DustbinGoalText", g3.transform, "Dustbin\nReady", 22, Vector2.zero, new Vector2(220, 74), Color.white);

            CreateBox("MessageBar", hudGo.transform, new Vector2(-156, 610), new Vector2(700, 96), new Color(.36f,.31f,.54f,.95f));
            TMP_Text statusTxt = CreateLabel("StatusText", hudGo.transform, "Drag to sort items. Rub to clean stains.", 26, new Vector2(-156, 610), new Vector2(670, 90), Color.white);

            Button pauseBtn = CreateButton("PauseBtn", topHud.transform, "II", new Vector2(-415, 55), new Vector2(116, 108), new Color(0.92f, 0.45f, 0.32f));
            Button undoBtn = CreateButton("UndoBtn", hudGo.transform, "Undo", new Vector2(-360, -800), new Vector2(205, 95), new Color(0.68f, 0.52f, 0.88f));
            Button rotateBtn = CreateButton("RotateBtn", hudGo.transform, "Rotate", new Vector2(-120, -800), new Vector2(220, 95), new Color(0.28f, 0.62f, 0.92f));
            Button hintBtn = CreateButton("HintBtn", hudGo.transform, "Hint  20", new Vector2(125, -800), new Vector2(210, 95), new Color(0.95f, 0.68f, 0.22f));
            Button clueBtn = CreateButton("ClueBtn", hudGo.transform, "Clues", new Vector2(360, -800), new Vector2(205, 95), new Color(0.28f, 0.74f, 0.46f));

            // Clue Panel
            GameObject cluePanel = CreatePanel("CluePanel", safeArea, new Color(1f, 0.98f, 0.92f, 0.97f));
            TMP_Text clueTxt = CreateLabel("ClueText", cluePanel.transform, "Clues...", 32, new Vector2(0, 80), new Vector2(840, 600));
            Button closeClueBtn = CreateButton("CloseClueBtn", cluePanel.transform, "Got It!", new Vector2(0, -340), new Vector2(340, 95), new Color(0.24f, 0.76f, 0.34f));
            UnityEventTools.AddPersistentListener(closeClueBtn.onClick, hud.OnToggleCluePanel);
            cluePanel.SetActive(false);

            // Pause Panel
            GameObject pausePanel = CreatePanel("PausePanel", safeArea, new Color(0.10f, 0.20f, 0.48f, 0.95f));
            CreateLabel("PauseTitle", pausePanel.transform, "Game Paused", 52, new Vector2(0, 360), new Vector2(700, 100), Color.white);
            Button resumeBtn = CreateButton("ResumeBtn", pausePanel.transform, "Resume", new Vector2(0, 140), new Vector2(460, 110), new Color(0.24f, 0.76f, 0.34f));
            Button pauseRestartBtn = CreateButton("PauseRestartBtn", pausePanel.transform, "Restart Room", new Vector2(0, -10), new Vector2(460, 100), new Color(0.32f, 0.65f, 0.92f));
            Button pauseHomeBtn = CreateButton("PauseHomeBtn", pausePanel.transform, "Main Menu", new Vector2(0, -160), new Vector2(460, 100), new Color(0.85f, 0.42f, 0.35f));
            UnityEventTools.AddPersistentListener(resumeBtn.onClick, hud.OnResumeClicked);
            UnityEventTools.AddPersistentListener(pauseRestartBtn.onClick, hud.OnRestartClicked);
            UnityEventTools.AddPersistentListener(pauseHomeBtn.onClick, hud.OnHomeClicked);
            CreateToggle("PauseMusic",pausePanel.transform,"Music",new Vector2(60,-328),Color.white);
            CreateToggle("PauseSound",pausePanel.transform,"Sound",new Vector2(60,-442),Color.white);
            pausePanel.SetActive(false);

            SetField(hud, "levelManager", levelManager);
            SetField(hud, "titleText", titleTxt);
            SetField(hud, "progressBar", progBar);
            SetField(hud, "progressText", progressTxt);
            SetField(hud, "itemsGoalText", itemsGoalTxt);
            SetField(hud, "stainsGoalText", stainsGoalTxt);
            SetField(hud, "dustbinGoalText", dustbinGoalTxt);
            SetField(hud, "statusText", statusTxt);
            SetField(hud, "timerText", timerTxt);
            SetField(hud, "rotateButtonObj", rotateBtn.gameObject);
            SetField(hud, "clueText", clueTxt);
            SetField(hud, "cluePanel", cluePanel);
            SetField(hud, "pausePanel", pausePanel);

            UnityEventTools.AddPersistentListener(pauseBtn.onClick, hud.OnPauseClicked);
            UnityEventTools.AddPersistentListener(undoBtn.onClick, hud.OnUndoClicked);
            UnityEventTools.AddPersistentListener(rotateBtn.onClick, hud.OnRotateClicked);
            UnityEventTools.AddPersistentListener(hintBtn.onClick, hud.OnHintClicked);
            UnityEventTools.AddPersistentListener(clueBtn.onClick, hud.OnToggleCluePanel);

            // Cat Mascot reaction badge (top-right under HUD bar)
            GameObject mascotGo = CreateBox("CatMascotBadge", hudGo.transform, new Vector2(360, 610), new Vector2(280, 96), new Color(1f, 0.96f, 0.90f, 0.95f));
            CatMascotController mascot = mascotGo.AddComponent<CatMascotController>();
            TMP_Text mascotTxt = CreateLabel("MascotSpeech", mascotGo.transform, "Let's tidy!", 22, new Vector2(26, 0), new Vector2(180, 74), Color.white);
            GameObject mascotIcon = new GameObject("MascotIcon", typeof(RectTransform), typeof(RawImage));
            mascotIcon.transform.SetParent(mascotGo.transform, false);
            RectTransform mrt = mascotIcon.GetComponent<RectTransform>();
            mrt.anchoredPosition = new Vector2(-95, 0);
            mrt.sizeDelta = new Vector2(104,104);
            var mImg = mascotIcon.GetComponent<RawImage>();
            mImg.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/UI/TeddyFaces.png");
            mImg.uvRect = new Rect(0,.5f,.5f,.5f);
            SetField(mascot,"portrait",mImg);
            SetField(mascot, "mascotRoot", mascotGo.GetComponent<RectTransform>());
            SetField(mascot, "speechText", mascotTxt);

            // ResultsController MUST stay always-active so ResultsUI always receives OnLevelFinished / OnLevelFailed!
            GameObject resultsController = new GameObject("ResultsController", typeof(RectTransform));
            resultsController.transform.SetParent(safeArea, false);
            StretchFull(resultsController.GetComponent<RectTransform>());
            ResultsUI resultsUI = resultsController.AddComponent<ResultsUI>();

            GameObject resultsPanel = CreatePanel("ResultsPanel", resultsController.transform, new Color(0.99f, 0.97f, 0.94f, 0.97f));
            resultsPanel.AddComponent<CanvasGroup>();

            TMP_Text resTitleTxt = CreateLabel("ResultsTitleText", resultsPanel.transform, "Congratulations!", 54, new Vector2(0, 600), new Vector2(780, 110), new Color(0.20f, 0.68f, 0.34f));
            TMP_Text starsTxt = CreateLabel("StarsText", resultsPanel.transform, "3 / 3 Stars", 48, new Vector2(0, 460), new Vector2(700, 90), new Color(0.95f, 0.68f, 0.12f));
            TMP_Text coinsEarnedTxt = CreateLabel("CoinsEarnedText", resultsPanel.transform, "+50 Coins", 38, new Vector2(0, 365), new Vector2(600, 70), new Color(0.88f, 0.56f, 0.10f));
            TMP_Text breakdownTxt = CreateLabel("ScoreBreakdownText", resultsPanel.transform, "Total: 100%", 30, new Vector2(-162, 167), new Vector2(425, 268));
            CreateLabel("BeforeAfterLabel", resultsPanel.transform, "Slide Before / After", 26, new Vector2(0, 5), new Vector2(500, 45));
            Slider baSlider = CreateSlider("BeforeAfterSlider", resultsPanel.transform, new Vector2(0, -60), new Vector2(680, 50));
            Button nextBtn = CreateButton("NextLevelBtn", resultsPanel.transform, "Next Level", new Vector2(0, -210), new Vector2(540, 115), new Color(0.24f, 0.76f, 0.34f));
            Button replayBtn = CreateButton("ReplayBtn", resultsPanel.transform, "Replay", new Vector2(-190, -355), new Vector2(300, 100), new Color(0.32f, 0.65f, 0.92f));
            Button menuBtn = CreateButton("MainMenuBtn", resultsPanel.transform, "Home", new Vector2(190, -355), new Vector2(300, 100), new Color(0.92f, 0.45f, 0.32f));

            SetField(resultsUI, "levelManager", levelManager);
            SetField(resultsUI, "beforeAfterController", beforeAfter);
            SetField(resultsUI, "panelRoot", resultsPanel);
            SetField(resultsUI, "titleText", resTitleTxt);
            SetField(resultsUI, "starsText", starsTxt);
            SetField(resultsUI, "coinsEarnedText", coinsEarnedTxt);
            SetField(resultsUI, "scoreBreakdownText", breakdownTxt);
            SetField(resultsUI, "beforeAfterSlider", baSlider);
            SetField(resultsUI, "nextLevelButton", nextBtn);
            SetField(resultsUI, "replayButton", replayBtn);
            SetObjectList(resultsUI, "orderedLevels", levels);

            UnityEventTools.AddPersistentListener(nextBtn.onClick, resultsUI.OnNextLevelClicked);
            UnityEventTools.AddPersistentListener(replayBtn.onClick, resultsUI.OnReplayClicked);
            UnityEventTools.AddPersistentListener(menuBtn.onClick, resultsUI.OnMainMenuClicked);
            resultsPanel.SetActive(false);

            EditorSceneManager.SaveScene(scene, GameplayPath);
        }

        private static RectTransform CreateScrollGrid(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            GameObject scrollGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Mask), typeof(ScrollRect));
            scrollGo.transform.SetParent(parent, false);
            RectTransform rt = scrollGo.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            scrollGo.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
            scrollGo.GetComponent<Mask>().showMaskGraphic = false;

            GameObject content = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(scrollGo.transform, false);
            RectTransform crt = content.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.5f, 1f);
            crt.anchorMax = new Vector2(0.5f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.sizeDelta = new Vector2(size.x, 0f);

            GridLayoutGroup grid = content.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(440, 130);
            grid.spacing = new Vector2(24, 24);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperCenter;

            ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = crt;
            sr.horizontal = false;
            sr.vertical = true;
            return crt;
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
            go.AddComponent<Image>().color = color;
            return go;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            Sprite card = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/UI/panel_blue.png");
            if (card != null)
            {
                img.sprite = card;
                img.type = Image.Type.Sliced;
            }
            img.color = color;
            return go;
        }

        private static TMP_Text CreateLabel(string name, Transform parent, string text, int fontSize, Vector2 pos, Vector2 size, Color? textColor = null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = fontSize;
            t.enableAutoSizing = true;
            t.fontSizeMax = fontSize;
            t.fontSizeMin = fontSize * .68f;
            t.raycastTarget = false;
            t.alignment = TextAlignmentOptions.Center;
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
            Sprite btnSprite = PickGlossyButtonSprite(bgColor);
            if (btnSprite != null)
            {
                img.sprite = btnSprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
            else
            {
                img.color = bgColor;
            }
            Button btn = go.AddComponent<Button>();
            go.AddComponent<UIButtonBounce>();
            TMP_Text t = CreateLabel("Label", go.transform, label, 28, Vector2.zero, size - new Vector2(16, 12), Color.white);
            t.enableAutoSizing = true;
            t.fontSizeMin = 18;
            t.fontSizeMax = 30;
            return btn;
        }

        private static Sprite PickGlossyButtonSprite(Color c)
        {
            string file = "btn_blue.png";
            if (c.g > c.r && c.g > c.b) file = "btn_green.png";
            else if (c.r > 0.8f && c.g > 0.5f && c.b < 0.4f) file = "btn_orange.png";
            else if (c.r > 0.8f && c.g < 0.5f && c.b < 0.5f) file = "btn_red.png";
            else if (c.b > 0.7f && c.r > 0.6f) file = "btn_purple.png";
            else if (Mathf.Abs(c.r - c.g) < 0.08f && Mathf.Abs(c.g - c.b) < 0.08f) file = "btn_grey.png";
            return AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Project/Art/UI/{file}");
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

            TMP_Text t = CreateLabel("Label", go.transform, label, 28, new Vector2(40, 0), new Vector2(360, 60), labelColor);
            t.alignment = TextAlignmentOptions.MidlineLeft;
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
