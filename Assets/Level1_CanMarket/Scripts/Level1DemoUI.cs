using UnityEngine;
using UnityEngine.SceneManagement;
using Level2ManboForest;

namespace Level1CanMarket
{
    /// <summary>
    /// Unified HUD, Mid + End Night-Market Shops, Contextual Tutorial Banner,
    /// Boss HP Bar, and Seamless Level 1 -> Level 2 Scene Flow.
    /// </summary>
    public class Level1DemoUI : MonoBehaviour
    {
        public bool isBossArena = false;
        public string streetScene = "Level1_CanMarket";
        public string bossScene = "Level1_BossArena";
        public string level2Scene = "Level2_CombatRoom";
        public string level2BossScene = "Level2_BossArena";

        public Transform fragment;
        public Transform guideNpc;
        public Transform[] shopkeepers;
        public int requiredKillsToUnlock = 3;

        private static int fishCoins;
        private static int carriedBuffs;
        private static string activeHint = "";

        private bool trialUsed, trialRunning;
        private int kills;
        private bool hasFragment;
        BossLongNeckController guardian;
        private int bossHp = 15;
        private int bossMaxHp = 15;
        private int bossPhase = 1;

        private int shopIndex = -1;
        private int nearbyShop = -1;
        private bool paused;
        private bool cleared;
        private bool playerNearDoor;
        private bool playerNearGuide;
        private string toastMsg = "";
        private float toastUntil;

        private static readonly string[] products =
        {
            "热罐头饮  ·  猫咪能量 +35",
            "软垫猫鞋  ·  闪避冷却 -20%",
            "夜市护符  ·  受击无敌 +0.4s"
        };
        private static readonly int[] prices = { 3, 6, 9 };
        private readonly bool[] sold = new bool[6];

        private PlayerTestHealth playerHealth;
        private PlayerExtraActions playerExtra;
        private Transform exitDoor;

        private static Level1DemoUI instance;
        public static void ShowHint(string text) { activeHint = text; }
        public static void ClearHint(string text) { if (activeHint == text) activeHint = ""; }
        public static void ShowToastStatic(string msg) { if (instance != null) instance.ShowToast(msg); }

        private void OnEnable()
        {
            XuEnemyAgent.Defeated += OnEnemyDefeated;
            GameEvents.OnBossHPChanged += OnBossHPChanged;
            GameEvents.OnLevelCleared += OnLevelCleared;
        }

        private void OnDisable()
        {
            XuEnemyAgent.Defeated -= OnEnemyDefeated;
            GameEvents.OnBossHPChanged -= OnBossHPChanged;
            GameEvents.OnLevelCleared -= OnLevelCleared;
            Time.timeScale = 1f;
        }

        private void Start()
        {
            instance = this;
            guardian=FindObjectOfType<BossLongNeckController>();
            playerHealth = FindObjectOfType<PlayerTestHealth>();
            playerExtra = FindObjectOfType<PlayerExtraActions>();
            GameObject doorObj = GameObject.FindGameObjectWithTag("ExitDoor");
            if (doorObj != null) exitDoor = doorObj.transform;

            if (!isBossArena)
            {
                EnemyPerceptionSensor.GlobalShowVisionCones = false;
                fishCoins = 4; // Give 4 starter coins so players can try the mid-street shop easily
                carriedBuffs = 0;
                activeHint = "A / D  移动，沿亮灯的罐头夜市前进";
            }
            else
            {
                ApplyBuffs();
                if ((carriedBuffs & 1) != 0 && playerExtra != null) playerExtra.AddEnergy(35f);
                activeHint = "等它低头，再抓！";
            }
        }

        private void ApplyBuffs()
        {
            if ((carriedBuffs & 2) != 0 && playerExtra != null) playerExtra.rollCooldown = 0.4f;
            if ((carriedBuffs & 4) != 0 && playerHealth != null) playerHealth.invincibilitySeconds = 1.4f;
        }

        private void OnEnemyDefeated(XuEnemyAgent enemy, bool isEnvKill, int coins)
        {
            bool training = enemy.TryGetComponent<MarketDurability>(out var durability) && durability.trainingEnemy;
            if (!training) kills++;
            Debug.Log($"Market kills {kills} {enemy.name} training={training} environment={isEnvKill}");
            fishCoins += coins + (isEnvKill ? 1 : 0);
            if (isEnvKill && playerExtra != null) playerExtra.AddEnergy(15f);
            ShowToast(isEnvKill ? "推落地形杀！+1 额外币 & +15 能量" : "击败敌人！+" + coins + " 鱼干币");
        }

        private void OnBossHPChanged(int cur, int max, int phase)
        {
            bossHp = cur;
            bossMaxHp = max;
            bossPhase = phase;
        }

        private void OnLevelCleared(string roomName)
        {
            if (roomName == "Level1_BossArena")
            {
                fishCoins += 20;
                cleared = true;
                Time.timeScale = 0f;
            }
        }

        private void ShowToast(string msg)
        {
            toastMsg = msg;
            toastUntil = Time.unscaledTime + 2.5f;
        }

        private bool IsDoorUnlocked()
        {
            return hasFragment && kills >= requiredKillsToUnlock;
        }

        private void BuyItem(int slot)
        {
            int idx = shopIndex * 3 + slot;
            if (sold[idx] || (slot > 0 && (carriedBuffs & (1 << slot)) != 0))
            {
                ShowToast("已经购买过了");
                return;
            }
            if (fishCoins < prices[slot])
            {
                ShowToast("鱼干币不足");
                return;
            }
            fishCoins -= prices[slot];
            sold[idx] = true;
            if (slot == 0)
            {
                if (playerExtra != null) playerExtra.AddEnergy(35f);
                if (shopIndex == 1) carriedBuffs |= 1;
            }
            else
            {
                carriedBuffs |= (1 << slot);
            }
            ApplyBuffs();
            ShowToast("已购买：" + products[slot]);
        }

        // Victory preview only. It does not charge energy or change the next room.
        private System.Collections.IEnumerator Trial()
        {
            trialRunning=trialUsed=true;
            var rb=playerExtra.GetComponent<Rigidbody2D>();
            Vector2 home=rb.position;
            float sign=home.x>0?-1:1;
            var art=playerExtra.GetComponent<HajimiPlayerController>().spriteRenderer;
            bool oldFlip=art.flipX;
            art.flipX=sign<0;
            for(float t=0;t<.24f;t+=Time.unscaledDeltaTime)
            {
                rb.transform.position=home+Vector2.right*(sign*4*t/.24f);
                yield return null;
            }
            rb.transform.position=home+Vector2.right*(sign*4);
            for(float t=0;t<.24f;t+=Time.unscaledDeltaTime)yield return null;
            rb.transform.position=home;
            rb.position=home;
            art.flipX=oldFlip;
            trialRunning=false;
        }

        private void Update()
        {
            if(trialRunning || (guardian && guardian.Switching)) return;
            if(cleared && !trialUsed && Input.GetKeyDown(KeyCode.Alpha1))
            {
                StartCoroutine(Trial());
                return;
            }
            if(cleared && Input.GetKeyDown(KeyCode.E)) {Time.timeScale=1; SceneManager.LoadScene(level2Scene);return;}
            if (shopIndex >= 0)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E))
                {
                    shopIndex = -1;
                    Time.timeScale = 1f;
                    return;
                }
                for (int i = 0; i < 3; i++)
                {
                    if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) BuyItem(i);
                }
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape) && !cleared)
            {
                paused = !paused;
                Time.timeScale = paused ? 0f : 1f;
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                return;
            }

            if (Input.GetKeyDown(KeyCode.F1) && playerExtra != null) playerExtra.AddEnergy(100f);
            if (Input.GetKeyDown(KeyCode.F3)) { Time.timeScale = 1f; SceneManager.LoadScene(streetScene); }
            if (Input.GetKeyDown(KeyCode.F4)) { Time.timeScale = 1f; SceneManager.LoadScene(bossScene); }
            if (Input.GetKeyDown(KeyCode.F5)) { Time.timeScale = 1f; SceneManager.LoadScene(level2Scene); }
            if (Input.GetKeyDown(KeyCode.F6)) { Time.timeScale = 1f; SceneManager.LoadScene(level2BossScene); }

            if (paused || cleared || playerExtra == null || (playerHealth != null && playerHealth.IsDead)) return;

            Vector2 p = playerExtra.transform.position;

            if (!isBossArena)
            {
                if (fragment != null && Vector2.Distance(p, fragment.position) < 1.25f)
                {
                    hasFragment = true;
                    Debug.Log("Market shard");
                    playerExtra.AddEnergy(15f);
                    Destroy(fragment.gameObject);
                    fragment = null;
                    ShowToast("获得普通地图碎片！+15 能量");
                }

                nearbyShop = -1;
                if (shopkeepers != null)
                {
                    for (int i = 0; i < shopkeepers.Length; i++)
                    {
                        if (shopkeepers[i] != null && Vector2.Distance(p, shopkeepers[i].position) < 1.35f)
                        {
                            nearbyShop = i;
                            break;
                        }
                    }
                }

                playerNearDoor = exitDoor != null && Vector2.Distance(p, exitDoor.position) < 1.06f;
                playerNearGuide = guideNpc != null && Vector2.Distance(p, guideNpc.position) < 2.2f;

                if (Input.GetKeyDown(KeyCode.E))
                {
                    if (nearbyShop >= 0)
                    {
                        shopIndex = nearbyShop;
                        Time.timeScale = 0f;
                        return;
                    }
                    if (playerNearDoor && IsDoorUnlocked())
                    {
                        Time.timeScale = 1f;
                        SceneManager.LoadScene(bossScene);
                    }
                    else if (playerNearDoor)
                    {
                        ShowToast("需要地图碎片和 " + requiredKillsToUnlock + " 次正式关卡击败");
                    }
                }
            }
        }

        private bool InTutorial => !isBossArena && playerExtra &&
            playerExtra.transform.position.x < Level1TutorialPrompt.TutorialEndX;

        static void ActionBar(string text, bool tutorial, bool bossHint = false)
        {
            float width = tutorial ? 560f : 440f;
            var rect = new Rect((1280f - width) / 2f, bossHint ? 50f : 12f, width, tutorial ? 64f : 40f);
            Color previousColor = GUI.color;
            GUI.color = new Color(.04f, .05f, .12f, tutorial ? .96f : .86f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = tutorial ? 32 : 17,
                fontStyle = tutorial ? FontStyle.Bold : FontStyle.Normal,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            style.normal.textColor = tutorial ? new Color(1f, .92f, .52f) : Color.white;
            GUI.Label(new Rect(rect.x + 12f, rect.y, rect.width - 24f, rect.height), text, style);
            GUI.color = previousColor;
        }

        private void OnGUI()
        {
            float sw=1280, sh=720;
            float scale=Mathf.Min(Screen.width/sw,Screen.height/sh);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-sw*scale)/2,(Screen.height-sh*scale)/2),Quaternion.identity,Vector3.one*scale);

            // Top-right compact panel
            float panelW = 290f;
            GUI.Box(new Rect(sw - panelW - 10f, 10f, panelW, 114f), GUIContent.none);
            GUI.Label(new Rect(sw - panelW, 14f, panelW - 16f, 22f), isBossArena ? "【第一关 Boss：长颈猫】" : "【第一关 · 罐头夜市】");
            GUI.Label(new Rect(sw - panelW, 36f, panelW - 16f, 20f), "鱼干币: " + fishCoins + (isBossArena ? "   |   夜市守护者" : "   |   碎片: " + (hasFragment ? "已收集" : "未收集")));
            if (!isBossArena)
            {
                string doorStatus = IsDoorUnlocked() ? "猫耳门已解锁！最右侧按 E 进 Boss 房" : "正式关击败 " + kills + " / " + requiredKillsToUnlock + "（需碎片）";
                GUI.Label(new Rect(sw - panelW, 58f, panelW - 16f, 20f), doorStatus);
            }
            else
            {
                GUI.Label(new Rect(sw - panelW, 58f, panelW - 16f, 20f), bossPhase == 1 ? "阶段1：躲过探扑，回头攻击" : "阶段2：横扫 → 两扑 → 爪印");
            }
            GUI.Label(new Rect(sw - panelW, 80f, panelW - 16f, 18f), "F3一关 | F4长颈猫 | F5二关 | F6老吴猫");
            GUI.Label(new Rect(sw - panelW, 98f, panelW - 16f, 18f), "E逛摊/进门 | V视野 | F1满能 | Esc暂停");

            // Top-center slim Boss HP bar (in Boss Arena) OR Tutorial Hint Banner (in Street)
            if (isBossArena)
            {
                float barW = Mathf.Clamp(sw - 680f, 240f, 380f);
                float barX = (sw - barW) * 0.5f;
                GUI.Box(new Rect(barX - 8f, 10f, barW + 16f, 34f), GUIContent.none);
                GUI.Label(new Rect(barX, 12f, barW, 18f), "夜市守护者 · 长颈猫   " + bossHp + " / " + bossMaxHp + (guardian && guardian.Opening ? "  开锁 "+guardian.WindowLeft.ToString("F1")+" 秒":"  锁定"));
                GUI.color = new Color(0.18f, 0.16f, 0.22f, 0.95f);
                GUI.DrawTexture(new Rect(barX, 31f, barW, 8f), Texture2D.whiteTexture);
                GUI.color = (guardian && guardian.Opening)
                    ? new Color(0.22f, 0.88f, 0.40f, 1f)
                    : (bossPhase == 1 ? new Color(0.95f, 0.55f, 0.22f, 1f) : new Color(0.92f, 0.25f, 0.38f, 1f));
                GUI.DrawTexture(new Rect(barX, 31f, barW * Mathf.Clamp01((float)bossHp / Mathf.Max(1, bossMaxHp)), 8f), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            if (!string.IsNullOrEmpty(activeHint) && !cleared && shopIndex < 0 && !paused && nearbyShop<0 && !playerNearDoor)
            {
                ActionBar(activeHint, InTutorial, isBossArena);
            }

            if (!string.IsNullOrEmpty(toastMsg) && Time.unscaledTime < toastUntil)
            {
                GUI.Box(new Rect(sw * 0.5f - 170f, sh * 0.2f, 340f, 34f), toastMsg);
            }

            // C03 哈基米德 proximity dialogue box (shows when player approaches, hides when leaving)
            if (!isBossArena && playerNearGuide && shopIndex < 0 && !paused && !cleared)
            {
                float dw = 620f, dh = 86f, dx = (sw - dw) * 0.5f, dy = sh - 122f;
                GUI.color = new Color(0.95f, 0.78f, 0.30f, 0.96f);
                GUI.DrawTexture(new Rect(dx - 2f, dy - 2f, dw + 4f, dh + 4f), Texture2D.whiteTexture);
                GUI.color = new Color(0.06f, 0.07f, 0.14f, 0.95f);
                GUI.DrawTexture(new Rect(dx, dy, dw, dh), Texture2D.whiteTexture);
                GUI.color = Color.white;
                var nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
                nameStyle.normal.textColor = new Color(1f, 0.88f, 0.40f);
                var bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true };
                bodyStyle.normal.textColor = Color.white;
                GUI.Label(new Rect(dx + 16f, dy + 8f, dw - 32f, 24f), "【哈基米德】", nameStyle);
                GUI.Label(new Rect(dx + 16f, dy + 34f, dw - 32f, 44f), "欢迎来到罐头夜市喵！A/D 移动、Space 跳跃、Shift 翻滚、J 攻击、K 推怪。前面断层后就是正式街区，记得拿碎片去猫耳门！", bodyStyle);
            }

            // Nearby interaction prompt
            if (!isBossArena && shopIndex < 0 && !paused && !cleared)
            {
                if (nearbyShop >= 0)
                {
                    string shopTitle = nearbyShop == 0 ? "按 [E] 逛中段热罐头摊" : "按 [E] 逛结尾补给铺";
                    ActionBar(shopTitle, InTutorial);
                }
                else if (playerNearDoor)
                {
                    string doorPrompt = IsDoorUnlocked() ? "按 [E] 进入第一关 Boss 房（长颈猫）" : "收集碎片并击败 " + requiredKillsToUnlock + " 只正式关敌人以解锁猫耳门";
                    ActionBar(doorPrompt, false);
                }
            }

            // Shop overlay
            if (shopIndex >= 0)
            {
                float cx = sw * 0.5f, cy = sh * 0.5f;
                GUI.color = new Color(0.10f, 0.08f, 0.16f, 0.96f);
                GUI.DrawTexture(new Rect(cx - 245f, cy - 155f, 490f, 310f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Box(new Rect(cx - 240f, cy - 150f, 480f, 300f), shopIndex == 0 ? "中段夜市补给摊 · 热罐头摊" : "终点战前补给铺 · 夜市杂货猫");
                GUI.Label(new Rect(cx - 205f, cy - 116f, 410f, 24f), "鱼干币: " + fishCoins + "   ·   装备保留至长颈猫 Boss 战");
                for (int i = 0; i < 3; i++)
                {
                    GUI.enabled = !sold[shopIndex * 3 + i] && (i == 0 || (carriedBuffs & (1 << i)) == 0);
                    if (GUI.Button(new Rect(cx - 205f, cy - 82f + i * 50f, 410f, 40f),
                        "[" + (i + 1) + "]  " + products[i] + "    (" + (GUI.enabled ? prices[i] + " 币" : "已购") + ")"))
                    {
                        BuyItem(i);
                    }
                }
                GUI.enabled = true;
                GUI.Label(new Rect(cx - 205f, cy + 106f, 410f, 24f), "按 1 / 2 / 3 购买      按 E 或 Esc 继续");
                return;
            }

            // Defeat panel
            if (playerHealth != null && playerHealth.IsDead && !cleared)
            {
                GUI.Box(new Rect(sw * 0.5f - 170f, sh * 0.5f - 80f, 340f, 160f), "挑战失败");
                GUI.Label(new Rect(sw * 0.5f - 125f, sh * 0.5f - 36f, 250f, 24f), "别灰心，按 R 或点击重试！");
                if (GUI.Button(new Rect(sw * 0.5f - 120f, sh * 0.5f + 12f, 110f, 36f), "重试本关"))
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                }
                if (GUI.Button(new Rect(sw * 0.5f + 10f, sh * 0.5f + 12f, 110f, 36f), "去第二关"))
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(level2Scene);
                }
                return;
            }

            if(trialRunning) return;
            // Victory panel (Boss cleared -> Level 2!)
            if (cleared)
            {
                GUI.Box(new Rect(sw * 0.5f - 220f, sh * 0.5f - 95f, 440f, 190f), "第一关通关：罐头夜市！");
                GUI.Label(new Rect(sw * 0.5f - 190f, sh * 0.5f - 48f, 380f, 44f),
                    "长颈猫交出夜市信物！奖励【探爪冲刺】  +20 鱼干币\n按 1 试用一次冲刺，按 E 前往第二关。");
                if (GUI.Button(new Rect(sw * 0.5f - 185f, sh * 0.5f + 22f, 175f, 40f), "[E] 进入曼波森林"))
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(level2Scene);
                }
                if (GUI.Button(new Rect(sw * 0.5f + 10f, sh * 0.5f + 22f, 175f, 40f), "重玩第一关"))
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(streetScene);
                }
                return;
            }

            // Pause menu
            if (paused)
            {
                GUI.Box(new Rect(sw * 0.5f - 160f, sh * 0.5f - 135f, 320f, 270f), "游戏暂停 (Esc)");
                if (GUI.Button(new Rect(sw * 0.5f - 115f, sh * 0.5f - 90f, 230f, 32f), "继续游戏")) { paused = false; Time.timeScale = 1f; }
                if (GUI.Button(new Rect(sw * 0.5f - 115f, sh * 0.5f - 50f, 230f, 32f), "重新开始当前场景")) { paused = false; Time.timeScale = 1f; SceneManager.LoadScene(SceneManager.GetActiveScene().name); }
                if (GUI.Button(new Rect(sw * 0.5f - 115f, sh * 0.5f - 10f, 230f, 32f), "第一关：罐头夜市 (F3)")) { paused = false; Time.timeScale = 1f; SceneManager.LoadScene(streetScene); }
                if (GUI.Button(new Rect(sw * 0.5f - 115f, sh * 0.5f + 30f, 230f, 32f), "第一关 Boss：长颈猫 (F4)")) { paused = false; Time.timeScale = 1f; SceneManager.LoadScene(bossScene); }
                if (GUI.Button(new Rect(sw * 0.5f - 115f, sh * 0.5f + 70f, 230f, 32f), "第二关：曼波森林 (F5)")) { paused = false; Time.timeScale = 1f; SceneManager.LoadScene(level2Scene); }
                if (GUI.Button(new Rect(sw * 0.5f - 115f, sh * 0.5f + 110f, 230f, 32f), "第二关 Boss：老吴猫 (F6)")) { paused = false; Time.timeScale = 1f; SceneManager.LoadScene(level2BossScene); }
            }
        }
    }
}
