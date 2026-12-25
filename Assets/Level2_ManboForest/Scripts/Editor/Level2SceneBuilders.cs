#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Level2ManboForest
{
    public static class Level2SceneBuilders
    {
        private const string ScenesDir = "Assets/Level2_ManboForest/Scenes";
        private const string CombatScenePath = ScenesDir + "/Level2_CombatRoom.unity";
        private const string BossScenePath = ScenesDir + "/Level2_BossArena.unity";

        private static Sprite LoadArt(string name)
        {
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(Level2PixelArtGenerator.ArtFolder + "/" + name + ".png");
            if (s == null)
            {
                Level2PixelArtGenerator.GenerateAll();
                s = AssetDatabase.LoadAssetAtPath<Sprite>(Level2PixelArtGenerator.ArtFolder + "/" + name + ".png");
            }
            return s;
        }

        [MenuItem("Tools/Hajimi/Setup Tags & Layers")]
        public static void SetupPhysicsAndLayers()
        {
            // The L03/L04 project already names layers 6-8 but omits the forest tags.
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = settings.FindProperty("layers");
            string[] names = { "Ground", "Enemy", "EnemyOnlyBarrier", "Player", "Projectile", "Interactable" };
            for (int i = 0; i < names.Length; i++)
            {
                int index = 6 + i;
                var slot = layers.GetArrayElementAtIndex(index);
                int existing = LayerMask.NameToLayer(names[i]);
                if ((!string.IsNullOrEmpty(slot.stringValue) && slot.stringValue != names[i]) ||
                    (existing >= 0 && existing != index))
                    throw new System.InvalidOperationException($"Layer {index} requires {names[i]}, found '{slot.stringValue}' (existing index {existing}).");
                slot.stringValue = names[i];
            }
            var tags = settings.FindProperty("tags");
            foreach (string tag in new[] { "Enemy", "Boss", "OneWayPlatform", "Vine", "Hazard", "Bomb", "ExitDoor" })
            {
                if (System.Array.IndexOf(UnityEditorInternal.InternalEditorUtility.tags, tag) >= 0) continue;
                int index = tags.arraySize++;
                tags.GetArrayElementAtIndex(index).stringValue = tag;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
            Physics2D.IgnoreLayerCollision(7, 7, true);
            Physics2D.IgnoreLayerCollision(7, 6, false);
            for (int layer = 0; layer < 32; layer++)
                Physics2D.IgnoreLayerCollision(layer, 8, layer != 7);
            AssetDatabase.SaveAssets();
            Debug.Log("[Level2] Physics2D collision matrix configured.");
        }

        [MenuItem("Tools/Hajimi/Build Level 2 Combat Room")]
        public static void BuildCombatRoom()
        {
            SetupPhysicsAndLayers();
            Level2PixelArtGenerator.GenerateAll();
            if (!Directory.Exists(ScenesDir)) Directory.CreateDirectory(ScenesDir);

            Sprite groundSp = LoadArt("ForestGroundTile");
            Sprite bridgeSp = LoadArt("ForestOneWayBridge");
            Sprite barkSp = LoadArt("ForestBarkWall");

            Sprite vineSp = ForestArt.Get("Vine");
            Sprite doorSp = ForestArt.Get("Door");
            Sprite cpSp = LoadArt("CheckpointFlag");


            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.6f;
            cam.backgroundColor = new Color(0.08f, 0.17f, 0.14f, 1f);
            camGo.AddComponent<CameraAspect16x9>();
            camGo.AddComponent<AudioListener>();
            CameraFollow2D camFollow = camGo.AddComponent<CameraFollow2D>();
            camFollow.minBounds = new Vector2(8f, 5.5f);
            camFollow.maxBounds = new Vector2(67f, 13.5f);
            camGo.transform.position = new Vector3(8f, 5.5f, -10f);

            // UI Manager
            GameObject uiGo = new GameObject("Level2DemoUI");
            Level2DemoUI ui = uiGo.AddComponent<Level2DemoUI>();
            ui.isBossArena = false;

            GameObject geoRoot = new GameObject("Environment");
            GameObject vineRoot = new GameObject("Vines");
            GameObject cpRoot = new GameObject("Checkpoints");
            GameObject enemyRoot = new GameObject("Enemies");

            ForestArt.Background(cam);
            void Ground(string id,float left,float right,float y) =>
                CreateSolid(geoRoot.transform,groundSp,id,left,right,y,1);
            void Branch(string id,float left,float right,float y) =>
                CreateOneWay(geoRoot.transform,bridgeSp,id,left,right,y,.32f);
            void Vine(int id,float x,float bottom,float top) =>
                CreateVine(vineRoot.transform,vineSp,"Vine_"+id,x,bottom,top);

            // Shield below the first ledge. A missed push never blocks the route.
            Ground("P1_Start", -1, 4, 4.6f);
            Ground("P2_Shield", 4.1f, 8.9f, 2.4f);
            Ground("P3_Rise", 10, 15, 4.7f);
            Branch("P4_Fork", 16.3f,21,7);
            Branch("P5_Crown",22,26,9.3f);
            Ground("Catch_01",16,24,2.4f);
            Branch("Return_01",18,21,4.7f);
            Vine(1,23.8f,3.2f,9.7f);
            Vine(2,27.8f,7.6f,11);
            Ground("P6_Refuge",29,36,7);
            Branch("P7_Takeoff",37,40,9.3f);
            Vine(3,41.7f,9.5f,13);
            Vine(4,44.6f,9.5f,13);
            Vine(5,47.5f,9.5f,13);
            Ground("Catch_02",37,49,4.7f);
            Branch("Return_02",43,46,7);
            Ground("P8_Canopy",49.4f,54.8f,9.3f);
            Vine(6,53.9f,5.6f,9.6f);
            Ground("P9_LowerDeck",55.5f,60,5);
            Branch("P10_Ascend",61,64,7.3f);
            Vine(7,63.8f,8.3f,11.3f);
            Ground("P11_EliteTower",65,75,9.6f);
            CreateSolid(geoRoot.transform,barkSp,"P11_RightWall",74,75,14,4.4f);

            var crate = new GameObject("PushCrate");
            crate.layer = 7;
            crate.transform.position = new Vector3(3.3f,5.1f,0);
            var boxArt = crate.AddComponent<SpriteRenderer>();
            boxArt.sprite = LoadArt("PushCrate");
            boxArt.sortingOrder = 6;
            crate.AddComponent<BoxCollider2D>().isTrigger = true;
            crate.AddComponent<ForestCrate>().visual = boxArt;

            ForestArt.Place("CounterB",geoRoot.transform,32,8.36f,0,2.8f,2.8f);
            ForestArt.Place("CounterB",geoRoot.transform,70,10.96f,0,2.8f,2.8f);
            ForestArt.Place("N03",geoRoot.transform,32,8.16f,4);
            ForestArt.Place("N04",geoRoot.transform,70,10.76f,4);
            var shard = ForestArt.Place("P02",geoRoot.transform,24,10.1f,6,1,1);
            ui.fragment = shard.transform;
            ui.shopkeepers = new[] {geoRoot.transform.Find("N03"),geoRoot.transform.Find("N04")};
            // Cat-ear Exit Door
            GameObject doorGo = new GameObject("ExitDoor");
            doorGo.tag = "ExitDoor";
            doorGo.transform.position = new Vector3(72.3f, 10.6f, 0f);
            SpriteRenderer doorSr = doorGo.AddComponent<SpriteRenderer>();
            doorSr.sprite = doorSp;
            doorSr.sortingOrder = 5;
            BoxCollider2D doorCol = doorGo.AddComponent<BoxCollider2D>();
            doorCol.isTrigger = true;
            doorCol.size = new Vector2(1.4f, 2.0f);
            ExitDoorController doorCtrl = doorGo.AddComponent<ExitDoorController>();
            doorCtrl.doorVisual = doorSr;
            doorCtrl.lockedColor = new Color(0.65f, 0.55f, 0.65f, 1f);
            doorCtrl.unlockedColor = Color.white;
            doorCtrl.nextSceneName = "Level2_BossArena";

            // Checkpoints (Zone 1..5)
            Transform cp1 = CreateCheckpoint(cpRoot.transform, cpSp, "CP1_Zone1", new Vector2(1.4f, 5.2f));
            CreateCheckpoint(cpRoot.transform, cpSp, "CP2_Zone2", new Vector2(16.8f, 7.6f));
            CreateCheckpoint(cpRoot.transform, cpSp, "CP3_Zone3", new Vector2(31.0f, 7.6f));
            CreateCheckpoint(cpRoot.transform, cpSp, "CP4_Zone4", new Vector2(49.9f, 9.9f));
            CreateCheckpoint(cpRoot.transform, cpSp, "CP5_Zone5", new Vector2(65.4f, 10.2f));

            // Bottom Fall-Off Terrain Kill Zone (no spikes — pure abyss fall)
            CreatePitZone(geoRoot.transform, "BottomFallZone", new Vector2(38f, -1.2f), new Vector2(88f, 1.2f));

            // Player (HajimiPlayer v1.1 + Level 2 VineHandler)
            GameObject player = SpawnPlayer(new Vector2(1.4f, 5.2f), cp1, -1.0f);
            if (player != null) camFollow.target = player.transform;

            // Keep the five kit IDs and use the forest portraits and attack sets.
            void Enemy(int id,string label,float x,float y,float left,float right)
            {
                string prefab = new[]{"E11_Melee","E12_Ranged","E13_Hybrid","E14_Shield","E15_Elite"}[id-6];
                SpawnXuEnemy(enemyRoot.transform,prefab,"E"+id.ToString("00")+"_"+label,x,y,left,right,id==10);
            }
            Enemy(9,"Crate",5.6f,2.4f,4.1f,8.9f);
            Enemy(6,"Rise",13,4.7f,10,15);
            Enemy(7,"Fork",19,7,16.3f,21);
            Enemy(6,"Crown",25,9.3f,22,26);
            Enemy(8,"Takeoff",39,9.3f,37,40);
            Enemy(6,"Valley",41,4.7f,37,49);
            Enemy(7,"Canopy",52.7f,9.3f,49.4f,54.8f);
            Enemy(9,"Deck",58,5,55.5f,60);
            Enemy(8,"Tower",62.6f,7.3f,61,64);
            Enemy(10,"Elite",67.6f,9.6f,65,69.4f);

            EditorSceneManager.SaveScene(scene, CombatScenePath);
            Debug.Log("[Level2] Saved Combat Room with pixel art: " + CombatScenePath);
        }

        [MenuItem("Tools/Hajimi/Build Level 2 Boss Arena")]
        public static void BuildBossArena()
        {
            SetupPhysicsAndLayers();
            Level2PixelArtGenerator.GenerateAll();
            if (!Directory.Exists(ScenesDir)) Directory.CreateDirectory(ScenesDir);

            Sprite groundSp = LoadArt("ForestGroundTile");
            Sprite bridgeSp = LoadArt("ForestOneWayBridge");
            Sprite barkSp = LoadArt("ForestBarkWall");
            Sprite vineSp = ForestArt.Get("Vine");

            Sprite bushSp = ForestArt.Get("L02-DEC2");
            Sprite bossSp = ForestArt.Get("OwlIdle");


            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Fixed Panoramic Camera framing 26U x 12U arena with clean margin for top Boss HP bar
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.4f;
            cam.backgroundColor = new Color(0.07f, 0.14f, 0.16f, 1f);
            camGo.AddComponent<CameraAspect16x9>();
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 5.4f, -10f);

            // UI Manager
            GameObject uiGo = new GameObject("Level2DemoUI");
            Level2DemoUI ui = uiGo.AddComponent<Level2DemoUI>();
            ui.isBossArena = true;

            GameObject geoRoot = new GameObject("ArenaEnvironment");
            GameObject vineRoot = new GameObject("Vines");
            GameObject bushRoot = new GameObject("Bushes");

            // Forest backdrop
            ForestArt.Background(cam);

            // Floor segments [-13, -1.5] and [+1.5, +13]
            CreateSolid(geoRoot.transform, groundSp, "Floor_Left", -13.0f, -1.5f, 0.0f, 1.0f);
            CreateSolid(geoRoot.transform, groundSp, "Floor_Right", 1.5f, 13.0f, 0.0f, 1.0f);
            // Left & Right Forest Walls
            CreateSolid(geoRoot.transform, barkSp, "Wall_Left", -14.2f, -13.0f, 12.5f, 13.8f);
            CreateSolid(geoRoot.transform, barkSp, "Wall_Right", 13.0f, 14.2f, 12.5f, 13.8f);
            // Central Chasm Fall-Off Zone (no spikes — pure abyss fall)
            CreatePitZone(geoRoot.transform, "CentralChasmFallZone", new Vector2(0f, -1.8f), new Vector2(3.0f, 1.2f));

            // 7 OneWayPlatforms
            CreateOneWay(geoRoot.transform, bridgeSp, "Plat_L1_Stump", -11.8f, -8.5f, 1.8f, 0.4f);
            CreateOneWay(geoRoot.transform, bridgeSp, "Plat_R1_Stump", 8.5f, 11.8f, 1.8f, 0.4f);
            CreateOneWay(geoRoot.transform, bridgeSp, "Plat_L2_VineBridge", -7.5f, -3.5f, 3.6f, 0.4f);
            CreateOneWay(geoRoot.transform, bridgeSp, "Plat_R2_VineBridge", 3.5f, 7.5f, 3.6f, 0.4f);
            CreateOneWay(geoRoot.transform, bridgeSp, "Plat_L3_Lookout", -11.2f, -8.0f, 5.5f, 0.4f);
            CreateOneWay(geoRoot.transform, bridgeSp, "Plat_R3_Lookout", 8.0f, 11.2f, 5.5f, 0.4f);
            CreateOneWay(geoRoot.transform, bridgeSp, "Plat_Center_Canopy", -2.4f, 2.4f, 5.2f, 0.4f);

            // 2 Vertical Vines at x = -10.2 and +10.2 (y = 1.8 ~ 5.6)
            CreateVine(vineRoot.transform, vineSp, "Vine_Left", -10.2f, 1.8f, 5.6f);
            CreateVine(vineRoot.transform, vineSp, "Vine_Right", 10.2f, 1.8f, 5.6f);

            // Overhead Canopy visual (y = 10.2 ~ 12.2)
            for(int i=-8;i<=8;i++)
            {
                var leaves=ForestArt.Place("L02-DEC2",geoRoot.transform,i*1.7f,12.6f+.22f*Mathf.Cos(i*2),20,3.7f,4);
                leaves.flipY=true;
                leaves.color=new Color(.35f,.57f,.47f);
            }

            // 6 BushSpawnPoints
            Vector2[] bushCoords =
            {
                new Vector2(-5.5f, 0.0f), new Vector2(5.5f, 0.0f),
                new Vector2(-5.5f, 3.6f), new Vector2(5.5f, 3.6f),
                new Vector2(-9.6f, 5.5f), new Vector2(9.6f, 5.5f)
            };
            Transform[] bushes = new Transform[bushCoords.Length];
            for (int i = 0; i < bushCoords.Length; i++)
            {
                GameObject b = new GameObject("BushSpawn_" + (i + 1));
                b.transform.SetParent(bushRoot.transform);
                b.transform.position = new Vector3(bushCoords[i].x, bushCoords[i].y, 0f);
                GameObject vis = new GameObject("BushVisual");
                vis.transform.SetParent(b.transform, false);
                vis.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                SpriteRenderer sr = vis.AddComponent<SpriteRenderer>();
                sr.sprite = bushSp;
                vis.transform.localScale = Vector3.one * 1.4f;
                sr.color = Color.white;
                sr.sortingOrder = -1;
                bushes[i] = b.transform;
            }

            // SpawnPoint & Player
            GameObject spGo = new GameObject("PlayerSpawnPoint");
            spGo.transform.position = new Vector3(-5.0f, 0.8f, 0f);
            SpawnPlayer(new Vector2(-5.0f, 0.8f), spGo.transform, -2.5f);

            // Boss LaoWu (B02)
            GameObject bossGo = new GameObject("Boss_LaoWu_B02");
            bossGo.transform.position = new Vector3(6.5f, 1.0f, 0f);
            bossGo.layer = 7;
            bossGo.tag = "Boss";
            Rigidbody2D bossRb = bossGo.AddComponent<Rigidbody2D>();
            bossRb.gravityScale = 3f;
            bossRb.constraints = RigidbodyConstraints2D.FreezeRotation;
            BoxCollider2D bossCol = bossGo.AddComponent<BoxCollider2D>();
            bossCol.size = new Vector2(1.4f, 1.55f);
            SpriteRenderer bossSr = bossGo.AddComponent<SpriteRenderer>();
            bossSr.sprite = bossSp;
            bossSr.color = Color.white;
            bossSr.sortingOrder = 12;
            BossLaoWuController bossCtrl = bossGo.AddComponent<BossLaoWuController>();
            bossCtrl.visual = bossSr;
            bossGo.AddComponent<LaoWuArt>();
            bossCtrl.bushSpawnPoints = bushes;

            // Bomb Minion Spawner
            GameObject spawnerGo = new GameObject("BombMinionSpawner");
            BombMinionSpawner spawner = spawnerGo.AddComponent<BombMinionSpawner>();
            spawner.bushSpawnPoints = bushes;

            EditorSceneManager.SaveScene(scene, BossScenePath);
            Debug.Log("[Level2] Saved Boss Arena with pixel art: " + BossScenePath);
        }

        [MenuItem("Tools/Hajimi/Rebuild Both Scenes (With Pixel Art)")]
        public static void RebuildBothScenes()
        {
            BuildCombatRoom();
            BuildBossArena();
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(CombatScenePath, true),
                new EditorBuildSettingsScene(BossScenePath, true)
            };
            Debug.Log("[Level2] Both Level 2 scenes rebuilt with pixel art!");
        }

        [MenuItem("Tools/Hajimi/Build Demo EXE (Combat + Boss)")]
        public static void BuildAllAndExportWindowsExe()
        {
            RebuildBothScenes();

            PlayerSettings.productName = "Hajimi_Level2_ManboForest_Demo";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;

            bool replay = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-forestReplay") >= 0;
            string outDir = replay ? "Logs/ForestQA" : "Builds/Level2_ManboForest_Demo";
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);
            string exePath = outDir + "/Hajimi_Level2_Demo.exe";

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { CombatScenePath, BossScenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                extraScriptingDefines = replay ? new[] {"FOREST_REPLAY"} : new string[0],
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log("[Level2] BUILD SUCCEEDED: " + Path.GetFullPath(exePath));
            }
            else
            {
                Debug.LogError("[Level2] BUILD FAILED: " + report.summary.result);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        private static GameObject SpawnPlayer(Vector2 pos, Transform spawnPoint, float fallBelowY)
        {
            GameObject prefab = (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/HajimiV11/Prefabs/HajimiPlayer.prefab") ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/HajimiPlayer.prefab"));
            if (prefab == null)
            {
                Debug.LogError("Missing Assets/Prefabs/HajimiPlayer.prefab!");
                return null;
            }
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

        private static void SpawnXuEnemy(Transform parent, string prefabName, string objName, float x, float floorY, float minX, float maxX, bool isElite)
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
                agent.platformMinX = minX;
                agent.platformMaxX = maxX;
                agent.platformFloorY = floorY;
                agent.fallBelowY = -1.0f;
                agent.isEliteFenced = isElite;
                agent.groundMask = 1 << 6;
                if (objName == "E09_Crate") agent.patrolSpeed = .12f;
                ForestArt.Skin(agent,objName.Substring(0,3));
            }
        }

        private static void CreateSolid(Transform parent, Sprite sp, string name, float x1, float x2, float topY, float height)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.layer = 6; // Ground
            float w = x2 - x1;
            go.transform.position = new Vector3((x1 + x2) * 0.5f, topY - height * 0.5f, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(w, height);
            sr.sortingOrder = 0;
            if (sp.name == "ForestGroundTile")
            {
                sr.enabled = false;
                ForestArt.Surface(go,w,height,false);
            }
            BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(w, height);
        }

        private static void CreateOneWay(Transform parent, Sprite sp, string name, float x1, float x2, float topY, float height)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.layer = 6; // Ground
            go.tag = "OneWayPlatform";
            float w = x2 - x1;
            go.transform.position = new Vector3((x1 + x2) * 0.5f, topY - height * 0.5f, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(w, height);
            sr.sortingOrder = 1;
            sr.enabled = false;
            ForestArt.Surface(go,w,height,true);
            BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(w, height);
            bc.usedByEffector = true;
            PlatformEffector2D pe = go.AddComponent<PlatformEffector2D>();
            pe.useOneWay = true;
            pe.surfaceArc = 160f;
        }

        private static void CreateVine(Transform parent, Sprite sp, string name, float centerX, float bottomY, float topY)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.tag = "Vine";
            go.layer = 11; // Interactable
            float h = topY - bottomY;
            go.transform.position = new Vector3(centerX, (bottomY + topY) * 0.5f, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(0.5f, h);
            ForestArt.Place("L02-DEC2",go.transform,0,h/2,2,1.35f,1);
            sr.sortingOrder = 3;
            BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
            bc.isTrigger = true;
            bc.size = new Vector2(0.7f, h);
        }

        private static Transform CreateCheckpoint(Transform parent, Sprite sp, string name, Vector2 pos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
            bc.isTrigger = true;
            bc.size = new Vector2(1.5f, 3.0f);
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

