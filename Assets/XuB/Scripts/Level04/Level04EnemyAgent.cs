using UnityEngine;

namespace CatAdventure.XuB
{
public enum Level04EnemyType
{
    E16_HoodieMelee,
    E17_HeadphoneRanged,
    E18_AlleyCoatHybrid,
    E19_SignboardShield,
    E20_NeonPatrolElite
}

/// <summary>
/// Formal Level 3 & Level 4 enemy AI aligned with v1.5 (Pages 3-5, 24-26, 30):
/// - Exact v1.5 Level 4 durability: E16=4, E17=4, E18=5, E19=5, E20=9 (tracked internally in half-hit units so 5-HP enemies take 2.5 damage per trap hit!).
/// - Shield Cat (E19/E14): blocks melee from front & side/back while raised; vulnerable during 1.80s 垂盾 recovery or environment traps/barrels/pits!
/// - Supports B04 Arena summoned marked adds (isArenaSummon + hasBarrelMark -> 0 coins, 0 energy, 0 quota per v1.5 line 120).
/// - Supports v1.5 Key 4 圆头哈气 interaction matrix (2 dmg + 4.5U push on normal/lowered-shield; 0 dmg + 1.5U push on raised-shield/windup; 0/0 during shield dash; 2 dmg + 0.8U safe push on elite).
/// </summary>
public class Level04EnemyAgent : CombatTestDummy
{
    [Header("Enemy Archetype & Identity")]
    public Level04EnemyType archetype = Level04EnemyType.E16_HoodieMelee;
    public int workshopId;
    public string displayName = "连帽街头猫";
    public string roomId = "R1";
    public bool isEliteFenced = false;
    public bool isArenaSummon = false;
    public bool hasBarrelMark = false;

    [Header("Platform Bounds")]
    public float platformFloorY = 0f;
    public float platformMinX = -5f;
    public float platformMaxX = 5f;
    public float customPatrolMaxX = 0f;
    public float edgeStopMargin = 0.50f;

    [Header("Shield Cat Charge Target")]
    public bool useFixedChargeEndpoint = false;
    public float fixedChargeStopXRight = 0f;
    public float fixedChargeStopXLeft = 0f;

    [Header("Movement & Combat Parameters")]
    public float patrolSpeed = 1.8f;
    public float chaseSpeed = 3.0f;
    public float meleeEngageDistance = 1.35f;
    public float rangedEngageDistance = 6.5f;
    public float attackCooldown = 1.1f;
    public LayerMask groundMask = 1 << 6;

    [Header("Universal AI & FX Components")]
    public EnemyPerceptionSensor perception;
    public CombatTelegraphAndStunFX combatFX;

    private enum AIState
    {
        Patrol,
        LuredMoving,
        LuredDwelling,
        AttackWindup,
        AttackActive,
        AttackRecovery,
        ShieldCharge,
        Stunned
    }

    [SerializeField] private AIState state = AIState.Patrol;
    private int facing = -1;
    private int patrolDir = 1;
    private float stateTimer;
    private float currentWindupDuration = 0.7f;
    private float nextAttackTime;
    private float luredTargetX;
    private float luredDwellDuration;
    private float pushedFreefallTimer;
    private const float KickDuration = 0.20f;
    private float kickTimeLeft, kickTargetX, kickSpeed;
    private bool changedDeck;
    private float spawnFloor, spawnMin, spawnMax, spawnPatrol;
    private readonly ContactPoint2D[] groundContacts = new ContactPoint2D[8];
    private bool pushedInSuperForm;
    // R3 hazards run from scene load. Don't let them clear unopened encounters
    // while the player is still in the first rooms.
    private bool encounterStarted;
    public bool CanTakeRouteHazard => roomId != "R3" || encounterStarted
        || (perception != null && perception.HasAggro) || Time.time < environmentCreditUntil;
    private bool chargeDealtDamage;
    private float currentChargeGoalX;
    private bool usingSecondaryClip;
    private float alertPopBadgeTimer;
    private float lostPopBadgeTimer;

    // Half-hit durability tracking (1 full J = 2 half-hits; 50% trap hit = -hitsToDefeat half-hits!)
    private int maxHalfHits = 8;
    private int remainingHalfHits = 8;
    private int meleeHitEnergyGranted = 0;

    private Sprite portraitSprite;
    private Sprite[] primaryFrames;
    private Sprite[] secondaryFrames;
    private Sprite projectileSprite;
    private Sprite[] barrelMarkFrames;
    private HajimiPlayerController targetPlayer;

    private TextMesh statusLabel;
    private Transform hpBarFill;
    private SpriteRenderer barrelMarkRenderer;
    private GameObject overheadRoot;

    public float PlatformFloorY { get { return platformFloorY; } }
    public int FacingDirection { get { return facing; } }
    public float RemainingHitsExact { get { return remainingHalfHits * 0.5f; } }

    public bool IsShieldArchetype
    {
        get { return archetype == Level04EnemyType.E19_SignboardShield || workshopId == 14; }
    }

    public bool IsShieldRaised
    {
        get
        {
            if (!IsShieldArchetype) return false;
            return state != AIState.AttackRecovery && state != AIState.Stunned;
        }
    }

    public bool IsShieldDashing
    {
        get { return IsShieldArchetype && state == AIState.ShieldCharge; }
    }

    public bool IsInWindup
    {
        get { return state == AIState.AttackWindup; }
    }

    public override bool IsDead
    {
        get { return initialized && remainingHalfHits <= 0; }
    }

    protected override void Awake()
    {
        // Keep the source enemy collision rule local to this actor.
        foreach (var hitbox in GetComponentsInChildren<Collider2D>(true))
            if (hitbox.gameObject.layer == 7) hitbox.excludeLayers |= (1 << 7);
        ConfigureArchetypeAssetsAndStats();
        maxHalfHits = Mathf.Max(2, hitsToDefeat * 2);
        remainingHalfHits = maxHalfHits;
        spawnFloor = platformFloorY;
        spawnMin = platformMinX;
        spawnMax = platformMaxX;
        spawnPatrol = customPatrolMaxX;
        base.Awake();
        remainingHalfHits = maxHalfHits;
        remainingHits = hitsToDefeat;
        EnsureUniversalComponents();
        CreateOverheadIndicator();
    }

    private void EnsureUniversalComponents()
    {
        if (perception == null) perception = GetComponent<EnemyPerceptionSensor>();
        if (perception == null) perception = gameObject.AddComponent<EnemyPerceptionSensor>();

        bool isRanged = archetype == Level04EnemyType.E17_HeadphoneRanged || archetype == Level04EnemyType.E20_NeonPatrolElite;
        bool isHybrid = archetype == Level04EnemyType.E18_AlleyCoatHybrid;
        bool isElite = archetype == Level04EnemyType.E20_NeonPatrolElite || workshopId == 15;

        perception.viewHalfAngleDeg = 28f;
        perception.closeBackSenseRadius = 0.55f;
        perception.turnPauseSeconds = 0.50f;
        perception.obstacleMask = groundMask;

        if (workshopId > 0)
        {
            perception.ConfigureV15(workshopId == 14 ? 5f : (workshopId == 12 || workshopId == 13 ? 8f : 6f), workshopId == 15);
            rangedEngageDistance = 8f;
            meleeEngageDistance = 1.4f;
        }
        else
        {
            // Keep compact readable vision cone while aligning elite 1.2x multiplier & 2.0s lose-sight
            float baseFov = isRanged ? 4.8f : (isHybrid ? 4.2f : (IsShieldArchetype ? 3.8f : 3.4f));
            perception.viewRadius = baseFov * (isElite ? 1.2f : 1.0f);
            perception.leashRadius = perception.viewRadius + 2.2f;
            perception.alertNoticeSeconds = isElite ? 0.15f : 0.30f;
            perception.loseSightSeconds = 2.0f;
            perception.unreachableGiveUpSeconds = 1.25f;
            rangedEngageDistance = 7.5f;
            meleeEngageDistance = 1.38f;
        }

        // The common sensor still detects targets. Never draw its debug mesh in these levels.
        perception.showVisionCone = false;
        perception.EnsureVisionConeObjects();
        perception.RebuildVisionConeMesh(facing, false);

        if (combatFX == null) combatFX = GetComponent<CombatTelegraphAndStunFX>();
        if (combatFX == null) combatFX = gameObject.AddComponent<CombatTelegraphAndStunFX>();
        combatFX.targetSpriteRenderer = visual;
        combatFX.spriteVisualTransform = visual != null ? visual.transform : transform;
        combatFX.EnsureFXObjects();
    }

    private void ConfigureArchetypeAssetsAndStats()
    {
        switch (archetype)
        {
            case Level04EnemyType.E16_HoodieMelee:
                displayName = "连帽街头猫";
                hitsToDefeat = 4; // v1.5 Page 24: E16 满耐久 4, 中陷阱后 2
                portraitSprite = Level04ArtLibrary.LoadSprite("04_霓虹喵城/01_敌人/E16_连帽街头猫/基础形象");
                primaryFrames = Level04ArtLibrary.LoadSequentialFrames(
                    "04_霓虹喵城/01_敌人/E16_连帽街头猫/近战_街头勾拳/逐帧",
                    new[] { "01_戒备", "02_沉肩", "03_起身", "04_勾拳命中", "05_回防" });
                break;

            case Level04EnemyType.E17_HeadphoneRanged:
                displayName = "霓虹耳机猫";
                hitsToDefeat = 4; // v1.5 Page 24: E17 满耐久 4, 中陷阱后 2
                portraitSprite = Level04ArtLibrary.LoadSprite("04_霓虹喵城/01_敌人/E17_霓虹耳机猫/基础形象");
                primaryFrames = Level04ArtLibrary.LoadSequentialFrames(
                    "04_霓虹喵城/01_敌人/E17_霓虹耳机猫/远程_耳机音浪/逐帧",
                    new[] { "01_侧耳", "02_吸气", "03_鼓腮", "04_声波释放", "05_换气" });
                projectileSprite = Level04ArtLibrary.LoadSprite("04_霓虹喵城/01_敌人/E17_霓虹耳机猫/远程_耳机音浪/弹体_音浪");
                break;

            case Level04EnemyType.E18_AlleyCoatHybrid:
                displayName = "长衣巷影猫";
                hitsToDefeat = 5; // v1.5 Page 24: E18 满耐久 5, 中陷阱后 2.5 -> 3下
                portraitSprite = Level04ArtLibrary.LoadSprite("04_霓虹喵城/01_敌人/E18_长衣巷影猫/基础形象");
                primaryFrames = Level04ArtLibrary.LoadSequentialFrames(
                    "04_霓虹喵城/01_敌人/E18_长衣巷影猫/近战_巷影探爪/逐帧",
                    new[] { "01_戒备", "02_藏爪", "03_掀衣", "04_探爪命中", "05_收爪" });
                secondaryFrames = Level04ArtLibrary.LoadSequentialFrames(
                    "04_霓虹喵城/01_敌人/E18_长衣巷影猫/远程_霓虹飞牌/逐帧",
                    new[] { "01_手探衣内", "02_抽牌", "03_引腕", "04_飞牌脱手", "05_收手" });
                projectileSprite = Level04ArtLibrary.LoadSprite("04_霓虹喵城/01_敌人/E18_长衣巷影猫/远程_霓虹飞牌/弹体_霓虹纸牌");
                break;

            case Level04EnemyType.E19_SignboardShield:
                displayName = "招牌盾猫";
                hitsToDefeat = 5; // v1.5 Page 24: E19 满耐久 5, 中陷阱后 2.5 -> 3下
                portraitSprite = Level04ArtLibrary.LoadSprite("04_霓虹喵城/01_敌人/E19_招牌盾猫/基础形象");
                primaryFrames = Level04ArtLibrary.LoadSequentialFrames(
                    "04_霓虹喵城/01_敌人/E19_招牌盾猫/冲刺_招牌冲刺/逐帧",
                    new[] { "01_举盾格挡", "02_压低蓄力", "03_举盾起跑", "04_持续冲刺", "05_停步垂盾" });
                break;

            case Level04EnemyType.E20_NeonPatrolElite:
                displayName = "霓虹巡夜猫(精英)";
                hitsToDefeat = 9; // v1.5 Page 24: E20 满耐久 9
                attackCooldown = 0.72f; // 0.95 * 0.75 recovery
                isEliteFenced = true;
                portraitSprite = Level04ArtLibrary.LoadSprite("04_霓虹喵城/01_敌人/E20_霓虹巡夜猫/基础形象");
                primaryFrames = Level04ArtLibrary.LoadSequentialFrames(
                    "04_霓虹喵城/01_敌人/E20_霓虹巡夜猫/远程_耳机音浪/逐帧",
                    new[] { "01_侧耳", "02_吸气", "03_鼓腮", "04_声波释放", "05_换气" });
                projectileSprite = Level04ArtLibrary.LoadSprite("04_霓虹喵城/01_敌人/E20_霓虹巡夜猫/远程_耳机音浪/弹体_音浪");
                break;
        }

        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
        if (workshopId > 0)
        {
            string key = "E" + workshopId;
            displayName = new[] { "铆钉工帽猫", "发条瘦猫", "背罐灰猫", "铁皮盾猫", "重罐监工猫" }[workshopId - 11];
            portraitSprite = WorkshopArt.Get(key);
            primaryFrames = WorkshopArt.Frames(key + "A");
            if (workshopId == 13) secondaryFrames = WorkshopArt.Frames(key + "B");
            if (workshopId == 12 || workshopId == 13) projectileSprite = WorkshopArt.Get(key + "Shot");
            if (workshopId == 15) isEliteFenced = true;
            chaseSpeed = 3f;
            hitsToDefeat = new[] { 4, 3, 4, 4, 8 }[workshopId - 11];
        }

        barrelMarkFrames = NeonGlassArt.Frames("Mark", 8);
        if (visual != null && portraitSprite != null) visual.sprite = portraitSprite;
    }

    private void CreateOverheadIndicator()
    {
        if (overheadRoot != null) return;
        Transform old = transform.Find("OverheadUI");
        if (old != null) DestroyImmediate(old.gameObject);

        overheadRoot = new GameObject("OverheadUI");
        overheadRoot.transform.SetParent(transform, false);
        overheadRoot.transform.localPosition = new Vector3(0f, 1.18f, 0f);

        GameObject bg = new GameObject("HPBg");
        bg.transform.SetParent(overheadRoot.transform, false);
        SpriteRenderer bgSr = bg.AddComponent<SpriteRenderer>();
        bgSr.sprite = Level04ArtLibrary.GetWhiteSquare();
        bgSr.color = new Color(0.08f, 0.08f, 0.12f, 0.85f);
        bgSr.sortingOrder = 45;
        bg.transform.localScale = new Vector3(0.86f, 0.11f, 1f);

        GameObject fill = new GameObject("HPFill");
        fill.transform.SetParent(overheadRoot.transform, false);
        SpriteRenderer fillSr = fill.AddComponent<SpriteRenderer>();
        fillSr.sprite = Level04ArtLibrary.GetWhiteSquare();
        fillSr.color = isEliteFenced
            ? new Color(1f, 0.82f, 0.22f, 0.95f)
            : new Color(0.98f, 0.32f, 0.42f, 0.95f);
        fillSr.sortingOrder = 46;
        hpBarFill = fill.transform;

        GameObject markObj = new GameObject("BarrelMarkIcon");
        markObj.transform.SetParent(overheadRoot.transform, false);
        markObj.transform.localPosition = new Vector3(0f, 0.56f, 0f);
        markObj.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
        barrelMarkRenderer = markObj.AddComponent<SpriteRenderer>();
        barrelMarkRenderer.sortingOrder = 49;
        barrelMarkRenderer.enabled = hasBarrelMark;

        GameObject txtObj = new GameObject("StatusText");
        txtObj.transform.SetParent(overheadRoot.transform, false);
        txtObj.transform.localPosition = new Vector3(0f, 0.24f, 0f);
        txtObj.transform.localScale = new Vector3(0.085f, 0.085f, 1f);
        statusLabel = txtObj.AddComponent<TextMesh>();
        statusLabel.font = Level04ArtLibrary.GetUIFont();
        statusLabel.fontSize = 26;
        statusLabel.anchor = TextAnchor.MiddleCenter;
        statusLabel.alignment = TextAlignment.Center;
        statusLabel.color = new Color(1f, 0.94f, 0.65f, 1f);
        MeshRenderer mr = txtObj.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sortingOrder = 48;
            if (statusLabel.font != null && statusLabel.font.material != null)
                mr.sharedMaterial = statusLabel.font.material;
        }
        UpdateOverheadUI();
    }

    private void SyncRemainingHitsFromHalfUnits()
    {
        remainingHits = Mathf.CeilToInt(Mathf.Max(0, remainingHalfHits) * 0.5f);
    }

    public void UpdateOverheadUI()
    {
        if (overheadRoot == null) return;
        overheadRoot.SetActive(!IsDead);
        if (IsDead) return;

        float ratio = Mathf.Clamp01((float)remainingHalfHits / Mathf.Max(1, maxHalfHits));
        if (hpBarFill != null)
        {
            hpBarFill.localScale = new Vector3(0.82f * ratio, 0.075f, 1f);
            hpBarFill.localPosition = new Vector3(-0.41f * (1f - ratio), 0f, 0f);
        }

        if (barrelMarkRenderer != null)
        {
            barrelMarkRenderer.enabled = hasBarrelMark;
            if (hasBarrelMark && barrelMarkFrames != null && barrelMarkFrames.Length > 0)
            {
                int mIdx = Mathf.FloorToInt(Time.time * 10f) % barrelMarkFrames.Length;
                if (barrelMarkFrames[mIdx] != null) barrelMarkRenderer.sprite = barrelMarkFrames[mIdx];
            }
        }

        if (statusLabel == null) return;

        if (state == AIState.LuredMoving || state == AIState.LuredDwelling)
        {
            statusLabel.text = hasBarrelMark ? "♪ 带印聚拢" : "♪ 听铃驻留";
            statusLabel.color = new Color(0.45f, 0.98f, 1f, 1f);
        }
        else if (state == AIState.AttackWindup)
        {
            statusLabel.text = "⚠ 蓄力前摇!";
            statusLabel.color = new Color(1f, 0.36f, 0.28f, 1f);
        }
        else if (IsShieldArchetype && state == AIState.AttackRecovery)
        {
            statusLabel.text = "★ 垂盾可击 (1.8s)";
            statusLabel.color = new Color(1f, 0.90f, 0.28f, 1f);
        }
        else if (IsShieldArchetype && state == AIState.ShieldCharge)
        {
            statusLabel.text = "⚡ 举盾冲刺";
            statusLabel.color = new Color(1f, 0.65f, 0.22f, 1f);
        }
        else if (perception != null && (perception.IsAlerting || alertPopBadgeTimer > 0f))
        {
            statusLabel.text = "! 发现目标";
            statusLabel.color = new Color(1f, 0.32f, 0.26f, 1f);
        }
        else if (perception != null && (perception.IsSearchingLost || lostPopBadgeTimer > 0f))
        {
            statusLabel.text = perception.LostDueToUnreachable ? "? 够不着·回巡逻" : "? 跟丢·回巡逻";
            statusLabel.color = new Color(1f, 0.86f, 0.32f, 1f);
        }
        else if (perception != null && perception.IsTurningPaused)
        {
            statusLabel.text = "… 转身停顿";
            statusLabel.color = new Color(0.72f, 0.92f, 1f, 0.95f);
        }
        else if (isEliteFenced)
        {
            statusLabel.text = "◆ 精英守卫 (" + RemainingHitsExact.ToString("0.#") + "下)";
            statusLabel.color = new Color(1f, 0.85f, 0.32f, 1f);
        }
        else if (IsShieldRaised)
        {
            statusLabel.text = "🛡 举盾 (" + RemainingHitsExact.ToString("0.#") + "下)";
            statusLabel.color = new Color(0.78f, 0.90f, 1f, 0.92f);
        }
        else if ((remainingHalfHits % 2) == 1)
        {
            statusLabel.text = "剩 " + RemainingHitsExact.ToString("0.0") + " 下";
            statusLabel.color = new Color(1f, 0.82f, 0.45f, 0.95f);
        }
        else
        {
            statusLabel.text = hasBarrelMark ? "◎ 带印小怪" : "";
            statusLabel.color = new Color(1f, 0.88f, 0.42f, 0.95f);
        }
    }

    public bool IsTargetReachableOrHittable(Transform target)
    {
        if (target == null) return false;
        Vector2 targetCenter = EnemyPerceptionSensor.GetTargetCenter(target);
        float targetX = targetCenter.x;
        float dy = Mathf.Abs(targetCenter.y - (transform.position.y + 0.48f));

        switch (archetype)
        {
            case Level04EnemyType.E16_HoodieMelee:
            case Level04EnemyType.E19_SignboardShield:
                return dy <= 0.95f
                    && targetX >= (platformMinX + edgeStopMargin - meleeEngageDistance)
                    && targetX <= (platformMaxX - edgeStopMargin + meleeEngageDistance);

            case Level04EnemyType.E17_HeadphoneRanged:
            case Level04EnemyType.E20_NeonPatrolElite:
                return dy <= 1.55f
                    && targetX >= (platformMinX - rangedEngageDistance)
                    && targetX <= (platformMaxX + rangedEngageDistance)
                    && CanProjectileHitTargetFrom(transform.position.x, target);

            case Level04EnemyType.E18_AlleyCoatHybrid:
                bool canReachMelee = dy <= 0.95f
                    && targetX >= (platformMinX + edgeStopMargin - meleeEngageDistance)
                    && targetX <= (platformMaxX - edgeStopMargin + meleeEngageDistance);
                bool canReachRanged = dy <= 1.55f && CanProjectileHitTargetFrom(transform.position.x, target);
                return canReachMelee || canReachRanged;
        }
        return false;
    }

    public bool CanMeleeStrikeConnectNow(Transform target)
    {
        if (target == null) return false;
        Vector2 targetCenter = EnemyPerceptionSensor.GetTargetCenter(target);
        Vector2 myHitOrigin = (Vector2)transform.position + new Vector2(0f, 0.46f);
        float dx = Mathf.Abs(targetCenter.x - myHitOrigin.x);
        float dy = Mathf.Abs(targetCenter.y - myHitOrigin.y);
        float reach = archetype == Level04EnemyType.E18_AlleyCoatHybrid ? 1.6f : meleeEngageDistance;
        if (dx > reach || dy > 0.95f) return false;
        return perception == null || perception.HasUnblockedLineOfSight(myHitOrigin, targetCenter);
    }

    public bool CanProjectileHitTargetNow(Transform target)
    {
        if (target == null) return false;
        return CanProjectileHitTargetFrom(transform.position.x, target);
    }

    private bool CanProjectileHitTargetFrom(float shooterX, Transform target)
    {
        Vector2 targetCenter = EnemyPerceptionSensor.GetTargetCenter(target);
        int dir = targetCenter.x >= shooterX ? 1 : -1;
        Vector2 muzzle = new Vector2(shooterX + dir * 0.52f, transform.position.y + 0.52f);
        Vector2 diff = targetCenter - muzzle;
        float dist = diff.magnitude;
        if (dist > rangedEngageDistance || Mathf.Abs(diff.y) > 1.45f) return false;
        if (dist > 0.25f)
        {
            float angle = Vector2.Angle(new Vector2(dir, 0f), diff);
            if (angle > 24f) return false;
        }
        return perception == null || perception.HasUnblockedLineOfSight(muzzle, targetCenter);
    }

    public bool CanShieldChargeConnectNow(Transform target)
    {
        if (target == null) return false;
        Vector2 targetCenter = EnemyPerceptionSensor.GetTargetCenter(target);
        float dx = Mathf.Abs(targetCenter.x - transform.position.x);
        float dy = Mathf.Abs(targetCenter.y - (transform.position.y + 0.46f));
        if (dx > 5.0f || dy > 0.95f) return false;
        return perception == null || perception.HasUnblockedLineOfSight((Vector2)transform.position + new Vector2(0f, 0.46f), targetCenter);
    }

    public bool CanReachXOnPlatform(float x)
    {
        return x >= platformMinX + 0.20f && x <= platformMaxX - 0.20f;
    }

    public void LureToPoint(float targetX, float dwellDuration)
    {
        if (IsDead || isEliteFenced) return;
        if (combatFX != null) combatFX.ClearAllTelegraphs();
        if (perception != null) perception.ForceResetToPatrol();
        encounterStarted = true;
        luredTargetX = Mathf.Clamp(targetX, platformMinX + edgeStopMargin, platformMaxX - edgeStopMargin);
        luredDwellDuration = dwellDuration;
        state = AIState.LuredMoving;
        stateTimer = dwellDuration + 4.5f;
        UpdateOverheadUI();
    }

    protected override void Update()
    {
        if (IsDead) return;
        if (transform.position.y < fallBelowY)
        {
            DefeatByEnvironment();
            return;
        }

        if (targetPlayer == null) targetPlayer = FindObjectOfType<HajimiPlayerController>();
        EnsureUniversalComponents();

        if (!encounterStarted && targetPlayer != null)
        {
            float x = targetPlayer.transform.position.x;
            encounterStarted = x >= spawnMin - 9f && x <= spawnMax + 9f;
        }
        pushedFreefallTimer = Mathf.Max(0f, pushedFreefallTimer - Time.deltaTime);
        alertPopBadgeTimer = Mathf.Max(0f, alertPopBadgeTimer - Time.deltaTime);
        lostPopBadgeTimer = Mathf.Max(0f, lostPopBadgeTimer - Time.deltaTime);

        bool luredMode = (state == AIState.LuredMoving || state == AIState.LuredDwelling);
        Transform pTrans = targetPlayer != null ? targetPlayer.transform : null;
        bool reachableOrHittable = IsTargetReachableOrHittable(pTrans);

        bool justAlerted, justLost;
        perception.TickPerception(pTrans, facing, Time.deltaTime, luredMode, reachableOrHittable, out justAlerted, out justLost);
        if (justAlerted) alertPopBadgeTimer = 0.55f;
        if (justLost) lostPopBadgeTimer = 0.75f;

        TickStateMachine();

        if (visual != null)
        {
            visual.flipX = facing < 0;
            if (Time.time < flashUntil)
                visual.color = new Color(1f, 0.38f, 0.38f, 1f);
            else if (state == AIState.AttackWindup)
                visual.color = Mathf.FloorToInt(Time.time * 16f) % 2 == 0 ? new Color(1f, 0.72f, 0.65f, 1f) : originalColor;
            else
                visual.color = originalColor;
        }

        UpdateOverheadUI();
    }

    // Switch patrol and lure bounds only on real ground contact. An airborne
    // enemy must never steer back toward the ledge it just left.
    private void UpdateLandingBounds()
    {
        if (isEliteFenced || body.position.y >= platformFloorY - 0.25f) return;
        int count = body.GetContacts(groundContacts);
        for (int i = 0; i < count; ++i)
        {
            ContactPoint2D hit = groundContacts[i];
            Collider2D floor = hit.collider;
            if (hit.normal.y < 0.7f || !floor || floor.isTrigger ||
                (groundMask.value & (1 << floor.gameObject.layer)) == 0) continue;
            Bounds bounds = floor.bounds;
            changedDeck = true;
            platformFloorY = hit.point.y;
            platformMinX = bounds.min.x;
            platformMaxX = bounds.max.x;
            customPatrolMaxX = platformMinX;
            if (state == AIState.LuredMoving || state == AIState.LuredDwelling)
                state = AIState.Patrol;
            return;
        }
    }

    protected override void FixedUpdate()
    {
        if (body == null || IsDead) return;

        UpdateLandingBounds();
        if (kickTimeLeft > 0f)
        {
            float dt = Time.fixedDeltaTime;
            float step = Mathf.Min(kickTimeLeft, dt);
            float vx = Mathf.Clamp((kickTargetX - body.position.x) / dt,
                -kickSpeed * step / dt, kickSpeed * step / dt);
            body.velocity = new Vector2(vx, body.velocity.y);
            kickTimeLeft = Mathf.Max(0f, kickTimeLeft - dt - 0.000001f);
            return;
        }
        if (pushedFreefallTimer > 0f)
        {
            if (isEliteFenced)
            {
                float clampedX = Mathf.Clamp(body.position.x, platformMinX + 0.35f, platformMaxX - 0.35f);
                if (Mathf.Abs(clampedX - body.position.x) > 0.001f)
                {
                    body.position = new Vector2(clampedX, body.position.y);
                    body.velocity = new Vector2(0f, body.velocity.y);
                }
            }
            body.velocity = new Vector2(Mathf.MoveTowards(body.velocity.x, 0f, pushSlowdown * 0.55f * Time.fixedDeltaTime), body.velocity.y);
            return;
        }

        if (body.position.y < platformFloorY - 0.25f)
        {
            body.velocity = new Vector2(0f, body.velocity.y);
            return;
        }
        float desiredVx = ComputeAIHorizontalSpeed(Time.fixedDeltaTime);
        float minSafeX = platformMinX + edgeStopMargin;
        float maxSafeX = platformMaxX - edgeStopMargin;

        if (body.position.x <= minSafeX && desiredVx < 0f) desiredVx = 0f;
        if (body.position.x >= maxSafeX && desiredVx > 0f) desiredVx = 0f;

        body.velocity = new Vector2(desiredVx, body.velocity.y);
    }

    private float ComputeAIHorizontalSpeed(float dt)
    {
        switch (state)
        {
            case AIState.LuredMoving:
            {
                float dx = luredTargetX - transform.position.x;
                if (Mathf.Abs(dx) <= 0.12f) return 0f;
                facing = dx > 0f ? 1 : -1;
                return Mathf.Sign(dx) * 3.0f; // v1.5 line 207: 敌人以 3 格/秒寻路
            }
            case AIState.LuredDwelling:
            case AIState.AttackWindup:
            case AIState.AttackRecovery:
            case AIState.Stunned:
                return 0f;

            case AIState.ShieldCharge:
            {
                float dx = currentChargeGoalX - transform.position.x;
                if (Mathf.Abs(dx) <= 0.15f) return 0f;
                return facing * 10.0f; // v1.5 line 478: 冲 4 格用时 0.40s -> 10 格/秒
            }
            case AIState.AttackActive:
                if (archetype == Level04EnemyType.E16_HoodieMelee || (archetype == Level04EnemyType.E18_AlleyCoatHybrid && !usingSecondaryClip))
                    return facing * 1.15f;
                return 0f;

            case AIState.Patrol:
            default:
            {
                if (perception != null && (perception.IsAlerting || perception.IsSearchingLost))
                {
                    if (perception.IsAlerting && targetPlayer != null)
                        facing = targetPlayer.transform.position.x >= transform.position.x ? 1 : -1;
                    return 0f;
                }

                if (perception != null && perception.HasAggro && targetPlayer != null)
                {
                    float dx = targetPlayer.transform.position.x - transform.position.x;
                    facing = dx >= 0f ? 1 : -1;

                    if (archetype == Level04EnemyType.E17_HeadphoneRanged || archetype == Level04EnemyType.E20_NeonPatrolElite)
                    {
                        if (!CanProjectileHitTargetNow(targetPlayer.transform) && Mathf.Abs(dx) > rangedEngageDistance * 0.85f)
                            return facing * chaseSpeed * 0.85f;
                        return 0f;
                    }

                    if (IsShieldArchetype)
                    {
                        if (!CanShieldChargeConnectNow(targetPlayer.transform) && Mathf.Abs(dx) > 4.2f)
                            return facing * chaseSpeed * 0.85f;
                        return 0f;
                    }

                    if (Mathf.Abs(dx) > meleeEngageDistance * 0.88f)
                        return facing * chaseSpeed;
                    return 0f;
                }

                float minSafeX = platformMinX + edgeStopMargin;
                float maxSafeX = platformMaxX - edgeStopMargin;
                float patrolRightBound = (customPatrolMaxX > minSafeX + 0.5f) ? Mathf.Min(maxSafeX, customPatrolMaxX) : maxSafeX;
                if (patrolRightBound - minSafeX < 0.5f) return 0f;

                int desiredDir = patrolDir;
                if (transform.position.x <= minSafeX + 0.08f) desiredDir = 1;
                else if (transform.position.x >= patrolRightBound - 0.08f) desiredDir = -1;

                if (perception != null && perception.TryStepPatrolTurnPause(dt, ref facing, ref patrolDir, desiredDir))
                {
                    return 0f;
                }

                patrolDir = desiredDir;
                facing = patrolDir;
                return patrolDir * patrolSpeed;
            }
        }
    }

    private void TickStateMachine()
    {
        if (kickTimeLeft > 0f && state == AIState.Patrol) return;
        switch (state)
        {
            case AIState.LuredMoving:
                if (combatFX != null) combatFX.ClearAllTelegraphs();
                SetDisplayedSprite(portraitSprite);
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f) { state = AIState.Patrol; break; }
                if (Mathf.Abs(luredTargetX - transform.position.x) <= 0.14f)
                {
                    transform.position = new Vector3(luredTargetX, transform.position.y, transform.position.z);
                    if (body != null) body.position = new Vector2(luredTargetX, body.position.y);
                    state = AIState.LuredDwelling;
                    stateTimer = luredDwellDuration;
                }
                break;

            case AIState.LuredDwelling:
                if (combatFX != null) combatFX.ClearAllTelegraphs();
                SetDisplayedSprite(portraitSprite);
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f) state = AIState.Patrol;
                break;

            case AIState.Stunned:
                if (combatFX != null) combatFX.ShowVulnerableRecovery(1.45f);
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                {
                    if (combatFX != null) combatFX.ClearAllTelegraphs();
                    state = AIState.Patrol;
                }
                break;

            case AIState.Patrol:
                if (combatFX != null) combatFX.ClearAllTelegraphs();
                SetDisplayedSprite(IsShieldArchetype && primaryFrames != null && primaryFrames.Length > 0 ? primaryFrames[0] : portraitSprite);

                if (Time.time >= nextAttackTime
                    && perception != null
                    && perception.Stage == EnemyPerceptionSensor.PerceptionStage.AggroLocked
                    && targetPlayer != null)
                {
                    Transform pt = targetPlayer.transform;
                    facing = (pt.position.x >= transform.position.x) ? 1 : -1;

                    if (IsShieldArchetype)
                    {
                        if (CanShieldChargeConnectNow(pt)) BeginShieldChargeSequence();
                    }
                    else if (archetype == Level04EnemyType.E16_HoodieMelee)
                    {
                        if (CanMeleeStrikeConnectNow(pt)) BeginStandardAttack(false);
                    }
                    else if (archetype == Level04EnemyType.E17_HeadphoneRanged || archetype == Level04EnemyType.E20_NeonPatrolElite)
                    {
                        if (CanProjectileHitTargetNow(pt)) BeginStandardAttack(true);
                    }
                    else if (archetype == Level04EnemyType.E18_AlleyCoatHybrid)
                    {
                        // v1.5 line 477: <=1.6U melee, >=2.2U ranged, hysteresis in between!
                        float dist = Mathf.Abs(pt.position.x - transform.position.x);
                        bool preferRanged = usingSecondaryClip ? (dist > 1.6f) : (dist >= 2.2f);
                        if (!preferRanged && CanMeleeStrikeConnectNow(pt)) BeginStandardAttack(false);
                        else if (CanProjectileHitTargetNow(pt)) BeginStandardAttack(true);
                    }
                }
                break;

            case AIState.AttackWindup:
            {
                // v1.5 line 476/478: Ranged locks last 0.25s, Shield locks last 0.45s
                if (targetPlayer != null)
                {
                    float lockThreshold = IsShieldArchetype ? 0.45f : ((archetype == Level04EnemyType.E17_HeadphoneRanged || archetype == Level04EnemyType.E20_NeonPatrolElite || usingSecondaryClip) ? 0.25f : 99f);
                    if (stateTimer > lockThreshold)
                    {
                        facing = (targetPlayer.transform.position.x >= transform.position.x) ? 1 : -1;
                    }
                }

                stateTimer -= Time.deltaTime;
                SetAttackFrame(1);

                float previewReach = IsShieldArchetype
                    ? Mathf.Max(2.2f, Mathf.Abs(currentChargeGoalX - transform.position.x))
                    : ((archetype == Level04EnemyType.E17_HeadphoneRanged || archetype == Level04EnemyType.E20_NeonPatrolElite || usingSecondaryClip) ? 4.2f : 1.4f);
                float barH = (archetype == Level04EnemyType.E17_HeadphoneRanged || archetype == Level04EnemyType.E20_NeonPatrolElite || usingSecondaryClip) ? 0.06f : 0.14f;
                if (combatFX != null) combatFX.ShowWindupTelegraph(facing, currentWindupDuration, previewReach, barH);

                if (stateTimer <= 0f)
                {
                    if (combatFX != null) combatFX.ClearAllTelegraphs();
                    if (IsShieldArchetype)
                    {
                        state = AIState.ShieldCharge;
                        stateTimer = 0.40f; // v1.5 line 478: 冲 0.40s (4格)
                        chargeDealtDamage = false;
                    }
                    else
                    {
                        state = AIState.AttackActive;
                        stateTimer = 0.12f;
                        SetAttackFrame(3);
                        ExecuteAttackHitOrProjectile();
                    }
                }
                break;
            }

            case AIState.ShieldCharge:
                stateTimer -= Time.deltaTime;
                SetAttackFrame(Mathf.FloorToInt(Time.time * 12f) % 2 == 0 ? 2 : 3);
                CheckShieldChargeHitPlayer();
                if (Mathf.Abs(currentChargeGoalX - transform.position.x) <= 0.20f || stateTimer <= 0f)
                {
                    state = AIState.AttackRecovery;
                    stateTimer = 1.80f; // v1.5 line 478: 垂盾 1.80s
                    SetAttackFrame(4);
                    if (combatFX != null) combatFX.ShowVulnerableRecovery(1.80f);
                }
                break;

            case AIState.AttackActive:
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                {
                    state = AIState.AttackRecovery;
                    bool isRanged = archetype == Level04EnemyType.E17_HeadphoneRanged || archetype == Level04EnemyType.E20_NeonPatrolElite || usingSecondaryClip;
                    float rec = isRanged ? 0.95f : 0.55f;
                    if (isEliteFenced) rec *= 0.75f; // v1.5 line 479: 精英恢复乘 0.75
                    stateTimer = rec;
                    SetAttackFrame(4);
                }
                break;

            case AIState.AttackRecovery:
                stateTimer -= Time.deltaTime;
                SetAttackFrame(4);
                if (IsShieldArchetype && combatFX != null)
                {
                    combatFX.ShowVulnerableRecovery(1.80f);
                }
                if (stateTimer <= 0f)
                {
                    if (combatFX != null) combatFX.ClearAllTelegraphs();
                    state = AIState.Patrol;
                    nextAttackTime = Time.time + 0.35f;
                }
                break;
        }
    }

    private static float lastWindupTime = -100f;

    private bool AllowWindupQuota()
    {
        // v1.5 line 203: 同屏最多两只同时进入攻击前摇，起手错开至少 0.40 秒
        if (Time.time >= lastWindupTime && (Time.time - lastWindupTime) < 0.40f) return false;
        int count = 0;
        foreach (Level04EnemyAgent mob in FindObjectsOfType<Level04EnemyAgent>())
        {
            if (mob != null && !mob.IsDead && mob.state == AIState.AttackWindup && ++count >= 2)
                return false;
        }
        lastWindupTime = Time.time;
        return true;
    }

    private void BeginShieldChargeSequence()
    {
        if (!AllowWindupQuota()) return;
        usingSecondaryClip = false;
        state = AIState.AttackWindup;
        currentWindupDuration = 0.90f; // v1.5 line 478: 盾兵蓄力 0.90s
        stateTimer = currentWindupDuration;
        if (useFixedChargeEndpoint)
        {
            currentChargeGoalX = facing > 0 ? fixedChargeStopXRight : fixedChargeStopXLeft;
        }
        else
        {
            currentChargeGoalX = transform.position.x + facing * 4.0f; // v1.5 line 478: 冲 4 格
        }
        currentChargeGoalX = Mathf.Clamp(currentChargeGoalX, platformMinX + edgeStopMargin, platformMaxX - edgeStopMargin);
        SetAttackFrame(1);
    }

    private void BeginStandardAttack(bool rangedMode)
    {
        if (!AllowWindupQuota()) return;
        usingSecondaryClip = (archetype == Level04EnemyType.E18_AlleyCoatHybrid && rangedMode);
        state = AIState.AttackWindup;
        currentWindupDuration = rangedMode ? 0.70f : 0.45f; // v1.5 lines 475-476: 近战前摇0.45s, 远程蓄力0.70s
        stateTimer = currentWindupDuration;
        SetAttackFrame(1);
    }

    public void SetAttackFrame(int index)
    {
        Sprite[] pool = usingSecondaryClip && secondaryFrames != null && secondaryFrames.Length > 0 ? secondaryFrames : primaryFrames;
        if (pool != null && pool.Length > 0)
        {
            int clamped = Mathf.Clamp(index, 0, pool.Length - 1);
            SetDisplayedSprite(pool[clamped]);
        }
    }

    private void SetDisplayedSprite(Sprite sp)
    {
        if (visual != null && sp != null) visual.sprite = sp;
    }

    private void ExecuteAttackHitOrProjectile()
    {
        bool firesProjectile = archetype == Level04EnemyType.E17_HeadphoneRanged
            || archetype == Level04EnemyType.E20_NeonPatrolElite
            || (archetype == Level04EnemyType.E18_AlleyCoatHybrid && usingSecondaryClip);

        if (firesProjectile)
        {
            Vector3 spawnPos = transform.position + new Vector3(facing * 0.52f, 0.52f, 0f);
            Vector2 shootDir = new Vector2(facing, 0f);
            if (targetPlayer != null)
            {
                Vector2 aimDelta = EnemyPerceptionSensor.GetTargetCenter(targetPlayer.transform) - (Vector2)spawnPos;
                if (aimDelta.sqrMagnitude > 0.04f)
                {
                    float clampedY = Mathf.Clamp(aimDelta.y, -Mathf.Abs(aimDelta.x) * 0.42f, Mathf.Abs(aimDelta.x) * 0.42f);
                    shootDir = new Vector2(facing * Mathf.Max(0.2f, Mathf.Abs(aimDelta.x)), clampedY).normalized;
                }
            }

            GameObject projObj = new GameObject(displayName + "_Projectile");
            projObj.transform.position = spawnPos;
            SpriteRenderer sr = projObj.AddComponent<SpriteRenderer>();
            sr.sprite = projectileSprite != null ? projectileSprite : Level04ArtLibrary.GetRingOrDiscSprite(false);
            sr.flipX = facing < 0;
            sr.sortingOrder = 32;
            Level04EnemyProjectile proj = projObj.AddComponent<Level04EnemyProjectile>();
            float pSpeed = archetype == Level04EnemyType.E18_AlleyCoatHybrid ? 6.5f : 6.0f;
            proj.velocity = shootDir * pSpeed;
            proj.groundLayer = groundMask;
            return;
        }

        if (targetPlayer != null)
        {
            Vector2 hitCenter = (Vector2)transform.position + new Vector2(facing * 0.75f, 0.46f);
            if (Vector2.Distance(hitCenter, EnemyPerceptionSensor.GetTargetCenter(targetPlayer.transform)) <= 1.25f)
            {
                DealDamageToPlayer(targetPlayer);
            }
        }
    }

    private void CheckShieldChargeHitPlayer()
    {
        if (chargeDealtDamage || targetPlayer == null) return;
        if (Vector2.Distance((Vector2)transform.position + new Vector2(facing * 0.45f, 0.46f), EnemyPerceptionSensor.GetTargetCenter(targetPlayer.transform)) <= 0.88f)
        {
            chargeDealtDamage = true;
            DealDamageToPlayer(targetPlayer);
        }
    }

    private void DealDamageToPlayer(HajimiPlayerController player)
    {
        Level04PlayerHUDAndSkills hud = player.GetComponent<Level04PlayerHUDAndSkills>();
        if (hud != null && hud.TryAbsorbDamageWithShield()) return;
        PlayerTestHealth hp = player.GetComponent<PlayerTestHealth>();
        if (hp != null) hp.TryTakeDamage(transform.position);
    }

    public override void ReceiveHit(int comboStep, int hitDamage = 1)
    {
        if (IsDead) return;

        // v1.5 line 288 & 519: 盾兵举盾防正面与侧背，只靠环境或垂盾后摇击败
        if (IsShieldRaised)
        {
            flashUntil = Time.time + 0.06f;
            if (statusLabel != null) statusLabel.text = "🛡 举盾防全向 (等垂盾或诱入机关)";
            return;
        }

        if (targetPlayer == null) targetPlayer = FindObjectOfType<HajimiPlayerController>();
        if (targetPlayer != null && perception != null && state != AIState.AttackRecovery)
        {
            perception.ForceAggroOnHit(targetPlayer.transform, ref facing);
        }

        int finalDamageHits = Mathf.Max(1, hitDamage);
        if (targetPlayer != null)
        {
            Level04PlayerHUDAndSkills hud = targetPlayer.GetComponent<Level04PlayerHUDAndSkills>();
            if (hud != null) finalDamageHits += hud.RegisterPlayerMeleeHitAndCheckBonus(comboStep);
        }

        remainingHalfHits = Mathf.Max(0, remainingHalfHits - finalDamageHits * 2);
        SyncRemainingHitsFromHalfUnits();
        flashUntil = Time.time + 0.14f;

        // v1.5 line 291: J 有效命中 +1 能量，每只探索区敌人最多提供 3 点命中能量（召唤物/变身期间不回能）
        if (!isArenaSummon && meleeHitEnergyGranted < 3 && targetPlayer != null)
        {
            PlayerExtraActions extra = targetPlayer.GetComponent<PlayerExtraActions>();
            if (extra != null && !extra.IsSuper)
            {
                meleeHitEnergyGranted++;
                extra.AddEnergy(1f);
            }
        }

        if (IsDead) CompleteEnemyDefeat(false, false, false);
    }

    public override void ReceiveGraze(float damage)
    {
        if (IsDead || IsShieldRaised || IsShieldDashing || damage <= 0f) return;
        remainingHalfHits = Mathf.Max(0, remainingHalfHits - Mathf.RoundToInt(damage * 2f));
        SyncRemainingHitsFromHalfUnits();
        flashUntil = Time.time + 0.14f;
        if (IsDead) CompleteEnemyDefeat(false, false, false);
    }

    // Only a bottomless drop is restricted. Lower decks, bells and hazards still work.
    internal bool CanPushIntoPit(int dir, bool hiss, bool guarded)
    {
        if (isArenaSummon || isEliteFenced || guarded || platformFloorY < spawnFloor - 0.25f) return false;
        bool extended = hiss || EquipmentV15.Current().pushDistancePct > 0f;
        if (workshopId != 0)
            return roomId == "R2" && spawnMin > 26f && dir < 0 && extended &&
                   (workshopId == 11 || workshopId == 14);
        switch (archetype)
        {
            case Level04EnemyType.E16_HoodieMelee:
                return (roomId == "R3" && dir < 0 && extended) || (roomId == "R1" && dir > 0 && hiss);
            case Level04EnemyType.E17_HeadphoneRanged: return roomId == "R1" && dir > 0;
            case Level04EnemyType.E18_AlleyCoatHybrid: return roomId == "R2" && dir > 0;
            case Level04EnemyType.E19_SignboardShield: return roomId == "R2" && dir < 0;
            default: return false;
        }
    }

    private readonly RaycastHit2D[] supports = new RaycastHit2D[16];
    private bool HasLanding(float x)
    {
        float top = body.position.y + 0.22f;
        int count = Physics2D.RaycastNonAlloc(new Vector2(x, top), Vector2.down, supports, top - fallBelowY, groundMask);
        for (int i = 0; i < count; i++)
            if (!supports[i].collider.isTrigger && supports[i].normal.y > 0.7f &&
                supports[i].point.y > fallBelowY + 0.1f) return true;
        return false;
    }

    private float LimitPush(int dir, float distance, bool hiss, bool guarded)
    {
        if (CanPushIntoPit(dir, hiss, guarded)) return distance;
        // Sample the entire path, so repeated K cannot cross a gap to a far deck.
        float safe = 0f;
        while (safe < distance)
        {
            float next = Mathf.Min(safe + 0.1f, distance);
            if (!HasLanding(body.position.x + dir * (next + 0.36f))) break;
            safe = next;
        }
        return safe;
    }

    public override void Push(int direction, float speed, float upSpeed, PlayerExtraActions source)
    {
        if (IsDead || body == null || IsShieldDashing || kickTimeLeft > 0f) return;
        bool elite = isEliteFenced;
        bool shield = IsShieldArchetype;
        bool guarded = IsShieldRaised || state == AIState.AttackWindup;
        float distance = elite ? 0.5f : guarded ? 1.5f : 2.5f;
        // v1.5 Q03-H 额上护目镜：K 推距 +%（精英推距固定 0.5；普通目前沿用旧品质曲线）。
        if (!elite && !guarded) distance *= 1f + EquipmentV15.Current().pushDistancePct / 100f;
        int dir = direction >= 0 ? 1 : -1;
        lastPusher = source;
        pushedInSuperForm = source != null && source.IsSuper;
        environmentCreditUntil = Time.time + 8f;
        // Let the physics solver stop the body at walls. No teleport, launch or
        // residual impulse after the 0.20 s push. Preserve shield recovery.
        if (!elite) distance = LimitPush(dir, distance, false, guarded);
        kickTargetX = body.position.x + dir * distance;
        if (elite) kickTargetX = Mathf.Clamp(kickTargetX, platformMinX + 0.45f, platformMaxX - 0.45f);
        kickSpeed = distance / KickDuration;
        kickTimeLeft = KickDuration;
        pushedFreefallTimer = 0f;
        if (!elite && !(shield && state == AIState.AttackRecovery))
        {
            if (combatFX != null) combatFX.ClearAllTelegraphs();
            state = shield ? AIState.Patrol : AIState.Stunned;
            stateTimer = KickDuration;
        }
    }

    /// <summary>
    /// v1.5 Section 7 & Page 29 Key 4「圆头哈气」effect on enemy:
    /// "先判伤、存活才位移、检查环境、确认击败、发奖" (line 187 & 395 & 468-472).
    /// </summary>
    public void ReceiveYuantouHiss(Vector2 origin, PlayerExtraActions caster, bool castInSuper)
    {
        if (IsDead) return;
        int dir = body.position.x >= origin.x ? 1 : -1;

        // 1. Shield Cat dashing: neither hurt nor pushed (line 470)
        if (IsShieldDashing)
        {
            if (statusLabel != null) statusLabel.text = "🛡 冲刺免伤免推";
            return;
        }

        // 2. Shield Cat raised OR non-elite enemy in Windup: 0 damage, only pushed 1.5U (line 469)
        if (IsShieldRaised || (!isEliteFenced && state == AIState.AttackWindup))
        {
            if (combatFX != null) combatFX.ClearAllTelegraphs();
            if (state == AIState.AttackWindup) state = AIState.Patrol;
            pushedInSuperForm = castInSuper;
            ApplyControlledPushDisplacement(dir, 1.5f, 1.2f, caster, 0.35f);
            return;
        }

        // 3. Elite: takes 2 hits damage; if alive, pushed 0.8U strictly within safe flat enclosure (line 472)
        if (isEliteFenced)
        {
            remainingHalfHits = Mathf.Max(0, remainingHalfHits - 4);
            SyncRemainingHitsFromHalfUnits();
            flashUntil = Time.time + 0.16f;
            if (IsDead)
            {
                CompleteEnemyDefeat(false, false, castInSuper);
            }
            else
            {
                DisplaceHorizontallyRespectingWalls(dir * 0.8f, true);
            }
            return;
        }

        // 4. Normal enemy OR Lowered-shield (垂盾): takes 2 hits damage first!
        remainingHalfHits = Mathf.Max(0, remainingHalfHits - 4);
        SyncRemainingHitsFromHalfUnits();
        flashUntil = Time.time + 0.16f;

        // v1.5 line 500: 哈气直接击败 -> 停止位移，只领基础奖励 (+6)
        if (IsDead)
        {
            CompleteEnemyDefeat(false, false, castInSuper);
            return;
        }

        // Survived the 2 hits -> pushed outward 4.5U! If pushed off cliff or into trap, settles +24 terrain kill!
        pushedInSuperForm = castInSuper;
        float recStun = IsShieldArchetype ? Mathf.Min(stateTimer, 0.30f) : 0.45f; // v1.5 line 471: 垂盾后摇不延长
        ApplyControlledPushDisplacement(dir, 4.5f, 1.8f, caster, recStun);
    }

    private void ApplyControlledPushDisplacement(int dir, float distanceGrids, float upVy, PlayerExtraActions source, float stunSeconds)
    {
        if (IsDead) return;
        lastPusher = source;
        environmentCreditUntil = Time.time + 8f;

        // Raycast horizontally for solid walls so push stops cleanly at walls (v1.5 line 395 & 465: 遇墙停，越断边转坠落)
        Vector2 rayOrigin = body.position + new Vector2(0f, 0.48f);
        RaycastHit2D wallHit = Physics2D.Raycast(rayOrigin, new Vector2(dir, 0f), distanceGrids + 0.36f, groundMask);
        float maxTravel = distanceGrids;
        if (wallHit.collider != null && !wallHit.collider.isTrigger && wallHit.collider.GetComponent<PlatformEffector2D>() == null)
        {
            maxTravel = Mathf.Max(0f, wallHit.distance - 0.38f);
        }

        // Integrate the full displacement through Physics2D. No residual drift past safe edges.
        maxTravel = LimitPush(dir, maxTravel, true, IsShieldRaised || state == AIState.AttackWindup);
        kickTargetX = body.position.x + dir * maxTravel;
        kickSpeed = maxTravel / KickDuration;
        kickTimeLeft = KickDuration;
        pushedFreefallTimer = 0f;
        if (!(IsShieldArchetype && state == AIState.AttackRecovery))
        {
            state = AIState.Stunned;
            stateTimer = Mathf.Max(stateTimer, stunSeconds);
        }
    }

    private void DisplaceHorizontallyRespectingWalls(float signedDeltaX, bool clampToPlatform)
    {
        float targetX = transform.position.x + signedDeltaX;
        if (clampToPlatform)
        {
            targetX = Mathf.Clamp(targetX, platformMinX + 0.45f, platformMaxX - 0.45f);
        }
        transform.position = new Vector3(targetX, transform.position.y, transform.position.z);
        if (body != null) body.position = new Vector2(targetX, body.position.y);
    }

    public void ApplyKnockbackImpulse(float vx, float vy, PlayerExtraActions source, float stunSeconds)
    {
        if (IsDead || body == null) return;
        lastPusher = source;
        pushedInSuperForm = source != null && source.IsSuper;
        environmentCreditUntil = Time.time + 8f;
        pushedFreefallTimer = 0.85f;
        state = AIState.Stunned;
        stateTimer = Mathf.Max(stateTimer, stunSeconds);
        body.velocity = new Vector2(vx, vy);
        flashUntil = Time.time + 0.14f;
    }

    public void DefeatByFallingBarrel()
    {
        if (IsDead) return;
        remainingHalfHits = 0;
        remainingHits = 0;
        CompleteEnemyDefeat(true, true, false);
    }

    /// <summary>
    /// v1.5 line 234 & 518: Periodic trap deals 50% of max durability (e.g., 5 -> 2.5 -> 0).
    /// Non-lethal trap hit grants 0 energy; lethal trap hit grants terrain-kill reward (+24 in normal form)!
    /// </summary>
    public void ReceivePeriodicTrapHalfHit(string trapName = "机关")
    {
        if (IsDead || isEliteFenced) return;
        int halfDeduction = Mathf.Max(1, hitsToDefeat); // 50% of maxHalfHits (2 * hitsToDefeat / 2 = hitsToDefeat)
        remainingHalfHits = Mathf.Max(0, remainingHalfHits - halfDeduction);
        SyncRemainingHitsFromHalfUnits();
        flashUntil = Time.time + 0.18f;

        if (remainingHalfHits <= 0)
        {
            bool noEnergy = pushedInSuperForm && Time.time <= environmentCreditUntil;
            CompleteEnemyDefeat(true, false, noEnergy);
        }
        else
        {
            UpdateOverheadUI();
        }
    }

    // Legacy alias used by Level 3 WorkshopRoute
    public void TrapHit()
    {
        ReceivePeriodicTrapHalfHit("工坊机关");
    }

    public override void DefeatByEnvironment()
    {
        if (IsDead) return;
        remainingHalfHits = 0;
        remainingHits = 0;
        bool noEnergy = pushedInSuperForm && Time.time <= environmentCreditUntil;
        CompleteEnemyDefeat(true, false, noEnergy);
    }

    private void CompleteEnemyDefeat(bool isEnvironmentKill, bool isBarrelKill, bool suppressEnergyDueToSuper)
    {
        if (body != null) { body.velocity = Vector2.zero; body.simulated = false; }
        if (colliders != null)
        {
            foreach (Collider2D item in colliders) if (item != null) item.enabled = false;
        }
        if (visual != null) visual.enabled = false;
        if (overheadRoot != null) overheadRoot.SetActive(false);
        if (combatFX != null) combatFX.ClearAllTelegraphs();
        if (perception != null) perception.RebuildVisionConeMesh(facing, true);

        // v1.5 line 120 & 521: 召唤物不产生任何鱼干币、掉落、能量或探索配额！
        if (isArenaSummon || roomId == "B03" || roomId == "B04") return;

        bool isElite = isEliteFenced || archetype == Level04EnemyType.E20_NeonPatrolElite || workshopId == 15;
        int coinReward = isElite ? 9 : 3; // v1.5 line 330: 普通敌人 3 币，精英 9 币
        if (!isElite && isEnvironmentKill) coinReward += EquipmentV15.Current().terrainCoinBonus; // Q03 三件奖励：地形每只 +1 币

        if (workshopId > 0)
        {
            WorkshopRoute.Record(this, isEnvironmentKill);
        }
        else
        {
            NeonCityRoute.RecordExplorationDefeat(this, isEnvironmentKill, isBarrelKill);
        }

        Level04SessionState.FishCoins += coinReward;

        if (targetPlayer == null) targetPlayer = FindObjectOfType<HajimiPlayerController>();
        if (targetPlayer != null)
        {
            PlayerExtraActions extra = targetPlayer.GetComponent<PlayerExtraActions>();
            Level04PlayerHUDAndSkills hud = targetPlayer.GetComponent<Level04PlayerHUDAndSkills>();

            if (extra != null && !extra.IsSuper && !suppressEnergyDueToSuper)
            {
                // v1.5 lines 292-294: 精英 +12, 地形杀普通/盾兵 6+18=+24, 普通击败 +6
                float energyGain;
                if (isElite) energyGain = 12f;
                else if (isEnvironmentKill) energyGain = 6f + EquipmentV15.BaseTerrainExtra * (1f + EquipmentV15.Current().terrainEnergyPct / 100f); // Q03-T：地形额外 18 × (1 + %)
                else energyGain = 6f;
                extra.AddEnergy(energyGain); // AddEnergy 内再应用 Q05-T 的能量收益 +% 并四舍五入
                if (isEnvironmentKill && hud != null)
                {
                    hud.ShowToast((isBarrelKill ? "吊桶击败！" : "地形击败！") + " 能量 +" + ((int)energyGain) + "  鱼干币 +" + coinReward, 2.0f);
                }
            }
        }
    }

    public override void ResetForTest()
    {
        maxHalfHits = Mathf.Max(2, hitsToDefeat * 2);
        remainingHalfHits = maxHalfHits;
        meleeHitEnergyGranted = 0;
        pushedInSuperForm = false;
        encounterStarted = false;
        kickTimeLeft = 0f;
        // An arena can reset its summons before their Awake. Only restore a
        // cached deck after an actual landing changed the authored bounds.
        if (changedDeck)
        {
            platformFloorY = spawnFloor;
            platformMinX = spawnMin;
            platformMaxX = spawnMax;
            customPatrolMaxX = spawnPatrol;
            changedDeck = false;
        }
        base.ResetForTest();
        remainingHalfHits = maxHalfHits;
        SyncRemainingHitsFromHalfUnits();
        if (overheadRoot != null) overheadRoot.SetActive(true);
        state = AIState.Patrol;
        pushedFreefallTimer = 0f;
        if (visual != null && portraitSprite != null) visual.sprite = portraitSprite;
        if (combatFX != null) combatFX.ClearAllTelegraphs();
        if (perception != null)
        {
            perception.ForceResetToPatrol();
            perception.RebuildVisionConeMesh(facing, false);
        }
        UpdateOverheadUI();
    }
}
}
