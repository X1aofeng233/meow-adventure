#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Level2ManboForest;

namespace Level1CanMarket
{
    public static class Level1SceneBuilders
    {
        private const string ScenesDir = "Assets/Level1_CanMarket/Scenes";
        public const string StreetScenePath = ScenesDir + "/Level1_CanMarket.unity";
        public const string BossScenePath = ScenesDir + "/Level1_BossArena.unity";

        private static Sprite LoadArt(string name)
        {
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(Level1NightMarketArt.ArtFolder + "/" + name + ".png");
            if (s == null)
            {
                Level1NightMarketArt.GenerateAll();
                s = AssetDatabase.LoadAssetAtPath<Sprite>(Level1NightMarketArt.ArtFolder + "/" + name + ".png");
            }
            return s;
        }

        [MenuItem("Tools/Hajimi/Build Level 1 Can Market")]
        public static void BuildCanMarket()
        {
            Level2SceneBuilders.SetupPhysicsAndLayers();
            Level1NightMarketArt.GenerateAll();
            if (!Directory.Exists(ScenesDir)) Directory.CreateDirectory(ScenesDir);

            Sprite groundSp = LoadArt("MarketGroundTile");
            Sprite crateSp = LoadArt("FishCrate");
            Sprite awningSp = LoadArt("MarketAwning");
            Sprite bgSp = LoadArt("NightMarketBackdrop");

            Sprite canSp = LoadArt("EmptyCan");
            Sprite guideSp = MarketSprites.Get("C03_Hajimide");
            Sprite yarnSp = MarketSprites.Get("P09_YarnBall");

            Sprite doorSp = ForestArt.Get("Door");
            Sprite cpSp = AssetDatabase.LoadAssetAtPath<Sprite>(Level2PixelArtGenerator.ArtFolder + "/CheckpointFlag.png");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera (looks ~2U ahead along travel direction so landing spots are always visible)
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.6f;
            cam.backgroundColor = new Color(0.08f, 0.08f, 0.16f, 1f);
            camGo.AddComponent<CameraAspect16x9>();
            camGo.AddComponent<AudioListener>();
            MarketSprites.Backdrop(cam);
            CameraFollow2D camFollow = camGo.AddComponent<CameraFollow2D>();
            camFollow.offset = new Vector3(2.4f, 1.6f, -10f);
            camFollow.minBounds = new Vector2(7f, 2.8f);
            camFollow.maxBounds = new Vector2(76f, 7.5f);
            camGo.transform.position = new Vector3(7f, 2.8f, -10f);

            GameObject uiGo = new GameObject("Level1DemoUI");
            Level1DemoUI ui = uiGo.AddComponent<Level1DemoUI>();
            ui.isBossArena = false;
            ui.requiredKillsToUnlock = 5;

            GameObject env = new GameObject("Environment");
            GameObject prompts = new GameObject("TutorialPrompts");
            GameObject cpRoot = new GameObject("Checkpoints");
            GameObject enemyRoot = new GameObject("Enemies");

            // Night market backdrop & hanging lanterns (covers full 0~86U street)
            CreateTiledDecor(env.transform, bgSp, "NightMarketBackdrop", 42f, 4.8f, 108f, 16f, Color.white, -20);

            // =========================================================================
            // PART 1 (X: -2 ~ 42): Gentle Tutorial Stretch (Move, Jump, Drop, Roll, Claw, Mid-Shop, K-Push)
            // =========================================================================
            CreateSolid(env.transform, groundSp, "Street_Tutorial_Main", -2f, 42f, 0.0f, 1.2f);
            CreateSolid(env.transform, crateSp, "Wall_Left", -3.2f, -2.0f, 7f, 8.2f);
            // Fish crate (Y=1.0) & striped awning (Y=2.1) — rolled back extra platforms
            CreateSolid(env.transform, crateSp, "FishCrate_Step", 8.5f, 10.7f, 1.0f, 1.0f);
            CreateOneWay(env.transform, awningSp, "MarketAwning_DropTeach", 11.9f, 16.5f, 2.1f, 0.36f);

            // Official NPC C03 哈基米德 + yarn ball P09 at X = 5.5 (shows dialogue box when player approaches)
            GameObject guide = new GameObject("C03_Hajimide_Guide");
            guide.transform.SetParent(env.transform);
            guide.transform.position = new Vector3(5.5f, 0.72f, 0f);
            SpriteRenderer gsr = guide.AddComponent<SpriteRenderer>();
            gsr.sprite = guideSp;
            gsr.sortingOrder = 5;
            ui.guideNpc = guide.transform;

            GameObject yarn = new GameObject("P09_OpeningYarnBall");
            yarn.transform.SetParent(env.transform);
            yarn.transform.position = new Vector3(4.3f, 0.25f, 0f);
            SpriteRenderer ysr = yarn.AddComponent<SpriteRenderer>();
            ysr.sprite = yarnSp;
            ysr.sortingOrder = 6;

            // Harmless Rolling Empty Tin Can (X: 17.5 ~ 23.5)
            GameObject canObj = new GameObject("RollingTutorialCan");
            canObj.transform.SetParent(env.transform);
            canObj.transform.position = new Vector3(23.5f, 0.35f, 0f);
            SpriteRenderer canSr = canObj.AddComponent<SpriteRenderer>();
            canSr.sprite = canSp;
            canSr.sortingOrder = 7;
            RollingTutorialCan rtc = canObj.AddComponent<RollingTutorialCan>();
            rtc.startX = 23.5f;
            rtc.endX = 17.5f;
            rtc.groundY = 0.35f;

            // =========================================================================
            // GAP (X: 42.0 ~ 44.2): Unloading Pit -> Transition to Normal Level (per drawio)
            // =========================================================================

            // PART 2 — Drawio Zone 2 (X: 44.2 ~ 59.0): Double-jump wall, tiered awnings & roof P5
            CreateSolid(env.transform, crateSp, "Z2_HighWall", Level1TutorialPrompt.TutorialEndX, 45.4f, 2.4f, 3.6f);
            CreateSolid(env.transform, groundSp, "P3_LowerPassage", 45.4f, 50.6f, 0.0f, 1.2f);
            CreateOneWay(env.transform, awningSp, "P3_MidAwning", 45.4f, 49.8f, 2.4f, 0.36f);
            CreateOneWay(env.transform, awningSp, "P4_HighAwning", 49.0f, 53.4f, 4.8f, 0.36f);
            CreateSolid(env.transform, groundSp, "P5_RoofDeck_TK2", 54.6f, 58.6f, 6.8f, 0.6f);
            CreateSolid(env.transform, crateSp, "P5_Chimney", 56.1f, 57.1f, 7.8f, 1.0f);

            // PART 2 — Drawio Zone 3 (X: 60.2 ~ 72.2): Main Street Shield + Upper Awning + P7 Transition
            CreateSolid(env.transform, groundSp, "P6_MainStreet_TK3", 60.2f, 66.6f, 0.0f, 1.2f);
            CreateOneWay(env.transform, awningSp, "P6_UpperAwning", 61.0f, 65.0f, 2.6f, 0.36f);
            CreateSolid(env.transform, groundSp, "P7_Transition_TK4", 68.2f, 72.2f, 2.0f, 0.7f);

            // Drawio Zone 4. Open the left entrance for a single jump from P7.
            CreateSolid(env.transform, groundSp, "P8_EliteSquare", 73.8f, 85.4f, 1.2f, 1.2f);
            CreateSolid(env.transform, crateSp, "P8_RightWall", 84.8f, 85.4f, 6.2f, 5.0f);
            CreateOneWay(env.transform, awningSp, "P8_InnerHighDeck", 79.0f, 81.4f, 3.8f, 0.36f);

            // An optional return from P6 for players who ran past the shard.
            CreateOneWay(env.transform, awningSp,"ReturnToRoof",59.4f,61.8f,4.9f,.36f);
            // TWO SHOPS: Mid-street (X=35) + End-street inside Plaza before Exit Door (X=81.6)
            ForestArt.Place("CounterB", env.transform, 35.0f, 1.36f, 0, 2.8f, 2.8f);
            ForestArt.Place("CounterB", env.transform, 81.6f, 2.56f, 0, 2.8f, 2.8f);
            var shopMid = ForestArt.Place("N03", env.transform, 35.0f, 1.16f, 4);
            var shopEnd = ForestArt.Place("N04", env.transform, 81.6f, 2.36f, 4);
            shopMid.sprite = MarketSprites.Get("N01");
            shopEnd.sprite = MarketSprites.Get("N02");
            ui.shopkeepers = new[] { shopMid.transform, shopEnd.transform };

            // Map Fragment on P5 Roof Deck (X=55.2, Y=7.55) — easy to spot & collect along main route
            var shard = ForestArt.Place("P02", env.transform, 55.2f, 7.55f, 6, 1f, 1f);
            ui.fragment = shard.transform;

            // Cat-Ear Exit Door at X = 83.8 (inside Zone 4 plaza)
            GameObject doorGo = new GameObject("ExitDoor");
            doorGo.tag = "ExitDoor";
            doorGo.transform.position = new Vector3(83.8f, 2.2f, 0f);
            SpriteRenderer doorSr = doorGo.AddComponent<SpriteRenderer>();
            doorSr.sprite = doorSp;
            doorSr.sortingOrder = 5;

            // Full-length invisible bottom fall-off terrain kill zone (NO spikes!)
            CreatePitZone(env.transform, "BottomAbyssFallZone", new Vector2(44f, -2.2f), new Vector2(105f, 1.4f));

            // 3 clean checkpoints (trimmed from 7 per feedback)
            Transform cp1 = CreateCheckpoint(cpRoot.transform, cpSp, "CP1_MarketStart", new Vector2(1.4f, 0.7f));
            CreateCheckpoint(cpRoot.transform, cpSp, "CP2_MidShop", new Vector2(36.5f, 0.7f));
            var streetCP = CreateCheckpoint(cpRoot.transform, cpSp, "CP3_Zone3Street", new Vector2(61.0f, 0.7f));
            streetCP.GetComponent<BoxCollider2D>().size = new Vector2(2f, 7f);

            // Contextual Tutorial Prompts (Large, bold, non-blocking)
            CreatePrompt(prompts.transform, "Hint_T0_Move", 2.2f, 1.5f, 3.2f, "A / D   左右移动", KeyCode.None);
            CreatePrompt(prompts.transform, "Hint_T1_Jump", 8.6f, 1.5f, 4.2f, "Space   跳过鱼箱", KeyCode.Space);
            CreatePrompt(prompts.transform, "Hint_Drop",14f,3.7f,4.2f,"S + Space   从棚顶穿下", KeyCode.None);
            CreatePrompt(prompts.transform, "Hint_T2_Roll", 20.5f, 1.5f, 6f, "Shift   翻滚穿过空罐", KeyCode.LeftShift);
            CreatePrompt(prompts.transform, "Hint_T3_Attack", 28.0f, 1.5f, 5f, "连按 J   三连爪", KeyCode.J);
            CreatePrompt(prompts.transform, "Hint_MidShop", 35.0f, 1.5f, 4f, "E   逛摊补给，也可直接走", KeyCode.E);
            CreatePrompt(prompts.transform, "Hint_T3_Push", 39.8f, 1.5f, 4.5f, "K   靠近敌人，向右推下断层", KeyCode.K);
            CreatePrompt(prompts.transform, "Hint_T4_DoubleJump", 43.2f, 2.2f, 5.6f, "Space 起跳   空中再按一次翻墙", KeyCode.None);
            CreatePrompt(prompts.transform, "Hint_T5_Ranged", 50.8f, 5.5f, 5.5f, "Shift 躲开远射，去屋顶拿碎片", KeyCode.None);
            CreatePrompt(prompts.transform, "Hint_T6_Shield", 62.0f, 1.5f, 5.5f, "躲过冲刺，回身 J 打盾兵", KeyCode.None);
            CreatePrompt(prompts.transform, "Hint_T7_Super", 69.8f, 2.8f, 4.5f, "能量满 100   按 F 变身", KeyCode.F);
            CreatePrompt(prompts.transform, "Hint_T8_Elite", 76.5f, 2.5f, 4.5f, "精英无法推落   用 J 迎战", KeyCode.None);

            // Player (HajimiPlayer v1.1 + PlayerVineHandler for S+Space drop-through)
            GameObject player = SpawnPlayer(new Vector2(1.4f, 0.7f), cp1, -2.5f);
            if (player != null) camFollow.target = player.transform;

            // Two training targets and ten regular enemies (added +2 per team lead feedback).
            // Part 1 Tutorial
            SpawnTutorialEnemy(enemyRoot.transform, "E11_Melee", "E01_ClawPractice", 30.8f, 0.0f, 27.5f, 33.0f, 3, false, true);
            SpawnTutorialEnemy(enemyRoot.transform, "E11_Melee", "E01_PushTarget", 41.0f, 0.0f, 38.5f, 41.8f, 3, false, true);
            // Part 2 Drawio Zone 2
            SpawnTutorialEnemy(enemyRoot.transform, "E11_Melee", "E01_P3_Lower", 48.0f, 0.0f, 45.6f, 50.4f, 3, false);
            SpawnTutorialEnemy(enemyRoot.transform, "E11_Melee", "E01_P3_MidAwning", 47.6f, 2.4f, 45.6f, 49.6f, 3, false);
            SpawnTutorialEnemy(enemyRoot.transform, "E12_Ranged", "E02_P4_Awning", 51.2f, 4.8f, 49.2f, 53.2f, 3, false);
            SpawnTutorialEnemy(enemyRoot.transform, "E13_Hybrid", "E03_P5_Roof", 57.8f, 6.8f, 57.1f, 58.6f, 3, false);
            // Part 2 Drawio Zone 3
            SpawnTutorialEnemy(enemyRoot.transform, "E14_Shield", "E04_P6_Shield", 62.6f, 0.0f, 60.4f, 66.4f, 3, false);
            SpawnTutorialEnemy(enemyRoot.transform, "E12_Ranged", "E02_P6_Upper", 63.0f, 2.6f, 61.2f, 64.8f, 3, false);
            SpawnTutorialEnemy(enemyRoot.transform, "E11_Melee", "E01_P6_Lane", 65.6f, 0f, 64.2f, 66.5f, 3, false);
            SpawnTutorialEnemy(enemyRoot.transform, "E11_Melee", "E01_P7_Transition", 70.2f, 2f, 68.3f, 72.1f, 3, false);
            // Part 2 Drawio Zone 4 (Enclosed Elite Plaza)
            SpawnTutorialEnemy(enemyRoot.transform, "E15_Elite", "E05_P8_Elite", 77.6f, 1.2f, 74.6f, 80.8f, 6, true);
            SpawnTutorialEnemy(enemyRoot.transform, "E12_Ranged", "E02_P8_High", 80.2f, 3.8f, 79.2f, 81.2f, 3, false);

            EditorSceneManager.SaveScene(scene, StreetScenePath);
            Debug.Log("[Level1] Saved Level 1 Can Market: " + StreetScenePath);
        }

        [MenuItem("Tools/Hajimi/Build Level 1 Boss Arena")]
        public static void BuildLevel1BossArena()
        {
            Level2SceneBuilders.SetupPhysicsAndLayers();
            Level1NightMarketArt.GenerateAll();
            if (!Directory.Exists(ScenesDir)) Directory.CreateDirectory(ScenesDir);

            Sprite groundSp = LoadArt("MarketGroundTile");
            Sprite crateSp = LoadArt("FishCrate");
            Sprite bgSp = LoadArt("NightMarketBackdrop");

            Sprite bossSp = MarketSprites.Get("Sweep01");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Fixed camera framing the 16U flat arena cleanly
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.6f;
            cam.backgroundColor = new Color(0.08f, 0.07f, 0.15f, 1f);
            camGo.AddComponent<CameraAspect16x9>();
            camGo.AddComponent<AudioListener>();
            MarketSprites.Backdrop(cam);
            camGo.transform.position = new Vector3(0f, 3.6f, -10f);

            GameObject uiGo = new GameObject("Level1DemoUI");
            Level1DemoUI ui = uiGo.AddComponent<Level1DemoUI>();
            ui.isBossArena = true;

            GameObject env = new GameObject("ArenaEnvironment");
            CreateTiledDecor(env.transform, bgSp, "NightMarketBackdrop", 0f, 4.2f, 24f, 13f, Color.white, -20);

            // Flat 16U night-market ground [-8, +8], NO PITS!
            CreateSolid(env.transform, groundSp, "ArenaFloor_Flat", -9.5f, 9.5f, 0.0f, 1.2f);
            CreateSolid(env.transform, crateSp, "ArenaWall_Left", -10.5f, -8.0f, 8.5f, 9.7f);
            CreateSolid(env.transform, crateSp, "ArenaWall_Right", 8.0f, 10.5f, 8.5f, 9.7f);

            Sprite bossAwningSp = LoadArt("MarketAwning");
            CreateOneWay(env.transform, bossAwningSp, "LeftStall", -8f, -5.4f, 1.5f, 0.32f);
            CreateOneWay(env.transform, bossAwningSp, "RightStall", 5.4f, 8f, 1.5f, 0.32f);
            // 3 extra vertical platforms for energy drops & ranged minions
            CreateOneWay(env.transform, bossAwningSp, "MidLeftAwning", -4.6f, -2.0f, 3.2f, 0.32f);
            CreateOneWay(env.transform, bossAwningSp, "MidRightAwning", 2.0f, 4.6f, 3.2f, 0.32f);
            CreateOneWay(env.transform, bossAwningSp, "CenterHighAwning", -1.8f, 1.8f, 4.9f, 0.32f);

            // SpawnPoint & Player at X = -4.5 (boss starts on the right)
            GameObject spGo = new GameObject("PlayerSpawnPoint");
            spGo.transform.position = new Vector3(-4.5f, 0.7f, 0f);
            SpawnPlayer(new Vector2(-4.5f, 0.7f), spGo.transform, -4f);

            // Guardian Boss: Long-Neck Cat at X = +6.6 (normalized 1.18x base scale)
            GameObject bossGo = new GameObject("Boss_LongNeckCat");
            bossGo.transform.position = new Vector3(6.6f, 1.12f, 0f);
            bossGo.transform.localScale = new Vector3(1.18f, 1.18f, 1f);
            bossGo.layer = 7;
            bossGo.tag = "Boss";
            Rigidbody2D rb = bossGo.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            BoxCollider2D bc = bossGo.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(1.3f, 1.8f);
            SpriteRenderer bsr = bossGo.AddComponent<SpriteRenderer>();
            bsr.sprite = bossSp;
            bsr.sortingOrder = 12;
            BossLongNeckController bossCtrl = bossGo.AddComponent<BossLongNeckController>();
            bossCtrl.visual = bsr;

            // Phase 1 (2 ranged) + Phase 2 (2 ranged) minions on platforms & random Cat Energy drops
            GameObject bossMinionsRoot = new GameObject("BossRangedMinions");
            GameObject p1Left = SpawnBossRangedMinion(bossMinionsRoot.transform, "P1_Ranged_Left", -3.3f, 3.2f, -4.5f, -2.1f, true);
            GameObject p1Right = SpawnBossRangedMinion(bossMinionsRoot.transform, "P1_Ranged_Right", 3.3f, 3.2f, 2.1f, 4.5f, true);
            GameObject p2Left = SpawnBossRangedMinion(bossMinionsRoot.transform, "P2_Ranged_Left", -3.3f, 3.2f, -4.5f, -2.1f, false);
            GameObject p2Right = SpawnBossRangedMinion(bossMinionsRoot.transform, "P2_Ranged_Right", 3.3f, 3.2f, 2.1f, 4.5f, false);

            GameObject dropMgrGo = new GameObject("BossArenaDropManager");
            BossArenaDropManager dropMgr = dropMgrGo.AddComponent<BossArenaDropManager>();
            dropMgr.platformDropPoints = new[]
            {
                new Vector3(-6.7f, 1.5f, 0f),
                new Vector3(6.7f, 1.5f, 0f),
                new Vector3(-3.3f, 3.2f, 0f),
                new Vector3(3.3f, 3.2f, 0f),
                new Vector3(0.0f, 4.9f, 0f)
            };
            dropMgr.phase1Minions = new[] { p1Left, p1Right };
            dropMgr.phase2Minions = new[] { p2Left, p2Right };

            EditorSceneManager.SaveScene(scene, BossScenePath);
            Debug.Log("[Level1] Saved Level 1 Boss Arena: " + BossScenePath);
        }

        [MenuItem("Tools/Hajimi/Build All Levels (L1 + L2) & Export EXE")]
        public static void BuildAllLevelsAndExportExe()
        {
            BuildCanMarket();
            BuildLevel1BossArena();
            // Keep the existing forest scenes intact during integration builds.

            string[] allScenes =
            {
                StreetScenePath,
                BossScenePath,
                "Assets/Level2_ManboForest/Scenes/Level2_CombatRoom.unity",
                "Assets/Level2_ManboForest/Scenes/Level2_BossArena.unity"
            };

            EditorBuildSettingsScene[] buildScenes = new EditorBuildSettingsScene[allScenes.Length];
            for (int i = 0; i < allScenes.Length; i++)
                buildScenes[i] = new EditorBuildSettingsScene(allScenes[i], true);
            EditorBuildSettings.scenes = buildScenes;

            PlayerSettings.productName = "Hajimi_L1_L2_Demo";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;

            bool qa = System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-marketQA")>=0;
            string outDir = qa ? "Logs/MarketQA" : "Builds/Hajimi_L1_L2_Demo";
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);
            string exePath = outDir + "/Hajimi_L1_L2_Demo.exe";

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = allScenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                extraScriptingDefines = qa ? new[]{"MARKET_QA"} : new string[0],
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log("[Level1+2] BUILD SUCCEEDED: " + Path.GetFullPath(exePath));
            }
            else
            {
                Debug.LogError("[Level1+2] BUILD FAILED: " + report.summary.result);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        private static GameObject SpawnPlayer(Vector2 pos, Transform spawnPoint, float fallBelowY)
        {
            GameObject prefab = (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/HajimiV11/Prefabs/HajimiPlayer.prefab") ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/HajimiPlayer.prefab"));
            if (prefab == null) return null;
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.position = new Vector3(pos.x, pos.y, 0f);
            instance.tag = "Player";
            if (instance.GetComponent<PlayerVineHandler>() == null)
                instance.AddComponent<PlayerVineHandler>();
            PlayerExtraActions extra = instance.GetComponent<PlayerExtraActions>();
            if (extra != null)
            {
                extra.spawnPoint = spawnPoint;
                extra.fallBelowY = fallBelowY;
                extra.enableTestEnergyKey = true;
            }
            PlayerTestHealth health = instance.GetComponent<PlayerTestHealth>();
            if (health != null)
            {
                health.showTestHud = true;
                health.enableTestResetKey = false;
            }
            return instance;
        }

        private static GameObject SpawnBossRangedMinion(Transform parent, string objName, float x, float floorY, float minX, float maxX, bool startActive)
        {
            string path = "Assets/XuEnemyKit/Prefabs/E12_Ranged.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return null;
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = objName;
            go.transform.position = new Vector3(x, floorY + 0.02f, 0f);
            XuEnemyAgent agent = go.GetComponent<XuEnemyAgent>();
            if (agent != null)
            {
                agent.displayName = "夜市远程小兵";
                agent.hitsToDefeat = 2;
                agent.summoned = true;
                agent.platformMinX = minX;
                agent.platformMaxX = maxX;
                agent.platformFloorY = floorY;
                agent.fallBelowY = -4.0f;
                agent.groundMask = 1 << 6;
                agent.customPortrait = MarketSprites.Get("E02");
                agent.customAttack = MarketSprites.Attack("E02A");
                agent.customProjectile = MarketSprites.Get("E02Shot");
                PrefabUtility.RecordPrefabInstancePropertyModifications(agent);
            }
            go.SetActive(startActive);
            return go;
        }

        private static void SpawnTutorialEnemy(Transform parent, string prefabName, string objName, float x, float floorY, float minX, float maxX, int hp, bool isElite, bool trainingEnemy = false)
        {
            string path = "Assets/XuEnemyKit/Prefabs/" + prefabName + ".prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return;
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = objName;
            go.transform.position = new Vector3(x, floorY + 0.02f, 0f);
            XuEnemyAgent agent = go.GetComponent<XuEnemyAgent>();
            if (agent != null)
            {
                agent.displayName = objName;
                agent.hitsToDefeat = hp;
                agent.platformMinX = minX;
                agent.platformMaxX = maxX;
                agent.platformFloorY = floorY;
                agent.fallBelowY = -2.0f;
                agent.isEliteFenced = isElite;
                agent.groundMask = 1 << 6;
                string id=objName.Substring(0,3);
                agent.customPortrait=MarketSprites.Get(id);
                agent.customAttack=MarketSprites.Attack(id+"A");
                if(id=="E03") agent.customSecondary=MarketSprites.Attack(id+"B");
                if(id=="E02" || id=="E03") agent.customProjectile=MarketSprites.Get(id+"Shot");
                if(objName=="E01_PushTarget") agent.patrolSpeed=.15f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(agent);
                var durability = go.AddComponent<MarketDurability>();
                durability.hits = hp;
                durability.trainingEnemy = trainingEnemy;
            }
        }

        private static void CreatePrompt(Transform parent, string name, float cx, float cy, float width, string text, KeyCode dismissKey)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(cx, cy, 0f);
            BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
            bc.isTrigger = true;
            bc.size = new Vector2(width, 4.0f);
            Level1TutorialPrompt p = go.AddComponent<Level1TutorialPrompt>();
            p.promptText = text;
            p.dismissKey = dismissKey;
        }

        private static void CreateSolid(Transform parent, Sprite sp, string name, float x1, float x2, float topY, float height)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.layer = 6;
            float w = x2 - x1;
            go.transform.position = new Vector3((x1 + x2) * 0.5f, topY - height * 0.5f, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(w, height);
            sr.sortingOrder = 0;
            BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(w, height);
        }

        private static void CreateOneWay(Transform parent, Sprite sp, string name, float x1, float x2, float topY, float height)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.layer = 6;
            go.tag = "OneWayPlatform";
            float w = x2 - x1;
            go.transform.position = new Vector3((x1 + x2) * 0.5f, topY - height * 0.5f, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(w, height);
            sr.sortingOrder = 1;
            BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(w, height);
            bc.usedByEffector = true;
            PlatformEffector2D pe = go.AddComponent<PlatformEffector2D>();
            pe.useOneWay = true;
            pe.surfaceArc = 160f;
        }

        private static Transform CreateCheckpoint(Transform parent, Sprite sp, string name, Vector2 pos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
            bc.isTrigger = true;
            bc.size = new Vector2(1.5f, 4.0f);
            ZoneCheckpoint cp = go.AddComponent<ZoneCheckpoint>();
            cp.zoneName = name;
            cp.respawnMarker = go.transform;

            GameObject flag = new GameObject("FlagVisual");
            flag.transform.SetParent(go.transform, false);
            flag.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            SpriteRenderer sr = flag.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = 2;
            return go.transform;
        }

        private static void CreatePitZone(Transform parent, string name, Vector2 center, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.tag = "Hazard";
            go.transform.position = new Vector3(center.x, center.y, 0f);
            BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
            bc.isTrigger = true;
            bc.size = size;
            go.AddComponent<PitTestZone>();
        }

        private static void CreateTiledDecor(Transform parent, Sprite sp, string name, float cx, float cy, float w, float h, Color col, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(cx, cy, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(w, h);
            sr.color = col;
            sr.sortingOrder = order;
        }
    }
}
#endif

