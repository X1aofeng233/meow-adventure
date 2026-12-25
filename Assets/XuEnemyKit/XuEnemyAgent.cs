using UnityEngine;

public enum XuEnemyType
{
    Melee,
    Ranged,
    Hybrid,
    Shield,
    RangedElite
}

/// <summary>Shared enemy behaviour for E11 to E15. Sensor settings use ConfigureV15.</summary>
public class XuEnemyAgent : CombatTestDummy
{
    [Header("Level 4 Enemy Archetype")]
    [HideInInspector] public XuEnemyType archetype = XuEnemyType.Melee;
    [Range(11,15)] public int workshopId=11;
    public static System.Func<HajimiPlayerController,bool> Absorb;
    public static System.Func<HajimiPlayerController,int> BonusDamage;
    public static event System.Action<XuEnemyAgent,bool,int> Defeated;
    public bool summoned;
    public bool autoEnergy=true;
    public Sprite customPortrait;
    public Sprite[] customAttack, customSecondary;
    public Sprite customProjectile;
    public string displayName = "连帽街头猫";
    public string roomId = "R1";
    public bool isEliteFenced = false;

    [Header("Platform Bounds (D-48 edge stop = 0.5U)")]
    public float platformFloorY = 0f;
    public float platformMinX = -5f;
    public float platformMaxX = 5f;
    public float edgeStopMargin = 0.50f;

    [Header("Shield Cat Charge Target (R2/R3/R4)")]
    public bool useFixedChargeEndpoint = false;
    public float fixedChargeStopXRight = 0f;
    public float fixedChargeStopXLeft = 0f;

    [Header("Movement & Combat Parameters (v1.2 Anti-Whiff Tuned)")]
    public float patrolSpeed = 1.8f;
    public float chaseSpeed = 3.2f;
    public float meleeEngageDistance = 1.18f; // Must close in to <=1.18U (inside 1.30U hit reach) before swinging!
    public float rangedEngageDistance = 4.50f;
    public float attackCooldown = 1.6f;
    public LayerMask groundMask = 1 << 6;

    [Header("Universal AI & FX Components")]
    public EnemyPerceptionSensor perception;
    public XuAttackFX combatFX;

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
    private bool chargeDealtDamage;
    private float currentChargeGoalX;
    private bool usingSecondaryClip;
    private float alertPopBadgeTimer;
    private float lostPopBadgeTimer;

    private Sprite portraitSprite;
    private Sprite[] primaryFrames;
    private Sprite[] secondaryFrames;
    private Sprite projectileSprite;
    private HajimiPlayerController targetPlayer;

    private TextMesh statusLabel;
    private Transform hpBarFill;
    private GameObject overheadRoot;

    public float PlatformFloorY { get { return platformFloorY; } }
    public int FacingDirection { get { return facing; } }

    public bool IsShieldBlockingFront
    {
        get
        {
            if (archetype != XuEnemyType.Shield) return false;
            return state != AIState.AttackRecovery && state != AIState.Stunned;
        }
    }

    protected override void Awake()
    {
        if(!visual)visual=GetComponentInChildren<SpriteRenderer>();
        ConfigureArchetypeAssetsAndStats();
        base.Awake();
        EnsureUniversalComponents();
        CreateOverheadIndicator();
    }

    private void EnsureUniversalComponents()
    {
        if (perception == null) perception = GetComponent<EnemyPerceptionSensor>();
        if (perception == null) perception = gameObject.AddComponent<EnemyPerceptionSensor>();

        bool isRanged = archetype == XuEnemyType.Ranged || archetype == XuEnemyType.RangedElite;
        bool isHybrid = archetype == XuEnemyType.Hybrid;
        // Point 1: Compact ~2 body-length vision cone ("大概两个头身")!
        perception.viewRadius = isRanged ? 3.4f : (isHybrid ? 3.0f : 2.6f);
        perception.viewHalfAngleDeg = 28f;
        perception.closeBackSenseRadius = 0.55f;
        perception.turnPauseSeconds = 0.50f;
        perception.loseSightSeconds = 1.40f;
        perception.unreachableGiveUpSeconds = 1.00f;
        perception.leashRadius = isRanged ? 6.0f : 5.4f;
        perception.obstacleMask = groundMask;
        if(workshopId>0){perception.ConfigureV15(workshopId==14?5:(workshopId==12||workshopId==13?8:6),workshopId==15);
        rangedEngageDistance=8;meleeEngageDistance=1.4f;}
        perception.EnsureVisionConeObjects();
        perception.RebuildVisionConeMesh(facing, false);

        if (combatFX == null) combatFX = GetComponent<XuAttackFX>();
        if (combatFX == null) combatFX = gameObject.AddComponent<XuAttackFX>();
        combatFX.targetSpriteRenderer = visual;
        combatFX.spriteVisualTransform = visual != null ? visual.transform : transform;
        combatFX.EnsureFXObjects();
    }

    private void ConfigureArchetypeAssetsAndStats()
    {
        workshopId = Mathf.Clamp(workshopId,11,15);
        archetype=(XuEnemyType)(workshopId==15?0:workshopId-11);
        isEliteFenced=workshopId==15;
        if(workshopId>0){
 string key="E"+workshopId;
 displayName=new[]{"铆钉工帽猫","发条瘦猫","背罐灰猫","铁皮盾猫","重罐监工猫"}[workshopId-11];
 portraitSprite=XuEnemyArt.Get(key);
 primaryFrames=XuEnemyArt.Frames(key+"A");
 if(workshopId==13)secondaryFrames=XuEnemyArt.Frames(key+"B");
 if(workshopId==12||workshopId==13)projectileSprite=XuEnemyArt.Get(key+"Shot");
 if(workshopId==15){isEliteFenced=true;hitsToDefeat=6;}
 if(customPortrait)portraitSprite=customPortrait;
 if(customAttack!=null&&customAttack.Length==5)primaryFrames=customAttack;
 if(customSecondary!=null&&customSecondary.Length==5)secondaryFrames=customSecondary;
 if(customProjectile)projectileSprite=customProjectile;
 chaseSpeed=3; hitsToDefeat=new[]{4,3,4,4,8}[workshopId-11];
 }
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
        bgSr.sprite = XuEnemyGraphics.GetWhiteSquare();
        bgSr.color = new Color(0.08f, 0.08f, 0.12f, 0.85f);
        bgSr.sortingOrder = 45;
        bg.transform.localScale = new Vector3(0.86f, 0.11f, 1f);

        GameObject fill = new GameObject("HPFill");
        fill.transform.SetParent(overheadRoot.transform, false);
        SpriteRenderer fillSr = fill.AddComponent<SpriteRenderer>();
        fillSr.sprite = XuEnemyGraphics.GetWhiteSquare();
        fillSr.color = archetype == XuEnemyType.RangedElite
            ? new Color(1f, 0.82f, 0.22f, 0.95f)
            : new Color(0.98f, 0.32f, 0.42f, 0.95f);
        fillSr.sortingOrder = 46;
        hpBarFill = fill.transform;

        GameObject txtObj = new GameObject("StatusText");
        txtObj.transform.SetParent(overheadRoot.transform, false);
        txtObj.transform.localPosition = new Vector3(0f, 0.24f, 0f);
        txtObj.transform.localScale = new Vector3(0.085f, 0.085f, 1f);
        statusLabel = txtObj.AddComponent<TextMesh>();
        statusLabel.font = XuEnemyGraphics.GetUIFont();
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

    public void UpdateOverheadUI()
    {
        if (overheadRoot == null) return;
        overheadRoot.SetActive(!IsDead);
        if (IsDead) return;

        float ratio = Mathf.Clamp01((float)remainingHits / Mathf.Max(1, hitsToDefeat));
        if (hpBarFill != null)
        {
            hpBarFill.localScale = new Vector3(0.82f * ratio, 0.075f, 1f);
            hpBarFill.localPosition = new Vector3(-0.41f * (1f - ratio), 0f, 0f);
        }

        if (statusLabel == null) return;

        if (state == AIState.LuredMoving || state == AIState.LuredDwelling)
        {
            statusLabel.text = "♪ 听铃驻留";
            statusLabel.color = new Color(0.45f, 0.98f, 1f, 1f);
        }
        else if (state == AIState.AttackWindup)
        {
            statusLabel.text = "⚠ 蓄力前摇!";
            statusLabel.color = new Color(1f, 0.36f, 0.28f, 1f);
        }
        else if (archetype == XuEnemyType.Shield && state == AIState.AttackRecovery)
        {
            statusLabel.text = "★ 垂盾大破绽";
            statusLabel.color = new Color(1f, 0.90f, 0.28f, 1f);
        }
        else if (archetype == XuEnemyType.Shield && state == AIState.ShieldCharge)
        {
            statusLabel.text = "⚡ 举盾冲锋";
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
        else if (archetype == XuEnemyType.RangedElite)
        {
            statusLabel.text = "◆ 精英守卫";
            statusLabel.color = new Color(1f, 0.85f, 0.32f, 1f);
        }
        else
        {
            statusLabel.text = "";
        }
    }

    // =========================================================================
    // POINT 4: STRICT REACHABILITY & HIT-VALIDITY CHECKS (ZERO AIR-WHIFFING!)
    // =========================================================================
    public bool IsTargetReachableOrHittable(Transform target)
    {
        if (target == null) return false;
        Vector2 targetCenter = EnemyPerceptionSensor.GetTargetCenter(target);
        float targetX = targetCenter.x;
        float dy = Mathf.Abs(targetCenter.y - (transform.position.y + 0.48f));

        switch (archetype)
        {
            case XuEnemyType.Melee:
            case XuEnemyType.Shield:
                // Melee & Shield can ONLY engage targets on the SAME platform elevation AND within walkable+attack span!
                return dy <= 0.95f
                    && targetX >= (platformMinX + edgeStopMargin - meleeEngageDistance)
                    && targetX <= (platformMaxX - edgeStopMargin + meleeEngageDistance);

            case XuEnemyType.Ranged:
            case XuEnemyType.RangedElite:
                // Ranged can hit if target is within walkable+projectile reach AND firing line is not blocked by platforms!
                return dy <= 1.45f
                    && targetX >= (platformMinX - rangedEngageDistance)
                    && targetX <= (platformMaxX + rangedEngageDistance)
                    && CanProjectileHitTargetFrom(transform.position.x, target);

            case XuEnemyType.Hybrid:
                bool canReachMelee = dy <= 0.95f
                    && targetX >= (platformMinX + edgeStopMargin - meleeEngageDistance)
                    && targetX <= (platformMaxX - edgeStopMargin + meleeEngageDistance);
                bool canReachRanged = dy <= 1.45f && CanProjectileHitTargetFrom(transform.position.x, target);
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
        if (dx > meleeEngageDistance || dy > 0.85f) return false;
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
        if (dist > rangedEngageDistance || Mathf.Abs(diff.y) > 1.35f) return false;
        // Must fit within realistic ±22° projectile firing cone AND have zero platform/wall blocking flight!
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
        if (dx > 4.6f || dy > 0.90f) return false;
        return perception == null || perception.HasUnblockedLineOfSight((Vector2)transform.position + new Vector2(0f, 0.46f), targetCenter);
    }

    public bool CanReachXOnPlatform(float x)
    {
        return x >= platformMinX + 0.25f && x <= platformMaxX - 0.25f;
    }

    public void LureToPoint(float targetX, float dwellDuration)
    {
        if (IsDead || isEliteFenced || !CanReachXOnPlatform(targetX)) return;
        if (combatFX != null) combatFX.ClearAllTelegraphs();
        if (perception != null) perception.ForceResetToPatrol();
        luredTargetX = Mathf.Clamp(targetX, platformMinX + edgeStopMargin, platformMaxX - edgeStopMargin);
        luredDwellDuration = dwellDuration;
        state = AIState.LuredMoving;
        stateTimer = dwellDuration + 3.5f;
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

    protected override void FixedUpdate()
    {
        if (body == null || IsDead) return;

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
                if (Mathf.Abs(dx) <= 0.14f) return 0f;
                facing = dx > 0f ? 1 : -1;
                return Mathf.Sign(dx) * chaseSpeed;
            }
            case AIState.LuredDwelling:
            case AIState.AttackWindup:
            case AIState.AttackRecovery:
            case AIState.Stunned:
                return 0f;

            case AIState.ShieldCharge:
            {
                float dx = currentChargeGoalX - transform.position.x;
                if (Mathf.Abs(dx) <= 0.16f) return 0f;
                return facing * 7.2f;
            }
            case AIState.AttackActive:
                if (archetype == XuEnemyType.Melee || (archetype == XuEnemyType.Hybrid && !usingSecondaryClip))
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

                // Point 4: Close distance first until actually within attack/shot reach!
                if (perception != null && perception.HasAggro && targetPlayer != null)
                {
                    float dx = targetPlayer.transform.position.x - transform.position.x;
                    facing = dx >= 0f ? 1 : -1;

                    if (archetype == XuEnemyType.Ranged || archetype == XuEnemyType.RangedElite)
                    {
                        // Ranged walks closer if out of shooting distance (unless already able to hit!)
                        if (!CanProjectileHitTargetNow(targetPlayer.transform) && Mathf.Abs(dx) > rangedEngageDistance * 0.85f)
                            return facing * chaseSpeed * 0.85f;
                        return 0f;
                    }

                    if (archetype == XuEnemyType.Shield)
                    {
                        if (!CanShieldChargeConnectNow(targetPlayer.transform) && Mathf.Abs(dx) > 3.8f)
                            return facing * chaseSpeed * 0.85f;
                        return 0f;
                    }

                    // Melee & Hybrid close right into meleeEngageDistance before swinging!
                    if (Mathf.Abs(dx) > meleeEngageDistance * 0.88f)
                        return facing * chaseSpeed;
                    return 0f;
                }

                float minSafeX = platformMinX + edgeStopMargin;
                float maxSafeX = platformMaxX - edgeStopMargin;
                if (maxSafeX - minSafeX < 0.5f) return 0f;

                int desiredDir = patrolDir;
                if (transform.position.x <= minSafeX + 0.08f) desiredDir = 1;
                else if (transform.position.x >= maxSafeX - 0.08f) desiredDir = -1;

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
        switch (state)
        {
            case AIState.LuredMoving:
                if (combatFX != null) combatFX.ClearAllTelegraphs();
                SetDisplayedSprite(portraitSprite);
                stateTimer -= Time.deltaTime;
                if (Mathf.Abs(luredTargetX - transform.position.x) <= 0.16f || stateTimer <= 0f)
                {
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
                SetDisplayedSprite(archetype == XuEnemyType.Shield && primaryFrames.Length > 0 ? primaryFrames[0] : portraitSprite);

                if (Time.time >= nextAttackTime
                    && perception != null
                    && perception.Stage == EnemyPerceptionSensor.PerceptionStage.AggroLocked
                    && targetPlayer != null)
                {
                    Transform pt = targetPlayer.transform;
                    facing = (pt.position.x >= transform.position.x) ? 1 : -1;

                    // STRICT Point 4 attack gating: ONLY wind up when attack can genuinely reach & hit Hajimi!
                    if (archetype == XuEnemyType.Shield)
                    {
                        if (CanShieldChargeConnectNow(pt)) BeginShieldChargeSequence();
                    }
                    else if (archetype == XuEnemyType.Melee)
                    {
                        if (CanMeleeStrikeConnectNow(pt)) BeginStandardAttack(false);
                    }
                    else if (archetype == XuEnemyType.Ranged || archetype == XuEnemyType.RangedElite)
                    {
                        if (CanProjectileHitTargetNow(pt)) BeginStandardAttack(true);
                    }
                    else if (archetype == XuEnemyType.Hybrid)
                    {
                        if (CanMeleeStrikeConnectNow(pt)) BeginStandardAttack(false);
                        else if (CanProjectileHitTargetNow(pt)) BeginStandardAttack(true);
                    }
                }
                break;

            case AIState.AttackWindup:
            {
                stateTimer -= Time.deltaTime;
                SetAttackFrame(1);

                float previewReach = archetype == XuEnemyType.Shield
                    ? Mathf.Max(2.2f, Mathf.Abs(currentChargeGoalX - transform.position.x))
                    : ((archetype == XuEnemyType.Ranged || archetype == XuEnemyType.RangedElite || usingSecondaryClip) ? 4.2f : 1.35f);
                float barH = (archetype == XuEnemyType.Ranged || archetype == XuEnemyType.RangedElite || usingSecondaryClip) ? 0.06f : 0.14f;
                if (combatFX != null) combatFX.ShowWindupTelegraph(facing, currentWindupDuration, previewReach, barH);

                if (stateTimer <= 0f)
                {
                    if (combatFX != null) combatFX.ClearAllTelegraphs();
                    if (archetype == XuEnemyType.Shield)
                    {
                        state = AIState.ShieldCharge;
                        stateTimer = 0.85f;
                        chargeDealtDamage = false;
                    }
                    else
                    {
                        state = AIState.AttackActive;
                        stateTimer = 0.18f;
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
                    stateTimer = workshopId>0?1.8f:1.65f;
                    SetAttackFrame(4);
                    if (combatFX != null) combatFX.ShowVulnerableRecovery(1.55f);
                }
                break;

            case AIState.AttackActive:
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                {
                    state = AIState.AttackRecovery;
                    stateTimer = 0.58f;
                    SetAttackFrame(4);
                }
                break;

            case AIState.AttackRecovery:
                stateTimer -= Time.deltaTime;
                SetAttackFrame(4);
                if (archetype == XuEnemyType.Shield && combatFX != null)
                {
                    combatFX.ShowVulnerableRecovery(1.55f);
                }
                if (stateTimer <= 0f)
                {
                    if (combatFX != null) combatFX.ClearAllTelegraphs();
                    state = AIState.Patrol;
                    nextAttackTime = Time.time + attackCooldown;
                }
                break;
        }
    }

    private void BeginShieldChargeSequence()
    {
        if(!AllowAttack())return;
        usingSecondaryClip = false;
        state = AIState.AttackWindup;
        currentWindupDuration = workshopId>0?.90f:.72f;
        stateTimer = currentWindupDuration;
        if (useFixedChargeEndpoint)
        {
            currentChargeGoalX = facing > 0 ? fixedChargeStopXRight : fixedChargeStopXLeft;
        }
        else
        {
            currentChargeGoalX = facing > 0 ? (platformMaxX - edgeStopMargin) : (platformMinX + edgeStopMargin);
        }
        currentChargeGoalX = Mathf.Clamp(currentChargeGoalX, platformMinX + edgeStopMargin, platformMaxX - edgeStopMargin);
        SetAttackFrame(1);
    }

    static float lastWindup=-100;
    bool AllowAttack(){
        if(workshopId==0)return true;
        if(Time.time>=lastWindup&&Time.time-lastWindup<.4f)return false;
        int count=0;foreach(var mob in FindObjectsOfType<XuEnemyAgent>())
        if(!mob.IsDead&&mob.state==AIState.AttackWindup&&++count>=2)return false;
        lastWindup=Time.time;return true;
    }
    private void BeginStandardAttack(bool rangedMode)
    {
        if(!AllowAttack())return;
        usingSecondaryClip = (archetype == XuEnemyType.Hybrid && rangedMode);
        state = AIState.AttackWindup;
        currentWindupDuration = workshopId>0?(rangedMode?.7f:.45f):archetype == XuEnemyType.RangedElite ? 0.58f : 0.75f;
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
        bool firesProjectile = archetype == XuEnemyType.Ranged
            || archetype == XuEnemyType.RangedElite
            || (archetype == XuEnemyType.Hybrid && usingSecondaryClip);

        if (firesProjectile)
        {
            Vector3 spawnPos = transform.position + new Vector3(facing * 0.52f, 0.52f, 0f);
            Vector2 shootDir = new Vector2(facing, 0f);
            if (targetPlayer != null)
            {
                Vector2 aimDelta = EnemyPerceptionSensor.GetTargetCenter(targetPlayer.transform) - (Vector2)spawnPos;
                if (aimDelta.sqrMagnitude > 0.04f)
                {
                    // Aim cleanly toward Hajimi within ±22° pitch so valid shots genuinely track!
                    float clampedY = Mathf.Clamp(aimDelta.y, -Mathf.Abs(aimDelta.x) * 0.42f, Mathf.Abs(aimDelta.x) * 0.42f);
                    shootDir = new Vector2(facing * Mathf.Max(0.2f, Mathf.Abs(aimDelta.x)), clampedY).normalized;
                }
            }

            GameObject projObj = new GameObject(displayName + "_Projectile");
            projObj.transform.position = spawnPos;
            SpriteRenderer sr = projObj.AddComponent<SpriteRenderer>();
            sr.sprite = projectileSprite != null ? projectileSprite : XuEnemyGraphics.GetRingOrDiscSprite(false);
            sr.flipX = facing < 0;
            sr.sortingOrder = 32;
            XuEnemyProjectile proj = projObj.AddComponent<XuEnemyProjectile>();
            proj.velocity = shootDir * 6.4f;
            proj.groundLayer = groundMask;
            return;
        }

        if (targetPlayer != null)
        {
            Vector2 hitCenter = (Vector2)transform.position + new Vector2(facing * 0.72f, 0.46f);
            BoxCollider2D pBox = targetPlayer.GetComponent<BoxCollider2D>();
            if (pBox != null && Vector2.Distance(hitCenter, EnemyPerceptionSensor.GetTargetCenter(targetPlayer.transform)) <= 1.15f)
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
        
        if (XuEnemyAgent.Absorb != null && XuEnemyAgent.Absorb(player)) return;
        PlayerTestHealth hp = player.GetComponent<PlayerTestHealth>();
        if (hp != null) hp.TryTakeDamage(transform.position);
    }

    public override void ReceiveHit(int comboStep, int hitDamage = 1)
    {
        if (IsDead) return;

        if (IsShieldBlockingFront && targetPlayer != null)
        {
            float playerSide = targetPlayer.transform.position.x - transform.position.x;
            bool hitFromFront = (facing > 0 && playerSide >= -0.1f) || (facing < 0 && playerSide <= 0.1f);
            if (hitFromFront)
            {
                flashUntil = Time.time + 0.06f;
                if (statusLabel != null) statusLabel.text = "🛡 正面格挡!";
                return;
            }
        }

        if (targetPlayer != null && perception != null && state != AIState.AttackRecovery)
        {
            perception.ForceAggroOnHit(targetPlayer.transform, ref facing);
        }

        int finalDamage = Mathf.Max(1, hitDamage);
        if (targetPlayer != null)
        {
            
            if (BonusDamage != null) finalDamage += BonusDamage(targetPlayer);
        }

        remainingHits = Mathf.Max(0, remainingHits - finalDamage);
        flashUntil = Time.time + 0.14f;

        

        if (IsDead) CompleteEnemyDefeat(false);
    }

    public override void Push(int direction, float speed, float upSpeed, PlayerExtraActions source)
    {
        if (IsDead) return;

        if (IsShieldBlockingFront && source != null)
        {
            float playerSide = source.transform.position.x - transform.position.x;
            bool pushedFromFront = (facing > 0 && playerSide >= -0.1f) || (facing < 0 && playerSide <= 0.1f);
            if (pushedFromFront)
            {
                if (statusLabel != null) statusLabel.text = "🛡 盾牌抵挡推击";
                return;
            }
        }

        ApplyKnockbackImpulse(direction * speed, upSpeed, source, 0.55f);
    }

    public void ApplyKnockbackImpulse(float vx, float vy, PlayerExtraActions source, float stunSeconds)
    {
        if (IsDead || body == null) return;
        lastPusher = source;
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
        remainingHits = 0;
        CompleteEnemyDefeat(true);
    }

    public void TrapHit(){if(IsDead||isEliteFenced)return;if(remainingHits<=2)DefeatByEnvironment();else remainingHits-=2;}
    public override void DefeatByEnvironment()
    {
        if (IsDead) return;
        remainingHits = 0;
        CompleteEnemyDefeat(true);
    }

    private void CompleteEnemyDefeat(bool isEnvironmentKill)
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

        if(summoned)return;
        Defeated?.Invoke(this,isEnvironmentKill,workshopId==15?9:3);
        if(!autoEnergy)return;
        if (targetPlayer == null) targetPlayer = FindObjectOfType<HajimiPlayerController>();
        if (targetPlayer != null)
        {
            PlayerExtraActions extra = targetPlayer.GetComponent<PlayerExtraActions>();
            if (extra != null) extra.AddEnergy(workshopId>0?(workshopId==15?12:isEnvironmentKill?24:6):(isEnvironmentKill ? 25f : 15f));
        }
    }

    public override void ResetForTest()
    {
        base.ResetForTest(); if(overheadRoot)overheadRoot.SetActive(true);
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
