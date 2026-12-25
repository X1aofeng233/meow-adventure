using UnityEngine;
using UnityEngine.SceneManagement;

namespace Level2ManboForest
{
    /// <summary>
    /// Unified Demo HUD, Pause Menu, Victory/Defeat overlays & Debug shortcuts
    /// for both Level2_CombatRoom and Level2_BossArena.
    /// </summary>
    public class Level2DemoUI : MonoBehaviour
    {
        public bool isBossArena = false;
        public string combatRoomScene = "Level2_CombatRoom";
        public string bossArenaScene = "Level2_BossArena";

        public Transform fragment;
        public Transform[] shopkeepers;
        static int fishCoins, carried, openingCoins;
        static float elapsed, entryTime;
        int shop = -1, nearby = -1;
        string message;
        float messageUntil;
        static readonly string[] products = {"薄荷饮  ·  能量 +35","软垫  ·  闪避冷却缩短 20%","护符  ·  受击保护 +0.4 秒"};
        static readonly int[] prices = {4, 8, 12};
        bool[] sold = new bool[6];
        void ApplyBuffs()
        {
            if ((carried & 2)!=0) playerExtra.rollCooldown = .4f;
            if ((carried & 4)!=0) playerHealth.invincibilitySeconds = 1.4f;
        }
        void Buy(int slot)
        {
            int index = shop*3+slot;
            if (sold[index] || (carried & (1<<slot))!=0) {message="已经购买"; return;}
            if (fishCoins<prices[slot]) {message="鱼干币不足";return;}
            fishCoins -= prices[slot];
            sold[index]=true;
            if (slot==0)
            {
                playerExtra.AddEnergy(35);
                if (shop==1) carried |= 1;
            }
            else carried |= 1<<slot;
            ApplyBuffs();
            Debug.Log($"[Forest] Shop {shop+1}, item {slot+1}, balance {fishCoins}");
            GameEvents.RaiseFishCoinChanged(fishCoins);
            message="已购买  "+products[slot];
        }
        void StoreInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E))
            {
                shop=-1;
                Time.timeScale=1;
                return;
            }
            for (int i=0;i<3;i++) if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) Buy(i);
        }
        void DrawStore(float x,float y)
        {
            GUI.depth=-20;
            GUI.color = new Color(.04f,.12f,.12f,.98f);
            GUI.DrawTexture(new Rect(x-248,y-160,496,320),Texture2D.whiteTexture);
            GUI.color=Color.white;
            GUI.Box(new Rect(x-240,y-152,480,304),shop==0?"林间补给  /  铃兰药师猫":"塔前补给  /  苔卷皮匠猫");
            GUI.Label(new Rect(x-205,y-118,410,26),"鱼干币  "+fishCoins+"     ·     装备保留至本次 Boss 战结束");
            for(int i=0;i<3;i++)
            {
                GUI.enabled=!sold[shop*3+i] && (carried & (1<<i))==0;
                if(GUI.Button(new Rect(x-205,y-83+i*50,410,40),"["+(i+1)+"]   "+products[i]+"       "+(GUI.enabled?prices[i]+" 币":"已购"))) Buy(i);
            }
            GUI.enabled=true;
            GUI.Label(new Rect(x-205,y+78,410,28),message);
            GUI.Label(new Rect(x-205,y+110,410,28),"1 / 2 / 3  购买       E 或 Esc  继续冒险");
        }
        private int terrainKills;
        private int bossHp;
        private int bossMaxHp = 780;
        private int bossPhase = 1;
        private bool paused;
        private bool cleared;
        private string nextSceneAfterClear;
        private string clearSubtitle = "";

        private ExitDoorController exitDoor;
        private PlayerTestHealth playerHealth;
        private PlayerExtraActions playerExtra;

        private void OnEnable()
        {
            XuEnemyAgent.Defeated += HandleEnemyDefeated;
            GameEvents.OnBossHPChanged += HandleBossHPChanged;
            GameEvents.OnLevelCleared += HandleLevelCleared;
        }

        private void OnDisable()
        {
            XuEnemyAgent.Defeated -= HandleEnemyDefeated;
            GameEvents.OnBossHPChanged -= HandleBossHPChanged;
            GameEvents.OnLevelCleared -= HandleLevelCleared;
            Time.timeScale = 1f;
        }

        private void Start()
        {
            exitDoor = FindObjectOfType<ExitDoorController>();
            playerHealth = FindObjectOfType<PlayerTestHealth>();
            playerExtra = FindObjectOfType<PlayerExtraActions>();
            bossHp = bossMaxHp;
            if (!isBossArena)
            {
                EnemyPerceptionSensor.GlobalShowVisionCones=false;
                fishCoins=carried=terrainKills=openingCoins=0;
                entryTime=0;
                elapsed=0;
            }
            else
            {
                fishCoins=openingCoins;
                elapsed=entryTime;
                ApplyBuffs();
                if ((carried & 1)!=0) playerExtra.AddEnergy(35);
            }
        }

        private void HandleEnemyDefeated(XuEnemyAgent agent, bool isEnvKill, int coins)
        {
            fishCoins += coins;
            if (isEnvKill)
            {
                terrainKills++;
                fishCoins += 1;
                if (playerExtra != null) playerExtra.AddEnergy(15f);
            }
            GameEvents.RaiseFishCoinChanged(fishCoins);
        }

        private void HandleBossHPChanged(int cur, int max, int phase)
        {
            bossHp = cur;
            bossMaxHp = max;
            bossPhase = phase;
        }

        private void HandleLevelCleared(string roomName)
        {
            if(roomName==combatRoomScene) {openingCoins=fishCoins;entryTime=elapsed;}
            if (roomName == "Level2_BossArena")
            {
                Debug.Log($"[Forest] Cleared in {elapsed:F2}s");
                Time.timeScale=0;
                fishCoins += 24;
                cleared = true;
                clearSubtitle = $"老吴猫恢复清醒！   +24 鱼干币    用时 {(int)elapsed/60}:{(int)elapsed%60:00}";
                nextSceneAfterClear = combatRoomScene;
            }
        }

        private void Update()
        {
            if (shop>=0) {StoreInput();return;}
            if (Input.GetKeyDown(KeyCode.R))
            {
                Time.timeScale=1;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                return;
            }
            if(!paused && !cleared && playerExtra && !playerHealth.IsDead)
            {
                elapsed += Time.deltaTime;
                if(!isBossArena)
                {
                    var p=playerExtra.transform.position;
                    if(fragment && Vector2.Distance(p,fragment.position)<1.1f)
                    {
                        exitDoor.CollectFragment();
                        playerExtra.AddEnergy(12);
                        Destroy(fragment.gameObject);
                        fragment=null;
                        message="地图碎片已收集    +12 能量";
                        messageUntil=Time.time+2;
                    }
                    nearby=-1;
                    for(int i=0;i<shopkeepers.Length;i++)
                        if(Mathf.Abs(p.x-shopkeepers[i].position.x)<1.15f && Mathf.Abs(p.y-shopkeepers[i].position.y)<1.25f) nearby=i;
                    if(nearby>=0 && !exitDoor.PlayerInRange && Input.GetKeyDown(KeyCode.E))
                    {
                        shop=nearby; message="每店限购一次，塔前薄荷饮可带入 Boss 房";
                        Time.timeScale=0;
                        return;
                    }
                }
            }
            if (Input.GetKeyDown(KeyCode.Escape) && !cleared)
            {
                paused = !paused;
                Time.timeScale = paused ? 0f : 1f;
            }

            if(paused || cleared) return;
            if (Input.GetKeyDown(KeyCode.F1) && playerExtra != null)
            {
                playerExtra.AddEnergy(100f);
            }

            if (Input.GetKeyDown(KeyCode.F2) && !isBossArena)
            {
                XuEnemyAgent[] all = FindObjectsOfType<XuEnemyAgent>();
                for (int i = 0; i < all.Length; i++)
                {
                    if (!all[i].IsDead && !all[i].isEliteFenced && all[i].archetype != XuEnemyType.RangedElite)
                    {
                        all[i].DefeatByEnvironment();
                    }
                }
            }

            if (Input.GetKeyDown(KeyCode.F3))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene("Level1_CanMarket");
            }
            if (Input.GetKeyDown(KeyCode.F4))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene("Level1_BossArena");
            }
            if (Input.GetKeyDown(KeyCode.F5))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(combatRoomScene);
            }
            if (Input.GetKeyDown(KeyCode.F6))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(bossArenaScene);
            }
        }

        private void OnGUI()
        {
            float sw = Screen.width;
            float sh = Screen.height;

            if(shop>=0) {DrawStore(sw/2,sh/2);return;}
            if(!isBossArena && playerExtra && !paused && !cleared)
            {
                float x=playerExtra.transform.position.x;
                string tip = nearby>=0 && !exitDoor.PlayerInRange ? "E    "+(nearby==0?"铃兰药师猫 · 林间商店":"苔卷皮匠猫 · 塔前商店") :
                    Time.time<messageUntil ? message :
                    x<3.8f ? "靠近木箱，从左侧按 K 推落" :
                    x<10 ? "空格起跳，接近最高点再按一次" :
                    x>15 && x<24 && fragment ? "沿高枝向右，收集发光的地图碎片" :
                    x>36 && x<49 ? "W 抓藤上爬    空格蹬离    下层可绕回" :
                    x>59 && !exitDoor.IsUnlocked ? (fragment?"碎片在第一组高枝上，向左返回":"还需击败 "+(exitDoor.requiredKills-exitDoor.Kills)+" 只敌人") : "";
                if(tip!="")
                {
                    float tw = 520f, th = 44f, tx = (sw - tw) * 0.5f, ty = sh - 68f;
                    GUIStyle tipStyle = new GUIStyle(GUI.skin.label);
                    tipStyle.alignment = TextAnchor.MiddleCenter;
                    tipStyle.fontSize = 20;
                    tipStyle.fontStyle = FontStyle.Bold;
                    tipStyle.normal.textColor = new Color(1f, 0.95f, 0.55f, 1f);
                    GUI.color = new Color(0.95f, 0.78f, 0.25f, 0.95f);
                    GUI.DrawTexture(new Rect(tx - 2f, ty - 2f, tw + 4f, th + 4f), Texture2D.whiteTexture);
                    GUI.color = new Color(0.05f, 0.11f, 0.10f, 0.92f);
                    GUI.DrawTexture(new Rect(tx, ty, tw, th), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                    GUI.Label(new Rect(tx + 8f, ty, tw - 16f, th), tip, tipStyle);
                }
            }
            // Top-right status panel (compact so it never crowds top-center Boss HP bar)
            float panelW = 286f;
            GUI.Box(new Rect(sw - panelW - 10f, 10f, panelW, 112f), GUIContent.none);
            GUI.Label(new Rect(sw - panelW, 14f, panelW - 16f, 22f), isBossArena ? "【第二关 Boss：老吴猫】" : "【第二关 战斗房：曼波森林】");
            GUI.Label(new Rect(sw - panelW, 36f, panelW - 16f, 20f), "鱼干币  " + fishCoins + "    地形杀  " + terrainKills+"    "+((int)elapsed/60)+":"+((int)elapsed%60).ToString("00"));

            if (!isBossArena && exitDoor != null)
            {
                string status = exitDoor.IsUnlocked
                    ? "出口已解锁！前往猫耳门按 E"
                    : "击败  " + exitDoor.Kills + " / " + exitDoor.requiredKills+"     地图碎片  "+(exitDoor.HasFragment?"已取得":"未取得");
                GUI.Label(new Rect(sw - panelW, 58f, panelW - 16f, 20f), status);
            }
            else if (isBossArena)
            {
                string pText = bossPhase == 1 ? "P1：地面与草丛潜行" : "P2：树冠隐蔽立体战";
                GUI.Label(new Rect(sw - panelW, 58f, panelW - 16f, 20f), pText);
            }

            GUI.Label(new Rect(sw - panelW, 80f, panelW - 16f, 18f), "J 连击     K 推动     Shift 翻滚     F 变身");
            GUI.Label(new Rect(sw - panelW, 98f, panelW - 16f, 18f), "W/S 攀爬    S+空格 下穿    Esc 暂停");

            // Slim Boss HP bar at TOP-CENTER (sits cleanly over top canopy, never blocks platforms!)
            if (isBossArena && bossMaxHp > 0)
            {
                float barW = Mathf.Clamp(sw - 680f, 240f, 380f);
                float barX = (sw - barW) * 0.5f;
                float barY = 10f;
                GUI.Box(new Rect(barX - 8f, barY, barW + 16f, 34f), GUIContent.none);
                GUI.Label(new Rect(barX, barY + 2f, barW, 18f),
                    "老吴猫 B02  " + bossHp + "/" + bossMaxHp + "  [" + (bossPhase == 1 ? "P1" : "P2") + "]");
                GUI.color = new Color(0.16f, 0.16f, 0.18f, 0.95f);
                GUI.DrawTexture(new Rect(barX, barY + 21f, barW, 8f), Texture2D.whiteTexture);
                GUI.color = bossPhase == 1 ? new Color(0.88f, 0.28f, 0.22f, 1f) : new Color(0.70f, 0.30f, 0.95f, 1f);
                float ratio = Mathf.Clamp01((float)bossHp / bossMaxHp);
                GUI.DrawTexture(new Rect(barX, barY + 21f, barW * ratio, 8f), Texture2D.whiteTexture);
                GUI.color = Color.yellow;
                GUI.DrawTexture(new Rect(barX + barW * 0.5f - 1f, barY + 20f, 2f, 10f), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            // Exit door prompt
            if (!isBossArena && exitDoor != null && exitDoor.PlayerInRange && !cleared)
            {
                string prompt = exitDoor.IsUnlocked ? "按 [E] 离开战斗房，进入 Boss 房" : "取得地图碎片并击败 4 只敌人";
                GUI.Box(new Rect(sw * 0.5f - 170, sh * 0.22f, 340, 38), prompt);
            }

            // Defeat panel
            if (playerHealth != null && playerHealth.IsDead && !cleared)
            {
                GUI.Box(new Rect(sw * 0.5f - 180, sh * 0.5f - 85, 360, 170), "挑战失败");
                GUI.Label(new Rect(sw * 0.5f - 140, sh * 0.5f - 40, 280, 26), "哈基米倒下了，按 R 或点击重试！");
                if (GUI.Button(new Rect(sw * 0.5f - 130, sh * 0.5f + 10, 120, 36), "重新开始本关"))
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                }
                if (GUI.Button(new Rect(sw * 0.5f + 10, sh * 0.5f + 10, 120, 36), "切换场景"))
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(isBossArena ? combatRoomScene : bossArenaScene);
                }
                return;
            }

            // Victory panel
            if (cleared)
            {
                GUI.Box(new Rect(sw * 0.5f - 220, sh * 0.5f - 95, 440, 190), isBossArena ? "第二关 Boss 战胜利！" : "第二关战斗房通关！");
                GUI.Label(new Rect(sw * 0.5f - 195, sh * 0.5f - 50, 390, 44), clearSubtitle);
                if (GUI.Button(new Rect(sw * 0.5f - 185, sh * 0.5f + 20, 170, 40), isBossArena ? "返回战斗房" : "进入老吴猫 Boss 房"))
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(nextSceneAfterClear);
                }
                if (GUI.Button(new Rect(sw * 0.5f + 15, sh * 0.5f + 20, 170, 40), "重玩当前关卡"))
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                }
                return;
            }

            // Pause panel
            if (paused)
            {
                GUI.Box(new Rect(sw * 0.5f - 160, sh * 0.5f - 115, 320, 230), "游戏暂停 (Esc)");
                if (GUI.Button(new Rect(sw * 0.5f - 110, sh * 0.5f - 65, 220, 34), "继续游戏"))
                {
                    paused = false;
                    Time.timeScale = 1f;
                }
                if (GUI.Button(new Rect(sw * 0.5f - 110, sh * 0.5f - 20, 220, 34), "重新开始本关"))
                {
                    paused = false;
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                }
                if (GUI.Button(new Rect(sw * 0.5f - 110, sh * 0.5f + 25, 220, 34), "直达：战斗房 (F5)"))
                {
                    paused = false;
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(combatRoomScene);
                }
                if (GUI.Button(new Rect(sw * 0.5f - 110, sh * 0.5f + 70, 220, 34), "直达：老吴猫 Boss 房 (F6)"))
                {
                    paused = false;
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(bossArenaScene);
                }
            }
        }
    }
}
