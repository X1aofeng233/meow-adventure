using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CatAdventure.XuB
{
/// <summary>
/// Unified Chinese HUD, Equipment bridge, v1.5 Active Skill 4「圆头哈气」(35 energy, 8s CD, 4U radius, 2 hits, 4.5U push),
/// R5 Dome Shop modal, Exit Confirmation modal, and v1.5 B04 Dual Ending Choice modal (交托 8/9持有0 vs 劝说共享开启星潮虫洞).
/// Preserves 100% compatibility with Level 03 CanWorkshop / Meowl scenes.
/// </summary>
public class Level04PlayerHUDAndSkills : MonoBehaviour
{
    public string currentAreaTitle = "第四关 · 霓虹喵城";
    public YuantouBossController bossReference;
    public MeowlBossController meowlReference;

    private HajimiPlayerController controller;
    private PlayerTestHealth health;
    private PlayerExtraActions extraActions;

    private float baseMoveSpeed = 5f;
    private int meleeHitCounter;
    private float hissCooldownUntil;
    private float hissRecoveryUntil;

    // UI Elements
    private Canvas uiCanvas;
    private Text topStatusText;
    private Text subGearSkillText;
    private Text promptBannerText;
    private Text bossHpText;
    private Image bossHpFill;
    private GameObject bossHudPanel;
    private Image whiteFlashOverlay;
    private float whiteFlashTimer;
    private float whiteFlashDuration = 0.2f;
    private float toastUntil;
    private string toastMessage = "";

    // Modals
    private GameObject shopModalPanel;
    private Text shopCompareText;
    private int selectedShopSlot = 0;
    private readonly Text[] shopSlotLabels = new Text[3];
    private int pendingDirectSlot = -1;
    private int pendingDirectSet = -1;

    private GameObject exitConfirmModalPanel;
    private Text exitConfirmPromptText;

    private GameObject endingModalPanel;
    private Text endingBodyText;
    private Image endingArtPreview;
    private GameObject endingSubConfirmGroup;
    private GameObject endingPrimaryGroup;
    private int pendingEndingBranch; // 1 = 交托 (Entrust), 2 = 劝说共享 (Share/Continue)
    private bool endingKeysReleasedSinceOpen;

    private static FieldInfo livesField;
    private int shopOpenedFrame;

    public float HissCooldownRemaining { get { return Mathf.Max(0f, hissCooldownUntil - Time.time); } }
    private bool Workshop { get { return gameObject.scene.name.StartsWith("Level03"); } }

    private void LateUpdate()
    {
        // v1.5 装备商店现在统一卖 5 套 × 3 部位，商品名/品质都由 EquipmentV15 动态生成，
        // 不再按关卡把 Q04 文案替换成 Q03。
    }

    private void Awake()
    {
        if (!Workshop && GetComponent<OwlFlight>() == null) gameObject.AddComponent<OwlFlight>();
        controller = GetComponent<HajimiPlayerController>();
        health = GetComponent<PlayerTestHealth>();
        extraActions = GetComponent<PlayerExtraActions>();

        if (livesField == null)
        {
            livesField = typeof(PlayerTestHealth).GetField("currentLives", BindingFlags.Instance | BindingFlags.NonPublic);
        }

        if (controller != null) baseMoveSpeed = controller.moveSpeed;

        if (health != null)
        {
            health.showTestHud = false;
            health.enableTestResetKey = false;
        }
        if (extraActions != null)
        {
            extraActions.enableTestEnergyKey = false;
        }

        BuildCanvasUI();
    }

    private void Start()
    {
        ApplySavedPlayerState();
    }

    public void ApplySavedPlayerState()
    {
        if (health != null && livesField != null)
        {
            livesField.SetValue(health, Mathf.Clamp(Level04SessionState.SavedLives, 1, 9));
        }
        if (extraActions != null && Level04SessionState.SavedEnergy > 0f)
        {
            extraActions.AddEnergy(Level04SessionState.SavedEnergy - extraActions.Energy);
        }
        RefreshEquipmentStats();
    }

    public void RefreshEquipmentStats()
    {
        // v1.5 装备：头/颈/尾 15 件 × 4 品质（见 EquipmentV15.cs）。
        // 旧版三个固定 Q04 饰品的加成已作废，避免和 v1.5 的 Q04 重名冲突。
        EquipTotalsV15 t = EquipmentV15.Current();
        if (controller != null)
        {
            // Q01-H 折边布帽：普攻触及距离 +%（只影响攻击框向前伸出的距离和宽度）。
            controller.equipmentReachMult = 1f + t.attackReachPct / 100f;
            controller.moveSpeed = baseMoveSpeed;
        }
    }

    /// <summary>
    /// v1.5 Q01 夜市围巾三件奖励：第三段双爪后再追抓 1 次（额外 1 下伤害）。
    /// 只在 comboStep == 3 且穿齐夜市围巾时触发；品质不放大这个固定值。
    /// </summary>
    public int RegisterPlayerMeleeHitAndCheckBonus(int comboStep = 0)
    {
        if (comboStep != 3) return 0;
        EquipTotalsV15 t = EquipmentV15.Current();
        if (!t.setQ01) return 0;
        return 1;
    }

    public bool TryAbsorbDamageWithShield()
    {
        if (Level04SessionState.RemainingNeckShields > 0)
        {
            Level04SessionState.RemainingNeckShields--;
            ShowToast("方灯项圈护盾抵消本次伤害！（剩余护盾 " + Level04SessionState.RemainingNeckShields + "）");
            return true;
        }
        return false;
    }

    public void HealPlayerHearts(int amount, string message)
    {
        if (health != null && livesField != null)
        {
            int cur = health.CurrentLives;
            int next = Mathf.Clamp(cur + Mathf.Max(1, amount), 1, 9);
            livesField.SetValue(health, next);
            Level04SessionState.SavedLives = next;
        }
        ShowToast(message);
    }

    public void TriggerScreenWhiteFlash(float duration, string toast)
    {
        whiteFlashDuration = Mathf.Max(0.05f, duration);
        whiteFlashTimer = whiteFlashDuration;
        if (!string.IsNullOrEmpty(toast)) ShowToast(toast);
    }

    public void ShowToast(string msg, float seconds = 2.8f)
    {
        toastMessage = msg;
        toastUntil = Time.time + seconds;
    }

    private void Update()
    {
        // v1.5 Active Skill 4: 圆头哈气 (Key 4, 35 energy, 8s CD [4s in Super], 4U radius, 2 hits, 4.5U push, 0.30s recovery)
        if (Level04SessionState.UnlockedYuantouHiss
            && (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Q))
            && (Level04InteractionManager.Instance == null || !Level04InteractionManager.Instance.ModalLockActive))
        {
            TryCastPlayerYuantouHiss();
        }

        if (!Workshop && Input.GetKeyDown(KeyCode.F8))
        {
            Level04SessionState.PipesEnabled = !Level04SessionState.PipesEnabled;
            ShowToast("屋顶管道通行已切换为：" + (Level04SessionState.PipesEnabled ? "【启用双向管】" : "【禁用（基础跳跃备用路线验证）】"));
        }

        if (!Workshop && (Application.isEditor || Debug.isDebugBuild || demoShortcuts)) HandleDemoBookmarks();

        if (health != null && health.IsDead && Input.GetKeyDown(KeyCode.R))
        {
            if (bossReference != null || gameObject.scene.name.Contains("Boss_"))
            {
                Level04SessionState.RestorePreBossSnapshot();
                XuScene.Open(SceneManager.GetActiveScene().name);
            }
            else
            {
                health.ResetCombatTest();
            }
        }

        if (endingModalPanel != null && endingModalPanel.activeSelf && !endingKeysReleasedSinceOpen)
        {
            if (!Input.GetKey(KeyCode.J) && !Input.GetKey(KeyCode.E) && !Input.GetKey(KeyCode.Return))
            {
                endingKeysReleasedSinceOpen = true;
            }
        }

        HandleModalKeyboardNavigation();
        RefreshHUDTexts();
    }

    /// <summary>
    /// v1.5 Section 7 & Page 26/29/30 Key 4「圆头哈气」:
    /// - Cost: 35 energy (0 during Super Cat); Cooldown: 8.0s (4.0s during Super Cat).
    /// - Disabled inside pipes, during hurt-stun, or while Owl Flight is active (line 118).
    /// - Instant radial 4.0U wave: 2 hits damage + 4.5U push (respecting shield/elite/boss rules).
    /// </summary>
    public bool TryCastPlayerYuantouHiss()
    {
        if (!Level04SessionState.UnlockedYuantouHiss) return false;
        if (OneWayPipePortal.Busy) return false;
        if (health != null && (health.IsDead || health.ControlsBlocked)) return false;
        if (Time.time < hissRecoveryUntil) return false;

        OwlFlight flight = GetComponent<OwlFlight>();
        if (flight != null && GetComponent<Rigidbody2D>() != null && GetComponent<Rigidbody2D>().gravityScale == 0f)
        {
            ShowToast("夜枭滑翔中无法施放其他技能（再按 [3] 结束滑翔）");
            return false;
        }

        if (Time.time < hissCooldownUntil)
        {
            ShowToast("圆头哈气冷却中（剩余 " + (hissCooldownUntil - Time.time).ToString("F1") + " 秒）", 1.5f);
            return false;
        }

        bool inSuper = extraActions != null && extraActions.IsSuper;
        EquipTotalsV15 eq = EquipmentV15.Current();
        float hissCost = Mathf.Max(1f, Mathf.Ceil(35f * eq.SkillCostScale - 0.0001f)); // v1.5 Q05-H 耗能 −%
        if (extraActions != null && !extraActions.TrySpendSkillEnergy(hissCost))
        {
            int diff = Mathf.CeilToInt(hissCost - extraActions.Energy);
            ShowToast("能量不足（需 " + hissCost.ToString("0") + " 点，还差 " + diff + " 点）", 1.8f);
            return false;
        }

        // v1.5 Q05-N 冷却 −%：先乘颈饰系数，再乘变身系数（变身 ×0.5）。
        float hissCdBase = EquipmentV15.Round2(8.0f * eq.SkillCooldownScale);
        hissCooldownUntil = Time.time + hissCdBase * (inSuper ? 0.5f : 1.0f);
        hissRecoveryUntil = Time.time + 0.30f;
        ShowToast("释放 [4键 圆头哈气]：半径4格 · 2下伤害 · 外推4.5格！");

        StartCoroutine(PlayHissWaveVFX());

        Vector2 origin = (Vector2)transform.position + new Vector2(0f, 0.50f);
        int groundMask = controller != null ? (int)controller.groundLayer : (1 << 6);
        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, 4.0f);
        HashSet<int> processed = new HashSet<int>();

        foreach (Collider2D col in hits)
        {
            if (col == null) continue;

            Level04EnemyAgent enemy = col.GetComponentInParent<Level04EnemyAgent>();
            if (enemy != null && !enemy.IsDead && processed.Add(enemy.GetInstanceID()))
            {
                if (!HasSolidWallBetween(origin, (Vector2)enemy.transform.position + new Vector2(0f, 0.48f), groundMask))
                {
                    enemy.ReceiveYuantouHiss(origin, extraActions, inSuper);
                }
                continue;
            }

            YuantouBossController yBoss = col.GetComponentInParent<YuantouBossController>();
            if (yBoss != null && !yBoss.IsDead && processed.Add(yBoss.GetInstanceID()))
            {
                yBoss.ReceiveSkillDamageInVulnerability(2);
                continue;
            }

            MeowlBossController mBoss = col.GetComponentInParent<MeowlBossController>();
            if (mBoss != null && !mBoss.IsDead && processed.Add(mBoss.GetInstanceID()))
            {
                mBoss.ReceiveHit(1, 2);
            }
        }
        return true;
    }

    private static bool HasSolidWallBetween(Vector2 from, Vector2 to, int groundMask)
    {
        RaycastHit2D[] rays = Physics2D.LinecastAll(from, to, groundMask);
        foreach (RaycastHit2D r in rays)
        {
            if (r.collider != null && !r.collider.isTrigger && r.collider.GetComponent<PlatformEffector2D>() == null)
                return true;
        }
        return false;
    }

    private IEnumerator PlayHissWaveVFX()
    {
        Sprite[] frames = NeonGlassArt.Frames("Wave", 8);
        GameObject fx = new GameObject("S04_YuantouHissVFX");
        fx.transform.position = transform.position + new Vector3(0f, 0.55f, 0f);
        SpriteRenderer sr = fx.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 56;

        if (frames != null && frames.Length > 0 && frames[0] != null)
        {
            float t = 0f;
            float dur = 0.32f;
            while (t < dur)
            {
                t += Time.deltaTime;
                int idx = Mathf.Clamp(Mathf.FloorToInt((t / dur) * frames.Length), 0, frames.Length - 1);
                if (frames[idx] != null) sr.sprite = frames[idx];
                float sc = Mathf.Lerp(1.2f, 3.6f, t / dur);
                fx.transform.localScale = new Vector3(sc, sc, 1f);
                sr.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.95f, 0.15f, t / dur));
                yield return null;
            }
            Destroy(fx);
        }
        else
        {
            sr.sprite = Level04ArtLibrary.GetRingOrDiscSprite(true);
            sr.color = new Color(0.32f, 0.96f, 1f, 0.85f);
            fx.AddComponent<ExpandingRingEffect>();
        }
    }

    private static readonly bool demoShortcuts = System.Array.Exists(System.Environment.GetCommandLineArgs(), arg => arg == "-demoShortcuts");
    private void HandleDemoBookmarks()
    {
        if (Level04InteractionManager.Instance != null && Level04InteractionManager.Instance.ModalLockActive) return;
        bool inBossScene = SceneManager.GetActiveScene().name.Contains("Boss");

        if (!inBossScene)
        {
            if (Input.GetKeyDown(KeyCode.F9)) { OpenDomeShopModal(); return; } // 调试：不经过门禁直接打开装备商店
            if (Input.GetKeyDown(KeyCode.F1)) TeleportPlayer(new Vector2(2.2f, 4.2f), "跳转至 R1 高台双怪与第一组铃桶");
            else if (Input.GetKeyDown(KeyCode.F2)) TeleportPlayer(new Vector2(30.5f, 6.2f), "跳转至 R2 双向屋顶管道与第二屋檐碎片");
            else if (Input.GetKeyDown(KeyCode.F3)) TeleportPlayer(new Vector2(54.0f, 6.4f), "跳转至 R3 两侧来敌第二组铃桶+往返齿轮+通电地板");
            else if (Input.GetKeyDown(KeyCode.F4)) TeleportPlayer(new Vector2(82.5f, 3.2f), "跳转至 R4 封闭精英平地与配额门禁");
            else if (Input.GetKeyDown(KeyCode.F5)) TeleportPlayer(new Vector2(98.0f, 3.2f), "跳转至 R5 霓彩玻璃穹顶商店");
            else if (Input.GetKeyDown(KeyCode.F6))
            {
                Level04SessionState.SavePreBossSnapshot(health != null ? health.CurrentLives : 9, extraActions != null ? extraActions.Energy : 50f);
                XuScene.Open("Level04_Boss_Yuantou");
            }
        }
        else if (Input.GetKeyDown(KeyCode.F1))
        {
            XuScene.Open("Level04_NeonCity");
        }
    }

    private void TeleportPlayer(Vector2 pos, string msg)
    {
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        transform.position = new Vector3(pos.x, pos.y, 0f);
        if (rb != null) { rb.position = pos; rb.velocity = Vector2.zero; }
        Level04CameraFollow cam = FindObjectOfType<Level04CameraFollow>();
        if (cam != null) cam.SnapImmediately();
        ShowToast(msg);
    }

    private void HandleModalKeyboardNavigation()
    {
        if (shopModalPanel != null && shopModalPanel.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow)) SelectShopItem((selectedShopSlot + 2) % 3);
            else if (Input.GetKeyDown(KeyCode.RightArrow)) SelectShopItem((selectedShopSlot + 1) % 3);
            else if (Input.GetKeyDown(KeyCode.Alpha1)) SelectShopItem(0);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) SelectShopItem(1);
            else if (Input.GetKeyDown(KeyCode.Alpha3)) SelectShopItem(2);
            else if (Input.GetKeyDown(KeyCode.Tab))
            {
                EquipShopStateV15 shopNow = Level04SessionState.ShopV15;
                if (shopNow == null || shopNow.directUsed) ShowToast("本店定向选购已用完（每店 1 次）");
                else if (pendingDirectSlot != selectedShopSlot) { pendingDirectSlot = selectedShopSlot; pendingDirectSet = 0; SelectShopItem(selectedShopSlot); }
                else { pendingDirectSet = (pendingDirectSet + 1) % EquipmentV15.SetCount; SelectShopItem(selectedShopSlot); }
            }
            else if (Input.GetKeyDown(KeyCode.R)) RefreshShopV15();
            else if ((Time.frameCount > shopOpenedFrame && Input.GetKeyDown(KeyCode.E)) || Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.Return)) ConfirmBuySelectedShopItem();
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (pendingDirectSlot >= 0) { pendingDirectSlot = -1; pendingDirectSet = -1; SelectShopItem(selectedShopSlot); }
                else CloseDomeShopModal();
            }
        }
        else if (exitConfirmModalPanel != null && exitConfirmModalPanel.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Y)) ConfirmEnterBossArena();
            else if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.N)) CloseExitConfirmModal();
        }
        else if (endingModalPanel != null && endingModalPanel.activeSelf && endingKeysReleasedSinceOpen)
        {
            if (endingPrimaryGroup != null && endingPrimaryGroup.activeSelf)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.LeftArrow)) ChooseEndingBranch(1);
                else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.RightArrow)) ChooseEndingBranch(2);
                else if (Input.GetKeyDown(KeyCode.Escape)) CloseEndingModalForFreePlay();
            }
            else if (endingSubConfirmGroup != null && endingSubConfirmGroup.activeSelf)
            {
                if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Y)) ConfirmFinalEndingDecision();
                else if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.N)) CancelEndingSubConfirm();
            }
        }
    }

    private void RefreshHUDTexts()
    {
        if (topStatusText != null)
        {
            int hp = health != null ? health.CurrentLives : 9;
            string hearts = new string('♥', Mathf.Max(0, hp)) + new string('♡', Mathf.Max(0, 9 - hp));
            string shieldStr = Level04SessionState.RemainingNeckShields > 0 ? (" [护盾×" + Level04SessionState.RemainingNeckShields + "]") : "";
            string energyStr = extraActions != null
                ? (extraActions.IsSuper ? "超级猫咪变身中" : ("能量: " + Mathf.FloorToInt(extraActions.Energy) + "/100"))
                : "能量: 50/100";
            string fragStr = Level04SessionState.EntrustEndingFinalized
                ? ("收集 " + Level04SessionState.CurrentFragmentCount + "/9 (持有 0)")
                : (Level04SessionState.HeldFragmentCount + "/9");
            string quotaExtra = (!Workshop && SceneManager.GetActiveScene().name == "Level04_NeonCity")
                ? ("  |  " + NeonCityRoute.GetQuotaProgressSummary())
                : "";

            topStatusText.text = string.Format(
                "【{0}】 生命:{1}({2}/9){3}  |  {4}  |  碎片:{5}  |  鱼干币:{6}{7}",
                currentAreaTitle, hearts, hp, shieldStr, energyStr, fragStr, Level04SessionState.FishCoins, quotaExtra);
        }

        if (subGearSkillText != null)
        {
            string gHead = ShortGearLabel(0);
            string gNeck = ShortGearLabel(1);
            string gTail = ShortGearLabel(2);
            string glideTag = Level04SessionState.UnlockedOwlGlide ? "[3 夜枭滑翔:25能]" : "[3 未解锁]";
            string hissStatus;
            if (!Level04SessionState.UnlockedYuantouHiss)
            {
                hissStatus = "[4 圆头哈气:拾取信物解锁]";
            }
            else if (Time.time < hissCooldownUntil)
            {
                hissStatus = "[4 圆头哈气:冷却 " + (hissCooldownUntil - Time.time).ToString("F1") + "s]";
            }
            else if (extraActions != null && !extraActions.IsSuper && extraActions.Energy < 35f)
            {
                hissStatus = "[4 圆头哈气:差" + Mathf.CeilToInt(35f - extraActions.Energy) + "能]";
            }
            else
            {
                hissStatus = "[4 圆头哈气:就绪(35能)]";
            }

            string skillLine = Workshop
                ? ((Level04SessionState.UnlockedOwlGlide ? "3 夜枭滑翔" : "工坊") + " 能量 " + (extraActions != null ? (int)extraActions.Energy : 0))
                : (glideTag + " " + hissStatus);
            string pipeMode = Level04SessionState.PipesEnabled ? "管道:开(F8)" : "管道:关";

            subGearSkillText.text = string.Format(
                "装备[头:{0}|颈:{1}|尾:{2}]  {3}  {4}  | J普攻 K推怪 Shift闪避 E交互 F满能变身",
                gHead, gNeck, gTail, skillLine, pipeMode);
        }

        if (promptBannerText != null)
        {
            if (health != null && health.IsDead)
            {
                promptBannerText.text = "哈基米力竭倒下！按 [R] 从本关入口快照重试";
            }
            else if (Time.time < toastUntil && !string.IsNullOrEmpty(toastMessage))
            {
                promptBannerText.text = "★ " + toastMessage;
            }
            else if (Level04InteractionManager.Instance != null && Level04InteractionManager.Instance.CurrentCandidate != null)
            {
                promptBannerText.text = Level04InteractionManager.Instance.CurrentCandidate.PromptText;
            }
            else if (!string.IsNullOrEmpty(Level04SessionState.EndingOutcomeMessage))
            {
                promptBannerText.text = Level04SessionState.EndingOutcomeMessage;
            }
            else
            {
                promptBannerText.text = "";
            }
        }

        if (bossHudPanel != null)
        {
            if (bossReference == null && !Workshop) bossReference = FindObjectOfType<YuantouBossController>();
            if (meowlReference == null && Workshop) meowlReference = FindObjectOfType<MeowlBossController>();

            bool showYuantou = bossReference != null;
            bool showMeowl = !showYuantou && meowlReference != null;
            bossHudPanel.SetActive(showYuantou || showMeowl);

            if (showYuantou)
            {
                string phaseTag = bossReference.IsVictory
                    ? "试炼通过 · 主动对话选结局"
                    : (bossReference.IsPhase2 ? "第二阶段 · 换边与哈气跳压" : "第一阶段 · 左桶双印破阵");
                string lockTag = bossReference.IsVictory
                    ? "已击败 (0 / 21)"
                    : (bossReference.IsVulnerableNow
                        ? ("🔓 破绽爪印开放: " + bossReference.VulnerableSecondsRemaining.ToString("F1") + "s")
                        : ("🔒 护阵生效 · 启用" + (bossReference.LitBellSide < 0 ? "左桶(x=-5)" : "右桶(x=+5)")));
                bossHpText.text = string.Format("B04 圆头猫 [{0}]   剩余耐久: {1} / {2}   |   {3}",
                    phaseTag, bossReference.RemainingHits, bossReference.MaxBossHits, lockTag);
                if (bossHpFill != null)
                {
                    bossHpFill.fillAmount = Mathf.Clamp01((float)bossReference.RemainingHits / Mathf.Max(1, bossReference.MaxBossHits));
                    bossHpFill.color = bossReference.IsVulnerableNow
                        ? new Color(0.32f, 1f, 0.68f, 1f)
                        : (bossReference.IsPhase2 ? new Color(0.95f, 0.25f, 0.62f, 1f) : new Color(0.98f, 0.56f, 0.18f, 1f));
                }
            }
            else if (showMeowl)
            {
                string phaseTag = meowlReference.IsDead
                    ? "已击败 · 拾取羽毛信物"
                    : (meowlReference.reverse ? "第二阶段 · 左右镜像+折返掠翼" : "第一阶段 · 踩钮断电+展翼俯冲");
                string lockTag = meowlReference.IsDead
                    ? "已击败 (0 / 18)"
                    : (meowlReference.IsVulnerableNow
                        ? ("🔓 破绽爪印开放: " + meowlReference.VulnerableSecondsRemaining.ToString("F1") + "s")
                        : (meowlReference.mode == MeowlBossController.Mode.PowerOff
                            ? ("⚡ 护罩断电: " + Mathf.Max(0f, meowlReference.timer).ToString("F1") + "s (快按E穿管)")
                            : "🔒 检修台护罩通电中"));
                bossHpText.text = string.Format("B03 Meowl [{0}]   剩余耐久: {1} / 18   |   {2}",
                    phaseTag, meowlReference.RemainingHits, lockTag);
                if (bossHpFill != null)
                {
                    bossHpFill.fillAmount = Mathf.Clamp01(meowlReference.RemainingHits / 18f);
                    bossHpFill.color = meowlReference.IsVulnerableNow
                        ? new Color(0.32f, 1f, 0.68f, 1f)
                        : (meowlReference.reverse ? new Color(0.95f, 0.45f, 0.25f, 1f) : new Color(0.32f, 0.78f, 0.98f, 1f));
                }
            }
        }

        if (whiteFlashOverlay != null)
        {
            if (whiteFlashTimer > 0f)
            {
                whiteFlashTimer = Mathf.Max(0f, whiteFlashTimer - Time.deltaTime);
                whiteFlashOverlay.color = new Color(1f, 1f, 1f, (whiteFlashTimer / whiteFlashDuration) * 0.78f);
            }
            else
            {
                whiteFlashOverlay.color = Color.clear;
            }
        }
    }

    private string ShortGearLabel(int slot)
    {
        int s = Level04SessionState.EquipSetsV15[slot];
        int q = Level04SessionState.EquipQualitiesV15[slot];
        if (s < 0 || q < 0) return "无";
        return EquipmentV15.SetNames[s] + "·" + EquipmentV15.ItemNames[s][slot] + "(" + EquipmentV15.QualityNames[q] + ")";
    }

    // ================= R5 DOME SHOP MODAL（v1.5 装备：5 套 x 3 部位 x 4 品质） =================
    public void OpenDomeShopModal()
    {
        shopOpenedFrame = Time.frameCount;
        if (shopModalPanel == null) return;
        if (Level04InteractionManager.Instance != null) Level04InteractionManager.Instance.SetModalLock(true);
        EquipmentV15.EnsureShopInitialized(Level04SessionState.ShopV15,
            Level04SessionState.EquipSetsV15, Level04SessionState.EquipQualitiesV15);
        pendingDirectSlot = -1;
        pendingDirectSet = -1;
        shopModalPanel.SetActive(true);
        RefreshShopSlotButtons();
        SelectShopItem(selectedShopSlot);
    }

    private void RefreshShopSlotButtons()
    {
        EquipShopStateV15 shop = Level04SessionState.ShopV15;
        if (shop == null || shop.offers == null) return;
        for (int s = 0; s < 3; s++)
        {
            if (shopSlotLabels[s] == null || shop.offers[s] == null) continue;
            EquipOfferV15 o = shop.offers[s];
            shopSlotLabels[s].text = o.sold
                ? (EquipmentV15.SlotNames[s] + " · 已售出")
                : (EquipmentV15.SlotNames[s] + " · " + EquipmentV15.SetNames[o.set] + "·" + EquipmentV15.QualityNames[o.quality] + " (" + EquipmentV15.PriceOf(o) + "币)");
        }
    }

    public void CloseDomeShopModal()
    {
        pendingDirectSlot = -1;
        pendingDirectSet = -1;
        if (shopModalPanel != null) shopModalPanel.SetActive(false);
        if (Level04InteractionManager.Instance != null) Level04InteractionManager.Instance.SetModalLock(false);
    }

    public void SelectShopItem(int slot)
    {
        selectedShopSlot = Mathf.Clamp(slot, 0, 2);
        if (pendingDirectSlot != selectedShopSlot) { pendingDirectSlot = -1; pendingDirectSet = -1; }
        if (shopCompareText == null) return;

        EquipShopStateV15 shop = Level04SessionState.ShopV15;
        EquipmentV15.EnsureShopInitialized(shop, Level04SessionState.EquipSetsV15, Level04SessionState.EquipQualitiesV15);
        EquipOfferV15 offer = shop.offers[selectedShopSlot];
        int coins = Level04SessionState.FishCoins;

        string curEquip = ShortGearLabel(selectedShopSlot);

        if (pendingDirectSlot == selectedShopSlot && pendingDirectSet >= 0)
        {
            int floor = EquipmentV15.QualityFloor(selectedShopSlot, Level04SessionState.EquipQualitiesV15);
            int dprice = EquipmentV15.PriceByQuality[floor];
            shopCompareText.text = string.Format(
                "<b>【定向选购】{0} → {1}（{2}）</b>\n当前该槽：{3}\n定向品质＝该槽下限（{2}），价格 {4} 币\n<b>按 Tab 切换套装（{1} = 第 {5}/5 套） · [Enter/E] 确认购买 · [Esc] 取消</b>\n本店定向次数：{6}",
                EquipmentV15.SlotNames[selectedShopSlot], EquipmentV15.SetNames[pendingDirectSet], EquipmentV15.QualityNames[floor],
                curEquip, dprice, pendingDirectSet + 1, shop.directUsed ? "已用" : "可用（每店 1 次）");
            return;
        }

        if (offer == null || offer.sold)
        {
            int rcostSold = EquipmentV15.RefreshCost(shop.refreshCount);
            shopCompareText.text = string.Format(
                "<b>{0} · 该货位已售出</b>\n按 [R] 刷新补货（{1} 币，本店剩余 {2} 次）\n[Esc] 关闭商店",
                EquipmentV15.SlotNames[selectedShopSlot], rcostSold, 2 - shop.refreshCount);
            return;
        }

        int itemId = EquipmentV15.ItemId(offer.set, selectedShopSlot);
        int price = EquipmentV15.PriceOf(offer);
        int diff = price - coins;
        string affordLine = diff <= 0
            ? "<color=#FFE066>售价：" + price + " 鱼干币（当前余额 " + coins + " 币，[Enter/E] 购买并立即换装）</color>"
            : "<color=#FF7777>售价：" + price + " 鱼干币（余额不足，还差 " + diff + " 币）</color>";
        int rcost = EquipmentV15.RefreshCost(shop.refreshCount);
        shopCompareText.text = string.Format(
            "<b>{0} · Q0{1} {2} · {3}（{4}）</b>\n当前该槽：{5}\n{6}\n{7}\n{8}\n[Tab] 定向选购（本店{9}）  [R] 刷新 {10} 币（剩 {11} 次）  [1][2][3] 换部位  [Esc] 关闭",
            EquipmentV15.SlotNames[selectedShopSlot], offer.set + 1, EquipmentV15.SetNames[offer.set], EquipmentV15.ItemName(itemId), EquipmentV15.QualityNames[offer.quality],
            curEquip, EquipmentV15.EffectSummary(itemId, offer.quality), EquipmentV15.SetBonusSummary(offer.set), affordLine,
            shop.directUsed ? "已用" : "可用（每店 1 次）", rcost, 2 - shop.refreshCount);
    }

    public void ConfirmBuySelectedShopItem()
    {
        string msg;
        EquipShopStateV15 shop = Level04SessionState.ShopV15;
        EquipmentV15.EnsureShopInitialized(shop, Level04SessionState.EquipSetsV15, Level04SessionState.EquipQualitiesV15);

        if (pendingDirectSlot == selectedShopSlot && pendingDirectSet >= 0)
        {
            bool okDirect = EquipmentV15.TryBuyDirected(selectedShopSlot, pendingDirectSet, shop,
                Level04SessionState.EquipSetsV15, Level04SessionState.EquipQualitiesV15,
                ref Level04SessionState.FishCoins, out msg);
            if (okDirect) Level04SessionState.BoughtAnythingInDomeShop = true;
            pendingDirectSlot = -1;
            pendingDirectSet = -1;
            if (okDirect) RefreshEquipmentStats();
            ShowToast(msg);
            RefreshShopSlotButtons();
            SelectShopItem(selectedShopSlot);
            return;
        }

        bool ok = EquipmentV15.TryBuyOffer(shop.offers[selectedShopSlot], selectedShopSlot,
            Level04SessionState.EquipSetsV15, Level04SessionState.EquipQualitiesV15,
            ref Level04SessionState.FishCoins, out msg);
        if (!ok) { ShowToast(msg); SelectShopItem(selectedShopSlot); return; }
        Level04SessionState.BoughtAnythingInDomeShop = true;
        RefreshEquipmentStats();
        ShowToast(msg + "　余 " + Level04SessionState.FishCoins + " 币");
        RefreshShopSlotButtons();
        SelectShopItem(selectedShopSlot);
    }

    public void RefreshShopV15()
    {
        string msg;
        EquipShopStateV15 shop = Level04SessionState.ShopV15;
        EquipmentV15.EnsureShopInitialized(shop, Level04SessionState.EquipSetsV15, Level04SessionState.EquipQualitiesV15);
        bool ok = EquipmentV15.TryRefreshShop(shop, Level04SessionState.EquipSetsV15, Level04SessionState.EquipQualitiesV15,
            ref Level04SessionState.FishCoins, out msg);
        ShowToast(msg);
        pendingDirectSlot = -1;
        pendingDirectSet = -1;
        RefreshShopSlotButtons();
        SelectShopItem(selectedShopSlot);
    }

    // ================= R5 EXIT CONFIRM MODAL =================
    public void OpenDomeExitConfirmModal()
    {
        if (exitConfirmModalPanel == null) return;
        if (Level04InteractionManager.Instance != null) Level04InteractionManager.Instance.SetModalLock(true);
        exitConfirmModalPanel.SetActive(true);

        string prompt = Workshop
            ? "<b>前往装罐车间检修台挑战 B03 Meowl（踩钮断电 · 18下）？</b>\n（确认后将保存当前生命、能量、装备与碎片快照，进入 16 格检修台首领战场）"
            : "<b>前往屋顶挑战 B04 圆头猫（双桶试炼 · 21下）？</b>\n（确认后将保存当前生命、能量、装备与碎片快照，进入 20 格霓彩屋顶首领战场）";
        if (exitConfirmPromptText != null) exitConfirmPromptText.text = prompt;
    }

    public void CloseExitConfirmModal()
    {
        if (exitConfirmModalPanel != null) exitConfirmModalPanel.SetActive(false);
        if (Level04InteractionManager.Instance != null) Level04InteractionManager.Instance.SetModalLock(false);
        ShowToast("继续在穹顶站准备");
    }

    public void ConfirmEnterBossArena()
    {
        if (exitConfirmModalPanel != null) exitConfirmModalPanel.SetActive(false);
        if (Level04InteractionManager.Instance != null) Level04InteractionManager.Instance.SetModalLock(false);
        int hp = health != null ? health.CurrentLives : 9;
        float en = extraActions != null ? extraActions.Energy : 50f;
        Level04SessionState.SavePreBossSnapshot(hp, en);
        XuScene.Open(Workshop ? "Level03_Boss_Meowl" : "Level04_Boss_Yuantou");
    }

    // ================= v1.5 B04 DUAL ENDING CHOICE MODAL =================
    public void OpenDualEndingChoiceModal()
    {
        if (endingModalPanel == null) return;
        if (Level04InteractionManager.Instance != null) Level04InteractionManager.Instance.SetModalLock(true);
        endingModalPanel.SetActive(true);
        pendingEndingBranch = 0;
        endingKeysReleasedSinceOpen = false;
        if (endingPrimaryGroup != null) endingPrimaryGroup.SetActive(true);
        if (endingSubConfirmGroup != null) endingSubConfirmGroup.SetActive(false);
        if (endingArtPreview != null) endingArtPreview.gameObject.SetActive(false);

        if (endingBodyText != null)
        {
            endingBodyText.text =
                "<b>圆头猫的犹豫（第四关分支选择）</b>\n" +
                "“我守了这座城这么久，真能把守护使命交给你吗？还是你要去虫洞另一边看看？”\n\n" +
                "<color=#88FFCC>当前状态：已习得 [4键 圆头哈气]  |  本局已收集碎片 " + Level04SessionState.CurrentFragmentCount + "/9  |  鱼干币 " + Level04SessionState.FishCoins + "</color>\n" +
                "<color=#FFE58F>[1] 结局一 · 交托（不劝说，交出 8 片结束本局）    [2] 结局二 · 劝说共享（开启星潮虫洞继续第五关）</color>";
        }
    }

    public void ChooseEndingBranch(int branch)
    {
        if (!endingKeysReleasedSinceOpen)
        {
            ShowToast("请先松开按键，再确认结局选择");
            return;
        }
        pendingEndingBranch = branch;
        if (endingPrimaryGroup != null) endingPrimaryGroup.SetActive(false);
        if (endingSubConfirmGroup != null) endingSubConfirmGroup.SetActive(true);

        if (endingArtPreview != null)
        {
            Sprite sp = NeonGlassArt.Get(branch == 1 ? "EndingEntrust" : "EndingShare");
            endingArtPreview.sprite = sp;
            endingArtPreview.preserveAspect = true;
            endingArtPreview.gameObject.SetActive(sp != null);
        }

        if (endingBodyText != null)
        {
            endingBodyText.text = (branch == 1)
                ? "<b>【二次确认 · 结局一：交托】</b>\n不劝说圆头猫，将已收集的 8 枚九命碎片全部交托给它守护并结束本局（结算记录：本局收集 8/9 · 当前持有 0）。\n确认结束本局吗？"
                : "<b>【二次确认 · 劝说继续第五关】</b>\n劝说圆头猫共同见证两界真相，保留全部 8/9 碎片与四项主动技能，开启右侧 M08 星潮虫洞前往失落喵星！\n确认劝说吗？";
        }
    }

    public void CancelEndingSubConfirm()
    {
        pendingEndingBranch = 0;
        if (endingPrimaryGroup != null) endingPrimaryGroup.SetActive(true);
        if (endingSubConfirmGroup != null) endingSubConfirmGroup.SetActive(false);
        if (endingArtPreview != null) endingArtPreview.gameObject.SetActive(false);
        if (endingBodyText != null)
        {
            endingBodyText.text =
                "<b>圆头猫：</b>“想好了再告诉我——交给我守着，还是劝我替你打开星潮虫洞？”\n\n" +
                "<color=#FFD97D>已返回选择页（奖励去重保护：碎片 " + Level04SessionState.CurrentFragmentCount + "/9，鱼干币 " + Level04SessionState.FishCoins + "）</color>";
        }
    }

    public void ConfirmFinalEndingDecision()
    {
        if (pendingEndingBranch == 1)
        {
            Level04SessionState.FinalizeEntrustEnding();
            if (endingSubConfirmGroup != null) endingSubConfirmGroup.SetActive(false);
            if (endingPrimaryGroup != null) endingPrimaryGroup.SetActive(true);
            if (endingArtPreview != null)
            {
                Sprite sp = NeonGlassArt.Get("EndingEntrust");
                endingArtPreview.sprite = sp;
                endingArtPreview.gameObject.SetActive(sp != null);
            }
            if (endingBodyText != null)
            {
                endingBodyText.text =
                    "<b>★ 结局一：交托（本局正式完结）</b>\n" +
                    "哈基米没有强求，将收集到的八枚碎片悉数交由圆头猫守护，霓虹喵城灯火长明。\n" +
                    "<color=#FFE066>正式结算记录：本局收集 " + Level04SessionState.CurrentFragmentCount + " / 9   |   当前持有：" + Level04SessionState.HeldFragmentCount + "   |   鱼干币：" + Level04SessionState.FishCoins + "</color>";
            }
        }
        else if (pendingEndingBranch == 2)
        {
            Level04SessionState.OpenSharedWormholeForLevel5();
            if (endingModalPanel != null) endingModalPanel.SetActive(false);
            if (Level04InteractionManager.Instance != null) Level04InteractionManager.Instance.SetModalLock(false);
            ShowToast("劝说成功！右侧 M08 星潮虫洞已开启，走过去按 [E] 进入第五关（持有 8/9 + 四技能）！", 4.0f);
        }
    }

    public void CloseEndingModalForFreePlay()
    {
        if (endingModalPanel != null) endingModalPanel.SetActive(false);
        if (Level04InteractionManager.Instance != null) Level04InteractionManager.Instance.SetModalLock(false);
        ShowToast("可在屋顶按 [4] 试用「圆头哈气」，随时靠近圆头猫按 [E] 重新对话");
    }

    // ================= UGUI BUILDER =================
    private void BuildCanvasUI()
    {
        if (uiCanvas != null) return;
        Transform existing = transform.Find("Level04_HUDCanvas");
        if (existing != null) DestroyImmediate(existing.gameObject);

        Font font = Level04ArtLibrary.GetUIFont();

        GameObject canvasObj = new GameObject("Level04_HUDCanvas");
        canvasObj.transform.SetParent(transform, false);
        uiCanvas = canvasObj.AddComponent<Canvas>();
        uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        uiCanvas.sortingOrder = 200;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        // Expand keeps the entire reference rectangle visible even on narrower displays.
        scaler.referenceResolution = Level04CameraFollow.ReferenceSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        RectTransform frame = new GameObject("GameplayFrame", typeof(RectTransform)).GetComponent<RectTransform>();
        frame.SetParent(canvasObj.transform, false);
        frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0.5f, 0.5f);
        frame.sizeDelta = scaler.referenceResolution;
        frame.anchoredPosition = Vector2.zero;
        canvasObj.AddComponent<GraphicRaycaster>();

        if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        GameObject topBar = CreatePanel(frame, "TopHUD", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -88f), new Vector2(0f, 88f), new Color(0.05f, 0.06f, 0.12f, 0.88f));
        topBar.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
        topBar.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;

        topStatusText = CreateText(topBar.transform, "TopStatus", font, 21, TextAnchor.MiddleLeft, new Color(0.96f, 0.96f, 1f, 1f));
        SetStretch(topStatusText.rectTransform, 22f, 8f, -22f, -42f);

        subGearSkillText = CreateText(topBar.transform, "SubStatus", font, 17, TextAnchor.MiddleLeft, new Color(0.68f, 0.88f, 0.98f, 1f));
        SetStretch(subGearSkillText.rectTransform, 22f, 44f, -22f, -6f);

        bossHudPanel = CreatePanel(frame, "BossHUD", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(980f, 68f), new Color(0.09f, 0.05f, 0.14f, 0.90f));
        bossHpText = CreateText(bossHudPanel.transform, "BossHPText", font, 20, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.75f, 1f));
        SetStretch(bossHpText.rectTransform, 16f, 4f, -16f, -30f);

        GameObject barBg = CreatePanel(bossHudPanel.transform, "BarBg", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(920f, 16f), new Color(0.2f, 0.2f, 0.25f, 1f));
        GameObject barFillObj = CreatePanel(barBg.transform, "BarFill", new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Color(0.98f, 0.56f, 0.18f, 1f));
        bossHpFill = barFillObj.GetComponent<Image>();
        bossHpFill.sprite = Level04ArtLibrary.GetWhiteSquare();
        bossHpFill.type = Image.Type.Filled;
        bossHpFill.fillMethod = Image.FillMethod.Horizontal;

        GameObject bottomBanner = CreatePanel(frame, "PromptBanner", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 42f), new Vector2(1180f, 52f), new Color(0.06f, 0.08f, 0.15f, 0.86f));
        promptBannerText = CreateText(bottomBanner.transform, "PromptText", font, 21, TextAnchor.MiddleCenter, new Color(1f, 0.90f, 0.45f, 1f));
        SetStretch(promptBannerText.rectTransform, 16f, 4f, -16f, -4f);

        // Shop Modal
        shopModalPanel = CreatePanel(frame, "DomeShopModal", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 500f), new Color(0.07f, 0.09f, 0.18f, 0.96f));
        Text shopTitle = CreateText(shopModalPanel.transform, "ShopTitle", font, 28, TextAnchor.MiddleCenter, new Color(0.45f, 0.95f, 1f, 1f));
        shopTitle.text = "装备商店 · 15 件饰品（5 套 × 4 品质）";
        SetRect(shopTitle.rectTransform, new Vector2(0f, 195f), new Vector2(880f, 50f));

        shopCompareText = CreateText(shopModalPanel.transform, "ShopCompare", font, 21, TextAnchor.MiddleLeft, Color.white);
        shopCompareText.supportRichText = true;
        SetRect(shopCompareText.rectTransform, new Vector2(0f, 35f), new Vector2(860f, 220f));

        Button shopSlotBtn0 = CreateButton(shopModalPanel.transform, "BtnSlot1", "头 · 商品", font, new Vector2(-300f, -115f), new Vector2(260f, 52f), new Color(0.18f, 0.32f, 0.52f, 1f), () => SelectShopItem(0));
        Button shopSlotBtn1 = CreateButton(shopModalPanel.transform, "BtnSlot2", "颈 · 商品", font, new Vector2(0f, -115f), new Vector2(260f, 52f), new Color(0.18f, 0.32f, 0.52f, 1f), () => SelectShopItem(1));
        Button shopSlotBtn2 = CreateButton(shopModalPanel.transform, "BtnSlot3", "尾 · 商品", font, new Vector2(300f, -115f), new Vector2(260f, 52f), new Color(0.18f, 0.32f, 0.52f, 1f), () => SelectShopItem(2));
        shopSlotLabels[0] = shopSlotBtn0.GetComponentInChildren<Text>();
        shopSlotLabels[1] = shopSlotBtn1.GetComponentInChildren<Text>();
        shopSlotLabels[2] = shopSlotBtn2.GetComponentInChildren<Text>();
        CreateButton(shopModalPanel.transform, "BtnBuy", "购买并换装 [Enter]", font, new Vector2(-285f, -195f), new Vector2(250f, 56f), new Color(0.16f, 0.62f, 0.42f, 1f), ConfirmBuySelectedShopItem);
        CreateButton(shopModalPanel.transform, "BtnRefresh", "刷新 [R]", font, new Vector2(0f, -195f), new Vector2(180f, 56f), new Color(0.24f, 0.42f, 0.62f, 1f), RefreshShopV15);
        CreateButton(shopModalPanel.transform, "BtnCloseShop", "关闭 [Esc]", font, new Vector2(270f, -195f), new Vector2(230f, 56f), new Color(0.45f, 0.25f, 0.32f, 1f), CloseDomeShopModal);
        shopModalPanel.SetActive(false);

        // Exit Confirm Modal
        exitConfirmModalPanel = CreatePanel(frame, "DomeExitModal", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780f, 340f), new Color(0.08f, 0.08f, 0.16f, 0.96f));
        exitConfirmPromptText = CreateText(exitConfirmModalPanel.transform, "ExitPrompt", font, 23, TextAnchor.MiddleCenter, Color.white);
        exitConfirmPromptText.supportRichText = true;
        SetRect(exitConfirmPromptText.rectTransform, new Vector2(0f, 45f), new Vector2(700f, 160f));
        CreateButton(exitConfirmModalPanel.transform, "BtnConfirmExit", "确认进入圆头猫战场 [Enter]", font, new Vector2(-155f, -95f), new Vector2(290f, 56f), new Color(0.18f, 0.62f, 0.45f, 1f), ConfirmEnterBossArena);
        CreateButton(exitConfirmModalPanel.transform, "BtnCancelExit", "继续准备 [Esc]", font, new Vector2(165f, -95f), new Vector2(250f, 56f), new Color(0.38f, 0.32f, 0.44f, 1f), CloseExitConfirmModal);
        exitConfirmModalPanel.SetActive(false);

        // v1.5 Dual Ending Choice Modal (with ending illustration preview!)
        endingModalPanel = CreatePanel(frame, "DualEndingModal", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1020f, 520f), new Color(0.06f, 0.09f, 0.17f, 0.96f));
        GameObject artObj = CreatePanel(endingModalPanel.transform, "EndingIllustration", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 128f), new Vector2(360f, 180f), Color.white);
        endingArtPreview = artObj.GetComponent<Image>();
        endingArtPreview.gameObject.SetActive(false);

        endingBodyText = CreateText(endingModalPanel.transform, "EndingBody", font, 21, TextAnchor.MiddleCenter, Color.white);
        endingBodyText.supportRichText = true;
        SetRect(endingBodyText.rectTransform, new Vector2(0f, -20f), new Vector2(920f, 175f));

        endingPrimaryGroup = new GameObject("PrimaryButtons", typeof(RectTransform));
        endingPrimaryGroup.transform.SetParent(endingModalPanel.transform, false);
        CreateButton(endingPrimaryGroup.transform, "BtnEntrust", "[1] 结局一：交托（交出8片结束本局）", font, new Vector2(-285f, -185f), new Vector2(330f, 58f), new Color(0.22f, 0.48f, 0.65f, 1f), () => ChooseEndingBranch(1));
        CreateButton(endingPrimaryGroup.transform, "BtnContinue", "[2] 劝说共享（开启星潮虫洞进第五关）", font, new Vector2(80f, -185f), new Vector2(350f, 58f), new Color(0.52f, 0.25f, 0.68f, 1f), () => ChooseEndingBranch(2));
        CreateButton(endingPrimaryGroup.transform, "BtnFreeTrial", "留在战场试招 [Esc]", font, new Vector2(380f, -185f), new Vector2(200f, 58f), new Color(0.25f, 0.35f, 0.35f, 1f), CloseEndingModalForFreePlay);

        endingSubConfirmGroup = new GameObject("SubConfirmButtons", typeof(RectTransform));
        endingSubConfirmGroup.transform.SetParent(endingModalPanel.transform, false);
        CreateButton(endingSubConfirmGroup.transform, "BtnSubYes", "确认决定 [Enter/E]", font, new Vector2(-155f, -185f), new Vector2(260f, 58f), new Color(0.18f, 0.65f, 0.44f, 1f), ConfirmFinalEndingDecision);
        CreateButton(endingSubConfirmGroup.transform, "BtnSubCancel", "返回重选 [Esc]", font, new Vector2(155f, -185f), new Vector2(250f, 58f), new Color(0.48f, 0.28f, 0.32f, 1f), CancelEndingSubConfirm);
        endingSubConfirmGroup.SetActive(false);
        endingModalPanel.SetActive(false);

        GameObject flashObj = CreatePanel(frame, "WhiteFlash", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
        whiteFlashOverlay = flashObj.GetComponent<Image>();
        whiteFlashOverlay.raycastTarget = false;
    }

    private static GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        Image img = go.GetComponent<Image>();
        img.color = color;
        return go;
    }

    private static Text CreateText(Transform parent, string name, Font font, int size, TextAnchor align, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        Text t = go.GetComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    private static Button CreateButton(Transform parent, string name, string label, Font font, Vector2 pos, Vector2 size, Color bgCol, UnityEngine.Events.UnityAction onClick)
    {
        GameObject panel = CreatePanel(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, bgCol);
        Button btn = panel.AddComponent<Button>();
        btn.onClick.AddListener(onClick);
        Text txt = CreateText(panel.transform, "Label", font, 18, TextAnchor.MiddleCenter, Color.white);
        SetStretch(txt.rectTransform, 6f, 4f, -6f, -4f);
        txt.text = label;
        return btn;
    }

    private static void SetStretch(RectTransform rt, float left, float top, float right, float bottom)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, -bottom);
        rt.offsetMax = new Vector2(right, -top);
    }

    private static void SetRect(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }
}
}
