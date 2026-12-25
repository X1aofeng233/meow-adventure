using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// Level 4 Boss B04 圆头猫 (Yuantou Cat) v1.5 "双桶试炼" Controller (v1.5 Section 7.4, 9.4, Pages 16, 20, 29, 31):
/// - 20-grid rooftop arena (x in [-10.0, +10.0], floorY = 0).
/// - Total durability = 21 effective J hits:
///   * Phase 1: 10 hits (21 -> 11, capped at 11 before 0.8s phase transition!).
///   * Phase 2: 11 hits (11 -> 0).
/// - Dual Barrel + Bell + 2 Cat-Paw Marks + Side Pipes:
///   * Left station at x = -5.0 (Grid 5): Bell rope at -7.0 (Grid 3), Drop zone [-6.25, -3.75], Barrel rope at -3.0 (Grid 7).
///   * Right station at x = +5.0 (Grid 15): Barrel rope at +3.0 (Grid 13), Drop zone [+3.75, +6.25], Bell rope at +7.0 (Grid 17).
///   * Two marked E16 adds enter from opposite sides. Ringing active bell gathers both E16 to center ±0.5U.
///   * Pulling active barrel rope drops barrel (0.65s warning + 0.35s fall) on adds (NEVER damages Boss directly).
///   * Smashing 2 marked adds in one barrel (or 1+1 after 2 consecutive Phase-2 misses) breaks Boss barrier!
///   * Missing, hitting only 1 add, or killing adds early replenishes barrel & missing adds after 2.0s WITHOUT healing Boss.
/// - Moves & Vulnerability:
///   * Phase 1: Jump Slam (圆身跳压: 1.0s windup [last 0.5s locked], 0.45s jump, radius 1.6U) every 8.0s (0.5s pause while shielded).
///   * Barrier Break: immediately interrupts normal loop -> Jump Slam to drop point -> 2.70s Exhausted Vulnerability (疲惫姿态 + 破绽爪印)!
///   * Phase 2: lights Right side first, then alternates sides after each vulnerability; loop is 圆头哈气 (0.8s puff, radius 3.5U, 0.35s wave: pushes ONLY player 1U, NEVER scatters adds!) -> 圆身跳压 -> 6.0s gather window.
/// - Victory & Active Dual-Ending Flow:
///   * At 0/21: drops glowing Skill Token (S04 圆头哈气 + 8/9 fragment + 35 energy top-up) & P08 full catnip bundle;
///   * Yuantou waits with dialogue bubble ("我守了这么久，真能把它交给你吗？"); player actively presses [E] to choose Entrust (8/9, held 0) or Persuade/Share (opens M08 星潮虫洞).
/// </summary>
public class YuantouBossController : CombatTestDummy
{
    public enum BossState
    {
        IntroObserve,
        GuardWait,
        HissWindup,
        HissBurst,
        SlamWindup,
        SlamAirborne,
        ShieldedShortPause,
        VulnerableFatigued,
        PhaseTransition,
        AwakenedVictory
    }

    [Header("v1.5 20-Grid Rooftop Coordinates")]
    public float arenaMinX = -9.6f;
    public float arenaMaxX = 9.6f;
    public float floorY = 0f;
    public float leftDropCenterX = -5.0f;  // Grid x = 5
    public float rightDropCenterX = 5.0f;  // Grid x = 15

    [Header("Scene References")]
    public HangingBarrelTrap leftDedicatedCrate;
    public HangingBarrelTrap rightDedicatedCrate;
    public Level04EnemyAgent[] markedAdds = new Level04EnemyAgent[2];
    public SpriteRenderer leftActiveHalo;
    public SpriteRenderer rightActiveHalo;
    public SpriteRenderer barrierShieldRenderer;
    public SpriteRenderer clawMarkRenderer;
    public SpriteRenderer[] domeNeonStrips;
    public GameObject wormholeExitVisual;
    public GameObject skillTokenPickupObject;
    public GameObject catnipP08PickupObject;
    public SpriteRenderer hissRingWarning;
    public SpriteRenderer slamShadowWarning;
    public SpriteRenderer bossMoveFxRenderer;

    [SerializeField] private BossState bossState = BossState.IntroObserve;
    [SerializeField] private bool isPhase2;
    [SerializeField] private int activeSideSign = -1; // -1 = Left (P1), +1 = Right (P2 initial, then alternates!)
    [SerializeField] private bool barrierBroken;

    private bool victoryLatched;
    private int facing = -1;
    private float stateTimer;
    private float bellCooldownUntil;
    private float replenishTimer;
    private bool replenishPending;
    private int consecutiveBarrelFailures;
    private int retainedPawMarks;
    private bool p2NeedsHissBeforeSlam;
    private bool slamTargetsDropZone;
    private float lockedSlamTargetX;
    private float airborneOffsetY;
    private bool currentAttackDealtPlayerDamage;

    public CombatTelegraphAndStunFX combatFX;
    private TextMesh bossOverheadStatus;

    private Sprite idlePortrait;
    private Sprite[] jumpSlamFrames;
    private Sprite[] slamFxFrames;
    private Sprite[] hissFxFrames;
    private Sprite[] clawFrames;
    private HajimiPlayerController player;

    public BossState CurrentState { get { return bossState; } }
    public bool IsPhase2 { get { return isPhase2; } }
    public bool IsVictory { get { return victoryLatched; } }
    public bool IsBarrierBroken { get { return barrierBroken; } }
    public bool IsVulnerableNow { get { return bossState == BossState.VulnerableFatigued && remainingHits > 0; } }
    public float VulnerableSecondsRemaining { get { return IsVulnerableNow ? Mathf.Max(0f, stateTimer) : 0f; } }
    public int MaxBossHits { get { return hitsToDefeat; } }
    public int LitBellSide { get { return activeSideSign; } }
    public int RetainedPawMarksThisRound { get { return retainedPawMarks; } }
    public float BellCooldownRemaining { get { return Mathf.Max(0f, bellCooldownUntil - Time.time); } }

    public override bool IsDead { get { return victoryLatched; } }

    protected override void Awake()
    {
        hitsToDefeat = 21; // v1.5: 10 + 11 = 21 hits!
        idlePortrait = Level04ArtLibrary.LoadSprite("04_霓虹喵城/02_首领/B04_圆头猫");
        jumpSlamFrames = Level04ArtLibrary.LoadSequentialFrames(
            "04_霓虹喵城/02_首领攻击/B04_圆头猫_圆身跳压/逐帧",
            new[] { "01_警戒", "02_蓄力", "03_起手", "04_跃起", "05_落地重压" });
        slamFxFrames = NeonGlassArt.Frames("SlamFX", 16);
        hissFxFrames = NeonGlassArt.Frames("HissFX", 16);
        clawFrames = NeonGlassArt.Frames("Claw", 8);

        base.Awake();
        EnsureBossFX();
        ResetBossEncounter();
    }

    private void EnsureBossFX()
    {
        if (combatFX == null) combatFX = GetComponent<CombatTelegraphAndStunFX>();
        if (combatFX == null) combatFX = gameObject.AddComponent<CombatTelegraphAndStunFX>();
        combatFX.targetSpriteRenderer = visual;
        combatFX.spriteVisualTransform = visual != null ? visual.transform : transform;
        combatFX.flashAnchorOffset = new Vector2(0.25f, 1.38f);
        combatFX.stunStarCenterOffset = new Vector2(0f, 1.55f);
        combatFX.EnsureFXObjects();

        if (bossOverheadStatus == null)
        {
            Transform old = transform.Find("BossStatusBadge");
            if (old != null) DestroyImmediate(old.gameObject);
            GameObject badge = new GameObject("BossStatusBadge");
            badge.transform.SetParent(transform, false);
            badge.transform.localPosition = new Vector3(0f, 1.92f, 0f);
            badge.transform.localScale = new Vector3(0.10f, 0.10f, 1f);
            bossOverheadStatus = badge.AddComponent<TextMesh>();
            bossOverheadStatus.font = Level04ArtLibrary.GetUIFont();
            bossOverheadStatus.fontSize = 27;
            bossOverheadStatus.anchor = TextAnchor.MiddleCenter;
            bossOverheadStatus.color = new Color(1f, 0.90f, 0.28f, 1f);
            MeshRenderer mr = badge.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sortingOrder = 55;
                if (bossOverheadStatus.font != null && bossOverheadStatus.font.material != null)
                    mr.sharedMaterial = bossOverheadStatus.font.material;
            }
        }
    }

    public void ResetBossEncounter()
    {
        hitsToDefeat = 21;
        remainingHits = 21;
        isPhase2 = false;
        victoryLatched = false;
        barrierBroken = false;
        activeSideSign = -1; // Phase 1 lights Left (-5.0U)
        bellCooldownUntil = 0f;
        replenishPending = false;
        replenishTimer = 0f;
        consecutiveBarrelFailures = 0;
        retainedPawMarks = 0;
        p2NeedsHissBeforeSlam = false;
        slamTargetsDropZone = false;
        airborneOffsetY = 0f;
        facing = -1;

        SetBossGroundX(2.4f);
        if (colliders != null)
        {
            for (int i = 0; i < colliders.Length; i++)
                if (colliders[i] != null) colliders[i].enabled = true;
        }
        if (visual != null)
        {
            visual.enabled = true;
            visual.sprite = idlePortrait;
            visual.color = Color.white;
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale = Vector3.one;
        }

        bossState = BossState.IntroObserve;
        stateTimer = 1.20f; // v1.5 line 114: 五场战斗都先给 1.2 秒观察时间

        HideAllWarningTelegraphs();
        ApplyDomeLighting(new Color(0.22f, 0.90f, 1f, 0.88f));
        if (wormholeExitVisual != null) wormholeExitVisual.SetActive(false);
        if (skillTokenPickupObject != null) skillTokenPickupObject.SetActive(false);
        if (catnipP08PickupObject != null) catnipP08PickupObject.SetActive(false);

        ResetBothBarrelsAndSpawnMarkedAdds();
        RefreshStationVisuals();
    }

    private void SetBossGroundX(float x)
    {
        float clamped = Mathf.Clamp(x, arenaMinX + 0.8f, arenaMaxX - 0.8f);
        transform.position = new Vector3(clamped, floorY, 0f);
        if (body != null)
        {
            body.simulated = true;
            body.position = new Vector2(clamped, floorY);
            body.velocity = Vector2.zero;
        }
    }

    private void ResetBothBarrelsAndSpawnMarkedAdds()
    {
        if (leftDedicatedCrate != null)
        {
            leftDedicatedCrate.bossOwner = this;
            leftDedicatedCrate.arenaSideSign = -1;
            leftDedicatedCrate.ResetTrap();
        }
        if (rightDedicatedCrate != null)
        {
            rightDedicatedCrate.bossOwner = this;
            rightDedicatedCrate.arenaSideSign = 1;
            rightDedicatedCrate.ResetTrap();
        }
        SpawnOrRespawnMarkedAdds();
    }

    private void SpawnOrRespawnMarkedAdds()
    {
        if (markedAdds == null || markedAdds.Length < 2) return;
        // Two marked E16 enter from opposite sides of the 20-grid rooftop!
        float[] spawnXs = activeSideSign < 0 ? new[] { -8.3f, 6.2f } : new[] { -6.2f, 8.3f };
        for (int i = 0; i < 2; i++)
        {
            Level04EnemyAgent add = markedAdds[i];
            if (add == null) continue;
            add.isArenaSummon = true;
            add.hasBarrelMark = true;
            add.roomId = "B04";
            add.platformFloorY = floorY;
            add.platformMinX = -9.5f;
            add.platformMaxX = 9.5f;
            add.gameObject.SetActive(true);
            if (add.IsDead || !replenishPending)
            {
                add.transform.position = new Vector3(spawnXs[i], floorY + 0.02f, 0f);
                add.ResetForTest();
                add.transform.position = new Vector3(spawnXs[i], floorY + 0.02f, 0f);
                Rigidbody2D rb = add.GetComponent<Rigidbody2D>();
                if (rb != null) rb.position = new Vector2(spawnXs[i], floorY + 0.02f);
            }
        }
    }

    private void DespawnMarkedAdds()
    {
        if (markedAdds == null) return;
        foreach (Level04EnemyAgent add in markedAdds)
        {
            if (add != null) add.gameObject.SetActive(false);
        }
    }

    private HangingBarrelTrap GetActiveBarrel()
    {
        return activeSideSign < 0 ? leftDedicatedCrate : rightDedicatedCrate;
    }

    public bool IsSideCurrentlyActive(int sideSign)
    {
        return !victoryLatched && !barrierBroken && sideSign == activeSideSign;
    }

    public bool CanRingArenaBell(int sideSign)
    {
        if (victoryLatched || barrierBroken || bossState == BossState.PhaseTransition || bossState == BossState.IntroObserve) return false;
        if (sideSign != activeSideSign) return false;
        if (Time.time < bellCooldownUntil) return false;
        return true;
    }

    public bool CanPullArenaBarrelRope(int sideSign)
    {
        if (victoryLatched || barrierBroken || bossState == BossState.PhaseTransition || bossState == BossState.IntroObserve) return false;
        if (sideSign != activeSideSign) return false;
        HangingBarrelTrap activeBarrel = GetActiveBarrel();
        return activeBarrel != null && !activeBarrel.HasTriggered;
    }

    public int GetBellLampVisualState(int sideSign)
    {
        if (victoryLatched || sideSign != activeSideSign || barrierBroken) return 0;
        if (Time.time < bellCooldownUntil || bossState == BossState.IntroObserve) return 2;
        return 1;
    }

    public bool TryTriggerArenaBell(int sideSign)
    {
        if (!CanRingArenaBell(sideSign)) return false;
        bellCooldownUntil = Time.time + 1.0f; // v1.5 line 207: 间隔 1 秒可重响

        float center = sideSign < 0 ? leftDropCenterX : rightDropCenterX;
        int aliveIdx = 0;
        if (markedAdds != null)
        {
            for (int i = 0; i < markedAdds.Length; i++)
            {
                Level04EnemyAgent add = markedAdds[i];
                if (add == null || add.IsDead) continue;
                float slotOffset = (aliveIdx == 0) ? -0.50f : 0.50f; // v1.5 line 225: 两只 E16 分别停在中心左右 0.5 格处
                add.LureToPoint(center + slotOffset, 5.0f);
                aliveIdx++;
            }
        }
        return true;
    }

    /// <summary>
    /// Callback from HangingBarrelTrap when an arena barrel finishes its 0.65s warning + 0.35s drop!
    /// </summary>
    public void OnArenaBarrelLanded(int sideSign, int markedAddsKilledByThisBarrel)
    {
        if (victoryLatched || bossState == BossState.PhaseTransition) return;
        if (sideSign != activeSideSign) return; // v1.5 line 226: 禁止旧桶在下一组亮灯后补记一次击败

        int totalMarksFilled = markedAddsKilledByThisBarrel + retainedPawMarks;
        if (totalMarksFilled >= 2)
        {
            // Barrier broken!! Immediately interrupt normal cycle and trigger Jump Slam onto drop zone!
            barrierBroken = true;
            replenishPending = false;
            consecutiveBarrelFailures = 0;
            retainedPawMarks = 0;
            DespawnMarkedAdds();

            float dropX = sideSign < 0 ? leftDropCenterX : rightDropCenterX;
            BeginJumpSlam(true, dropX);
        }
        else
        {
            // Missed or only hit 1 add -> schedule 2.0s barrel + missing add replenish WITHOUT healing Boss!
            consecutiveBarrelFailures++;
            if (isPhase2 && consecutiveBarrelFailures >= 2 && markedAddsKilledByThisBarrel >= 1)
            {
                // v1.5 line 158: 连续两轮失误后保留已砸中的印记，允许分两桶完成
                retainedPawMarks = 1;
            }
            replenishPending = true;
            replenishTimer = 2.0f;
        }
    }

    private void BeginJumpSlam(bool targetDropPoint, float dropCenterX)
    {
        HideAllWarningTelegraphs();
        bossState = BossState.SlamWindup;
        stateTimer = 1.00f; // v1.5 line 411: 蓄势 1.0 秒，最后 0.5 秒锁圈
        slamTargetsDropZone = targetDropPoint;
        lockedSlamTargetX = targetDropPoint ? dropCenterX : (player != null ? Mathf.Clamp(player.transform.position.x, arenaMinX + 1.4f, arenaMaxX - 1.4f) : transform.position.x);
        currentAttackDealtPlayerDamage = false;
    }

    private void BeginBossHiss()
    {
        HideAllWarningTelegraphs();
        bossState = BossState.HissWindup;
        stateTimer = 0.80f; // v1.5 line 412: 首领鼓腮 0.8 秒，半径 3.5 格
        currentAttackDealtPlayerDamage = false;
    }

    protected override void Update()
    {
        if (Time.timeScale == 0f) return;
        if (player == null) player = FindObjectOfType<HajimiPlayerController>();

        float dt = Application.isPlaying ? Time.deltaTime : 0.05f;
        RefreshStationVisuals();

        if (victoryLatched)
        {
            UpdateVictoryVisuals();
            return;
        }

        // v1.5 line 413: 空砸、只中一只或提前打死，2 秒后补桶及缺失小怪（不回满首领耐久）
        CheckAddEarlyDeathAndReplenish(dt);

        switch (bossState)
        {
            case BossState.IntroObserve:
                stateTimer -= dt;
                SetHeaderText("观察双桶布局 (" + Mathf.Max(0f, stateTimer).ToString("0.0") + "s) · 摇左铃聚两只小怪到桶下");
                if (stateTimer <= 0f)
                {
                    bossState = BossState.GuardWait;
                    stateTimer = 8.0f; // Phase 1 slams every 8s
                }
                break;

            case BossState.GuardWait:
            {
                if (player != null) facing = player.transform.position.x >= transform.position.x ? 1 : -1;
                SetBossSpriteFrame(-1, false);

                // v1.5 line 159: 两阶段只要下落预警已亮就等桶落地再出招
                HangingBarrelTrap activeBarrel = GetActiveBarrel();
                bool barrelDroppingNow = activeBarrel != null && activeBarrel.IsWarningOrFalling;
                if (!barrelDroppingNow)
                {
                    stateTimer -= dt;
                }

                string sideName = activeSideSign < 0 ? "左侧桶(x=-5)" : "右侧桶(x=+5)";
                string extraMark = retainedPawMarks > 0 ? " [已保留1枚猫印!]" : "";
                SetHeaderText("🛡 护阵生效 · 启用" + sideName + extraMark + " | 下次招式 " + Mathf.Max(0f, stateTimer).ToString("0.0") + "s");

                if (!barrelDroppingNow && stateTimer <= 0f)
                {
                    if (isPhase2 && p2NeedsHissBeforeSlam)
                    {
                        p2NeedsHissBeforeSlam = false;
                        BeginBossHiss();
                    }
                    else
                    {
                        BeginJumpSlam(false, 0f);
                    }
                }
                break;
            }

            case BossState.HissWindup:
            {
                stateTimer -= dt;
                SetHeaderText("⚠ 圆头哈气蓄力 (3.5格) · 只推玩家不散小怪！");
                if (hissRingWarning != null)
                {
                    hissRingWarning.gameObject.SetActive(true);
                    hissRingWarning.transform.position = new Vector3(transform.position.x, floorY + 0.65f, 0f);
                    float d = 7.0f; // radius 3.5U -> diameter 7.0U
                    hissRingWarning.transform.localScale = new Vector3(d, d, 1f);
                    hissRingWarning.color = new Color(0.32f, 0.96f, 1f, 0.35f + 0.35f * Mathf.Sin(Time.time * 18f));
                }
                UpdateMoveFxSprite(hissFxFrames, 1f - Mathf.Clamp01(stateTimer / 0.80f), 0, 7, 3.2f);
                if (stateTimer <= 0f)
                {
                    bossState = BossState.HissBurst;
                    stateTimer = 0.35f; // v1.5 line 412: 持续 0.35 秒
                }
                break;
            }

            case BossState.HissBurst:
            {
                stateTimer -= dt;
                UpdateMoveFxSprite(hissFxFrames, 1f - Mathf.Clamp01(stateTimer / 0.35f), 8, 15, 3.6f);
                // v1.5 line 412: 命中扣一格并外推 1 格。只推玩家，不打散已聚好的小怪！
                if (!currentAttackDealtPlayerDamage && player != null)
                {
                    float dist = Vector2.Distance(new Vector2(transform.position.x, floorY + 0.6f), EnemyPerceptionSensor.GetTargetCenter(player.transform));
                    if (dist <= 3.5f)
                    {
                        currentAttackDealtPlayerDamage = true;
                        TryHitPlayerAndPush(1.0f);
                    }
                }
                if (stateTimer <= 0f)
                {
                    HideAllWarningTelegraphs();
                    // v1.5 line 158: 第二阶段先哈气，再跳压催促换位，最后给 6 秒聚怪时间
                    BeginJumpSlam(false, 0f);
                }
                break;
            }

            case BossState.SlamWindup:
            {
                stateTimer -= dt;
                // First 0.5s tracks player (unless fixed to broken-barrier drop zone); last 0.5s locks circle!
                bool lockedNow = slamTargetsDropZone || stateTimer <= 0.50f;
                if (!lockedNow && player != null)
                {
                    lockedSlamTargetX = Mathf.Clamp(player.transform.position.x, arenaMinX + 1.4f, arenaMaxX - 1.4f);
                }
                facing = lockedSlamTargetX >= transform.position.x ? 1 : -1;
                SetBossSpriteFrame(stateTimer > 0.5f ? 1 : 2, false);

                if (slamShadowWarning != null)
                {
                    slamShadowWarning.gameObject.SetActive(true);
                    slamShadowWarning.transform.position = new Vector3(lockedSlamTargetX, floorY + 0.08f, 0f);
                    slamShadowWarning.transform.localScale = new Vector3(3.2f, 0.28f, 1f); // radius 1.6U -> width 3.2U
                    slamShadowWarning.color = lockedNow
                        ? new Color(1f, 0.22f, 0.22f, 0.92f)
                        : new Color(1f, 0.78f, 0.25f, 0.55f);
                }
                UpdateMoveFxSprite(slamFxFrames, 1f - Mathf.Clamp01(stateTimer / 1.00f), 0, 7, 2.4f);
                SetHeaderText(lockedNow
                    ? (barrierBroken ? "⚡ 护阵已破！圆身跳压锁圈 → 躲开后反击 2.7s！" : "⚠ 圆身跳压锁圈 (半径1.6格) · 快撤出红圈！")
                    : "圆身跳压追踪中 (虚线)...");

                if (stateTimer <= 0f)
                {
                    bossState = BossState.SlamAirborne;
                    stateTimer = 0.45f; // v1.5 line 411: 腾空 0.45 秒
                    currentAttackDealtPlayerDamage = false;
                }
                break;
            }

            case BossState.SlamAirborne:
            {
                stateTimer -= dt;
                float u = 1f - Mathf.Clamp01(stateTimer / 0.45f);
                float curX = Mathf.Lerp(transform.position.x, lockedSlamTargetX, Mathf.Clamp01(dt * 12f));
                SetBossGroundX(u >= 0.95f ? lockedSlamTargetX : curX);
                airborneOffsetY = Mathf.Sin(u * Mathf.PI) * 3.1f;
                if (visual != null) visual.transform.localPosition = new Vector3(0f, airborneOffsetY, 0f);
                SetBossSpriteFrame(u < 0.75f ? 3 : 4, false);
                UpdateMoveFxSprite(slamFxFrames, u, 8, 15, 2.6f);

                if (stateTimer <= 0f)
                {
                    airborneOffsetY = 0f;
                    if (visual != null) visual.transform.localPosition = Vector3.zero;
                    SetBossGroundX(lockedSlamTargetX);
                    CheckSlamGroundImpact();
                    HideAllWarningTelegraphs();

                    if (barrierBroken)
                    {
                        // v1.5 line 411: 护阵已经解除时，落地后可打 2.7 秒！
                        bossState = BossState.VulnerableFatigued;
                        stateTimer = 2.70f;
                        if (combatFX != null) combatFX.ShowVulnerableRecovery(2.70f);
                    }
                    else
                    {
                        // v1.5 line 411: 否则只停 0.5 秒
                        bossState = BossState.ShieldedShortPause;
                        stateTimer = 0.50f;
                    }
                }
                break;
            }

            case BossState.ShieldedShortPause:
                stateTimer -= dt;
                SetBossSpriteFrame(4, false);
                if (stateTimer <= 0f)
                {
                    bossState = BossState.GuardWait;
                    if (isPhase2)
                    {
                        // v1.5 line 158-159: 第二阶段跳压后给 6 秒聚怪时间，6 秒后重启哈气循环
                        stateTimer = 6.0f;
                        p2NeedsHissBeforeSlam = true;
                    }
                    else
                    {
                        stateTimer = 8.0f;
                    }
                }
                break;

            case BossState.VulnerableFatigued:
            {
                stateTimer -= dt;
                // Distinct fatigued low-crouch pose + animated Claw01..08 mark above Boss!
                SetBossSpriteFrame(4, true);
                SetHeaderText("★ 疲惫破绽开放！按 [J] 反击 (" + Mathf.Max(0f, stateTimer).ToString("0.0") + "s)");
                if (clawMarkRenderer != null)
                {
                    clawMarkRenderer.enabled = true;
                    if (clawFrames != null && clawFrames.Length > 0)
                    {
                        int cIdx = Mathf.FloorToInt(Time.time * 12f) % clawFrames.Length;
                        if (clawFrames[cIdx] != null) clawMarkRenderer.sprite = clawFrames[cIdx];
                    }
                }

                if (stateTimer <= 0f)
                {
                    EndVulnerabilityAndStartNextRound();
                }
                break;
            }

            case BossState.PhaseTransition:
            {
                // v1.5 line 119: 清除旧招式，转场 0.8 秒，双方停手并冻结战斗计时
                stateTimer -= dt;
                SetBossSpriteFrame(0, false);
                SetHeaderText("⚡ 第二阶段转场 (" + Mathf.Max(0f, stateTimer).ToString("0.0") + "s) · 换边交替试炼开启！");
                if (stateTimer <= 0f)
                {
                    isPhase2 = true;
                    barrierBroken = false;
                    activeSideSign = 1; // v1.5 line 158: 第二阶段先亮右侧，之后每次破绽结束换边！
                    consecutiveBarrelFailures = 0;
                    retainedPawMarks = 0;
                    replenishPending = false;
                    ApplyDomeLighting(new Color(0.96f, 0.28f, 0.68f, 0.90f));
                    ResetBothBarrelsAndSpawnMarkedAdds();

                    // Phase 2 opens with Hiss -> Jump Slam -> 6s gather!
                    p2NeedsHissBeforeSlam = false;
                    BeginBossHiss();
                }
                break;
            }
        }

        if (visual != null && !victoryLatched)
        {
            visual.flipX = facing > 0; // Portrait faces left by default
            visual.color = Time.time < flashUntil
                ? new Color(1f, 0.35f, 0.35f, 1f)
                : (bossState == BossState.VulnerableFatigued ? new Color(1f, 0.92f, 0.72f, 1f) : Color.white);
        }
    }

    private void EndVulnerabilityAndStartNextRound()
    {
        if (combatFX != null) combatFX.ClearAllTelegraphs();
        if (clawMarkRenderer != null) clawMarkRenderer.enabled = false;
        if (visual != null) visual.transform.localScale = Vector3.one;

        barrierBroken = false;
        consecutiveBarrelFailures = 0;
        retainedPawMarks = 0;
        replenishPending = false;

        if (isPhase2)
        {
            // v1.5 line 158 & 226: 每次破绽结束换边；先清上一轮判定再补两只带印小怪
            activeSideSign = -activeSideSign;
            ResetBothBarrelsAndSpawnMarkedAdds();
            p2NeedsHissBeforeSlam = false;
            BeginBossHiss();
        }
        else
        {
            activeSideSign = -1;
            ResetBothBarrelsAndSpawnMarkedAdds();
            bossState = BossState.GuardWait;
            stateTimer = 8.0f;
        }
    }

    private void CheckAddEarlyDeathAndReplenish(float dt)
    {
        if (barrierBroken || bossState == BossState.PhaseTransition || victoryLatched) return;

        if (!replenishPending && markedAdds != null)
        {
            int aliveAdds = 0;
            for (int i = 0; i < markedAdds.Length; i++)
            {
                if (markedAdds[i] != null && !markedAdds[i].IsDead) aliveAdds++;
            }
            int neededAdds = Mathf.Max(1, 2 - retainedPawMarks);
            HangingBarrelTrap activeBarrel = GetActiveBarrel();
            bool barrelGone = activeBarrel != null && activeBarrel.HasLanded;

            if (aliveAdds < neededAdds && !barrelGone)
            {
                // Add killed early by player melee/skill -> replenish after 2.0s!
                replenishPending = true;
                replenishTimer = 2.0f;
            }
        }

        if (replenishPending)
        {
            replenishTimer -= dt;
            if (replenishTimer <= 0f)
            {
                replenishPending = false;
                HangingBarrelTrap activeBarrel = GetActiveBarrel();
                if (activeBarrel != null && activeBarrel.HasTriggered)
                {
                    activeBarrel.ResetTrap();
                }
                SpawnOrRespawnMarkedAdds();
            }
        }
    }

    private void CheckSlamGroundImpact()
    {
        if (currentAttackDealtPlayerDamage || player == null) return;
        // v1.5 line 411: 半径 1.6 格
        float dx = Mathf.Abs(player.transform.position.x - lockedSlamTargetX);
        float dy = Mathf.Abs(player.transform.position.y - floorY);
        if (dx <= 1.60f && dy <= 1.35f)
        {
            currentAttackDealtPlayerDamage = true;
            TryHitPlayerAndPush(0.6f);
        }
    }

    private void TryHitPlayerAndPush(float pushGrids)
    {
        if (player == null) return;
        Level04PlayerHUDAndSkills hud = player.GetComponent<Level04PlayerHUDAndSkills>();
        if (hud != null && hud.TryAbsorbDamageWithShield()) return;
        PlayerTestHealth hp = player.GetComponent<PlayerTestHealth>();
        if (hp != null && hp.TryTakeDamage(transform.position))
        {
            Rigidbody2D prb = player.GetComponent<Rigidbody2D>();
            if (prb != null && pushGrids > 0.05f)
            {
                float dir = player.transform.position.x >= transform.position.x ? 1f : -1f;
                float nx = Mathf.Clamp(prb.position.x + dir * pushGrids, arenaMinX + 0.5f, arenaMaxX - 0.5f);
                prb.position = new Vector2(nx, prb.position.y);
            }
        }
    }

    private void SetBossSpriteFrame(int slamFrameIdx, bool fatiguedSquash)
    {
        if (visual == null) return;
        if (slamFrameIdx < 0 || jumpSlamFrames == null || jumpSlamFrames.Length == 0)
        {
            visual.sprite = idlePortrait;
        }
        else
        {
            int idx = Mathf.Clamp(slamFrameIdx, 0, jumpSlamFrames.Length - 1);
            if (jumpSlamFrames[idx] != null) visual.sprite = jumpSlamFrames[idx];
        }
        visual.transform.localScale = fatiguedSquash ? new Vector3(1.10f, 0.84f, 1f) : Vector3.one;
    }

    private void UpdateMoveFxSprite(Sprite[] pool, float progress01, int startFrame, int endFrame, float scale)
    {
        if (bossMoveFxRenderer == null || pool == null || pool.Length == 0) return;
        int f = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(startFrame, endFrame, Mathf.Clamp01(progress01))), 0, pool.Length - 1);
        if (pool[f] == null) return;
        bossMoveFxRenderer.gameObject.SetActive(true);
        bossMoveFxRenderer.sprite = pool[f];
        bossMoveFxRenderer.transform.position = new Vector3(transform.position.x, floorY + 0.75f + airborneOffsetY, 0f);
        bossMoveFxRenderer.transform.localScale = new Vector3(scale, scale, 1f);
    }

    private void RefreshStationVisuals()
    {
        if (leftActiveHalo != null)
        {
            bool on = !victoryLatched && activeSideSign < 0;
            leftActiveHalo.enabled = on;
            if (on) leftActiveHalo.color = new Color(0.28f, 0.96f, 1f, 0.35f + 0.20f * Mathf.Sin(Time.time * 5f));
        }
        if (rightActiveHalo != null)
        {
            bool on = !victoryLatched && activeSideSign > 0;
            rightActiveHalo.enabled = on;
            if (on) rightActiveHalo.color = new Color(1f, 0.42f, 0.82f, 0.35f + 0.20f * Mathf.Sin(Time.time * 5f));
        }
        if (barrierShieldRenderer != null)
        {
            bool showShield = !victoryLatched && !barrierBroken;
            barrierShieldRenderer.enabled = showShield;
            if (showShield)
            {
                barrierShieldRenderer.transform.position = new Vector3(transform.position.x, floorY + 0.78f + airborneOffsetY, 0f);
                Color c = isPhase2 ? new Color(1f, 0.38f, 0.78f, 0.42f) : new Color(0.28f, 0.92f, 1f, 0.42f);
                barrierShieldRenderer.color = c;
            }
        }
    }

    private void HideAllWarningTelegraphs()
    {
        if (hissRingWarning != null) hissRingWarning.gameObject.SetActive(false);
        if (slamShadowWarning != null) slamShadowWarning.gameObject.SetActive(false);
        if (bossMoveFxRenderer != null) bossMoveFxRenderer.gameObject.SetActive(false);
        if (clawMarkRenderer != null) clawMarkRenderer.enabled = false;
        if (combatFX != null) combatFX.ClearAllTelegraphs();
    }

    private void SetHeaderText(string msg)
    {
        if (bossOverheadStatus != null) bossOverheadStatus.text = msg;
    }

    private void ApplyDomeLighting(Color c)
    {
        if (domeNeonStrips == null) return;
        foreach (SpriteRenderer sr in domeNeonStrips)
        {
            if (sr != null) sr.color = c;
        }
    }

    public override void ReceiveGraze(float damage)
    {
        if (IsVulnerableNow) base.ReceiveGraze(damage);
    }

    public override void ReceiveHit(int comboStep, int hitDamage = 1)
    {
        if (victoryLatched || remainingHits <= 0) return;

        // v1.5: Only takes damage during VulnerableFatigued after barrier is broken by dual-add barrel!
        if (bossState != BossState.VulnerableFatigued)
        {
            if (bossOverheadStatus != null)
                bossOverheadStatus.text = "🛡 护阵未破！先摇铃把两只小怪聚到桶下双杀破防";
            return;
        }

        int dmg = Mathf.Max(1, hitDamage);
        if (player != null)
        {
            Level04PlayerHUDAndSkills hud = player.GetComponent<Level04PlayerHUDAndSkills>();
            if (hud != null) dmg += hud.RegisterPlayerMeleeHitAndCheckBonus(comboStep);
        }

        // v1.5 line 119: 前四位首领到阶段阈值(11下)即停止受伤，多出的伤害不带到下一段！
        int floorCap = isPhase2 ? 0 : 11;
        remainingHits = Mathf.Max(floorCap, remainingHits - dmg);
        flashUntil = Time.time + 0.14f;

        if (!isPhase2 && remainingHits <= 11)
        {
            // Enter 0.8s Phase Transition!
            pendingHalfGraze = false;
            remainingHits = 11;
            HideAllWarningTelegraphs();
            DespawnMarkedAdds();
            if (visual != null) visual.transform.localScale = Vector3.one;
            bossState = BossState.PhaseTransition;
            stateTimer = 0.80f;
            return;
        }

        if (isPhase2 && remainingHits <= 0)
        {
            EnterVictoryRewardPhase();
        }
    }

    public void ReceiveSkillDamageInVulnerability(int hits)
    {
        if (bossState != BossState.VulnerableFatigued) return;
        ReceiveHit(1, hits);
    }

    private void EnterVictoryRewardPhase()
    {
        remainingHits = 0;
        victoryLatched = true;
        barrierBroken = true;
        bossState = BossState.AwakenedVictory;
        HideAllWarningTelegraphs();
        DespawnMarkedAdds();

        SetBossGroundX(2.8f);
        if (visual != null)
        {
            visual.enabled = true;
            visual.sprite = idlePortrait;
            visual.color = Color.white;
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale = Vector3.one;
        }
        // Disable boss combat hurtbox so player can walk freely to pick up token/P08 and press E to talk
        if (colliders != null)
        {
            for (int i = 0; i < colliders.Length; i++)
                if (colliders[i] != null) colliders[i].enabled = false;
        }

        ApplyDomeLighting(new Color(0.28f, 1f, 0.72f, 0.92f));

        // Drop S04 Skill Token & P08 Full Catnip Bundle in the reward area with generous spacing!
        if (skillTokenPickupObject != null)
        {
            skillTokenPickupObject.transform.position = new Vector3(-1.8f, floorY + 0.72f, 0f);
            skillTokenPickupObject.SetActive(true);
        }
        if (catnipP08PickupObject != null)
        {
            catnipP08PickupObject.transform.position = new Vector3(-5.0f, floorY + 0.62f, 0f);
            catnipP08PickupObject.SetActive(true);
        }

        if (player != null)
        {
            Level04PlayerHUDAndSkills hud = player.GetComponent<Level04PlayerHUDAndSkills>();
            if (hud != null)
            {
                hud.TriggerScreenWhiteFlash(0.22f, "圆头猫试炼通过！先触碰拾取「圆头哈气」信物与大束猫薄荷，再靠近圆头猫按 [E] 对话！");
            }
        }
    }

    private void UpdateVictoryVisuals()
    {
        if (wormholeExitVisual != null)
        {
            wormholeExitVisual.SetActive(Level04SessionState.SharedWormholeOpened);
        }
        if (bossOverheadStatus != null)
        {
            if (Level04SessionState.EntrustEndingFinalized)
            {
                bossOverheadStatus.text = "圆头猫：“放心交给我吧，这座城和八枚碎片都会平安。”";
            }
            else if (Level04SessionState.SharedWormholeOpened)
            {
                bossOverheadStatus.text = "圆头猫：“虫洞已为你稳住，去右侧按 [E] 前往失落喵星吧！”";
            }
            else
            {
                bossOverheadStatus.text = "圆头猫：“我守了这么久，真能把它交给你吗？” [按 E 对话]";
            }
            bossOverheadStatus.color = new Color(0.55f, 1f, 0.85f, 1f);
        }
    }

    public override void Push(int direction, float speed, float upSpeed, PlayerExtraActions source)
    {
        // v1.5 line 114 & 473: Boss 免推、免晕、免地形秒杀
    }

    public override void DefeatByEnvironment()
    {
        // Immune
    }
}
}
