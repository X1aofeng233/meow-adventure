using UnityEngine;
using System.Collections.Generic;

namespace CatAdventure.XuB
{
// Unity 2022.3: attach to Player (Rigidbody2D + BoxCollider2D).
// Controls movement, double jump, three-hit attacks and the landing animation.
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class HajimiPlayerController : MonoBehaviour
{
    [Header("Visual child references")]
    public Animator animator;
    public SpriteRenderer spriteRenderer;

    [Header("Movement and double jump")]
    public float moveSpeed = 5f;
    public float jumpSpeed = 10f;
    public LayerMask groundLayer;
    public float groundCheckDistance = 0.05f;

    [Header("Attack distances in world units")]
    public float attack01Distance = 0.25f;
    public float attack02Distance = 0.3f;
    public float attack03Distance = 0.4f;
    [Range(0f, 0.9f)] public float comboInputStart = 0.15f;
    public float comboEndCooldown = 0.15f;

    [Header("Combat test: attack box relative to body collider center")]
    public LayerMask enemyLayer = ~0;
    public Vector2 attackBoxOffset = new Vector2(0.65f, 0.1f);
    public Vector2 attackBoxSize = new Vector2(1f, 0.75f);

    [Header("v1.5 equipment: Q01-H attack reach multiplier (EquipmentV15)")]
    public float equipmentReachMult = 1f;

    [Header("Read only during Play")]
    [SerializeField] private bool grounded;
    [SerializeField] private int jumpsUsed;
    [SerializeField] private int attackStep;

    private Rigidbody2D body;
    private BoxCollider2D box;
    private ContactFilter2D groundFilter;
    private readonly RaycastHit2D[] groundHits = new RaycastHit2D[16];
    private readonly float[] attackDurations = new float[3];
    private readonly string[] attackStates = { "Attack01", "Attack02", "Attack03" };
    private float horizontal;
    private int facing = 1;
    private int attackFacing = 1;
    private int attackInputFacing = 1;
    private int queuedAttackFacing = 1;
    private bool jumpPressed;
    private bool attackPressed;
    private bool nextAttackQueued;
    private float attackElapsed;
    private float cooldown;
    private float landDuration;
    private float landRemaining;
    private bool groundChecked;
    private string currentState;
    private PlayerTestHealth health;
    private readonly HashSet<CombatTestDummy> hitTargets = new HashSet<CombatTestDummy>();
    private readonly Collider2D[] attackHits = new Collider2D[32];
    private ContactFilter2D attackFilter;
    private bool attackWindowActive;
    private PlayerExtraActions extraActions;
    private float segmentDuration, hitStart, hitEnd, runBoostUntil;
    private int segmentDamage = 1;
    public bool IsGrounded { get { return grounded; } }
    public bool IsAttacking { get { return attackStep > 0; } }
    public int Facing { get { return facing; } }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        box = GetComponent<BoxCollider2D>();
        health = GetComponent<PlayerTestHealth>();
        extraActions = GetComponent<PlayerExtraActions>();
        attackFilter = new ContactFilter2D();
        attackFilter.SetLayerMask(enemyLayer);
        attackFilter.useTriggers = true;
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (animator == null || spriteRenderer == null || animator.runtimeAnimatorController == null)
        {
            Debug.LogError("Assign the Visual Animator, SpriteRenderer and Animator Controller.", this);
            enabled = false;
            return;
        }
        if (groundLayer.value == 0)
        {
            Debug.LogError("Ground Layer is Nothing. Create and select the Ground layer.", this);
            enabled = false;
            return;
        }
        string[] required = { "Idle", "Run", "Jump", "DoubleJump", "Fall", "Land", "Attack01", "Attack02", "Attack03" };
        foreach (string state in required)
        {
            if (!animator.HasState(0, Animator.StringToHash("Base Layer." + state)))
            {
                Debug.LogError("Missing Animator state: Base Layer." + state, this);
                enabled = false;
                return;
            }
        }
        for (int i = 0; i < attackStates.Length; i++)
        {
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip.name == attackStates[i]) attackDurations[i] = clip.length;
            }
            if (attackDurations[i] <= 0f)
            {
                Debug.LogError("Missing or empty AnimationClip: " + attackStates[i], this);
                enabled = false;
                return;
            }
        }
        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
        {
            if (clip.name == "Land") landDuration = clip.length;
        }
        if (landDuration <= 0f)
        {
            Debug.LogError("Missing or empty AnimationClip: Land", this);
            enabled = false;
            return;
        }
        animator.applyRootMotion = false;
        animator.speed = 1f;
        groundFilter = new ContactFilter2D();
        groundFilter.SetLayerMask(groundLayer);
        groundFilter.useTriggers = false;
    }

    private void Update()
    {
        if ((health != null && health.ControlsBlocked) || (extraActions != null && extraActions.BlocksController))
        {
            horizontal = 0f;
            jumpPressed = false;
            attackPressed = false;
            return;
        }
        horizontal = (Input.GetKey(KeyCode.D) ? 1f : 0f)
                   - (Input.GetKey(KeyCode.A) ? 1f : 0f);
        // Latch presses until the next physics step; holding J is not another press.
        if (Input.GetKeyDown(KeyCode.Space)) jumpPressed = true;
        if (Input.GetKeyDown(KeyCode.J))
        {
            attackPressed = true;
            // Preserve a quick A/D + J tap until the physics step consumes it.
            attackInputFacing = horizontal != 0f ? (horizontal > 0f ? 1 : -1) : facing;
        }
    }

    private void FixedUpdate()
    {
        attackWindowActive = false;
        if ((health != null && health.ControlsBlocked) || (extraActions != null && extraActions.BlocksController))
        {
            if (health != null && health.IsDead) body.velocity = new Vector2(0f, body.velocity.y);
            return;
        }
        bool wasGrounded = grounded;
        bool usedDoubleJump = jumpsUsed >= 2;
        var gear = EquipmentV15.Current();
        CheckGround();
        bool justLanded = groundChecked && !wasGrounded && grounded;
        groundChecked = true;
        landRemaining = Mathf.Max(0f, landRemaining - Time.fixedDeltaTime);
        if (justLanded)
        {
            if (usedDoubleJump && gear.setQ02) runBoostUntil = Time.time + gear.setQ02RunSpeedSeconds;
            if (attackStep == 0) landRemaining = EquipmentV15.BaseLandRecovery * (1f - gear.landRecoveryPct / 100f);
        }
        if (!grounded || horizontal != 0f) landRemaining = 0f;
        cooldown = Mathf.Max(0f, cooldown - Time.fixedDeltaTime);

        if (attackStep == 0)
        {
            if (horizontal != 0f)
            {
                facing = horizontal > 0f ? 1 : -1;
                spriteRenderer.flipX = facing < 0;
            }
            if (jumpPressed && jumpsUsed < 2)
            {
                landRemaining = 0f;
                jumpsUsed++;
                body.velocity = new Vector2(body.velocity.x, jumpSpeed);
                grounded = false;
                PlayState(jumpsUsed == 1 ? "Jump" : "DoubleJump", true);
            }
            // This first version uses ground attacks only.
            if (attackPressed && grounded && cooldown <= 0f) BeginAttack(1);
        }
        else if (attackPressed && attackStep < 3
                 && attackElapsed >= segmentDuration * comboInputStart
                 && attackElapsed < segmentDuration)
        {
            nextAttackQueued = true;
            queuedAttackFacing = attackInputFacing;
        }

        if (attackStep > 0)
        {
            TickAttack();
        }
        else
        {
            float multiplier = extraActions != null ? extraActions.MoveMultiplier : 1f;
            if (Time.time < runBoostUntil) multiplier *= 1f + gear.setQ02RunSpeedPct / 100f;
            float targetSpeed = horizontal * Mathf.Min(7.8f, moveSpeed * multiplier);
            float accel = grounded ? (horizontal == 0f ? 50f : EquipmentV15.BaseGroundAccel * (1f + gear.groundAccelPct / 100f))
                                   : EquipmentV15.BaseAirAccel * (1f + gear.airAccelPct / 100f);
            body.velocity = new Vector2(Mathf.MoveTowards(body.velocity.x, targetSpeed, accel * Time.fixedDeltaTime), body.velocity.y);
        }

        if (attackStep == 0)
        {
            if (!grounded)
                PlayState(body.velocity.y > 0.05f ? (jumpsUsed == 2 ? "DoubleJump" : "Jump") : "Fall");
            else if (landRemaining > 0f)
                PlayState("Land", justLanded);
            else
                PlayState(Mathf.Abs(horizontal) > 0f ? "Run" : "Idle");
        }
        jumpPressed = false;
        attackPressed = false;
    }

    private void CheckGround()
    {
        grounded = false;
        // Do not reset jump count while the collider is still close to the floor on takeoff.
        if (body.velocity.y <= 0.05f)
        {
            int count = box.Cast(Vector2.down, groundFilter, groundHits, groundCheckDistance);
            for (int i = 0; i < count; i++)
            {
                if (groundHits[i].normal.y > 0.65f)
                {
                    grounded = true;
                    break;
                }
            }
        }
        if (grounded) jumpsUsed = 0;
        else if (jumpsUsed == 0) jumpsUsed = 1; // Walking off an edge leaves one air jump.
    }

    private void BeginAttack(int step)
    {
        hitTargets.Clear();
        landRemaining = 0f;
        // Re-evaluate every segment: held movement wins, then the buffered J direction.
        // Keep this segment's sprite, hit box and lunge on the same locked direction.
        int bufferedFacing = step == 1 ? attackInputFacing : queuedAttackFacing;
        attackFacing = horizontal != 0f ? (horizontal > 0f ? 1 : -1) : bufferedFacing;
        facing = attackFacing;
        attackStep = step;
        attackElapsed = 0f;
        segmentDuration = attackDurations[step - 1];
        segmentDamage = extraActions != null ? extraActions.AttackDamage : 1;
        if (extraActions != null && extraActions.IsSuper)
            segmentDuration = GetAnimationDuration("SuperAttack", segmentDuration);
        var gear = EquipmentV15.Current();
        hitStart = EquipmentV15.BaseJStartup[step - 1] * (1f - gear.jStartupPct / 100f);
        hitEnd = hitStart + segmentDuration / 3f;
        segmentDuration = hitEnd + EquipmentV15.BaseJRecovery * (1f - gear.jRecoveryPct / 100f);
        nextAttackQueued = false;
        spriteRenderer.flipX = attackFacing < 0;
        PlayState(attackStates[step - 1], true);
    }

    private void TickAttack()
    {
        float duration = segmentDuration;
        if (attackElapsed >= duration)
        {
            if (nextAttackQueued && attackStep < 3)
            {
                BeginAttack(attackStep + 1);
                duration = segmentDuration;
            }
            else
            {
                attackStep = 0;
                nextAttackQueued = false;
                cooldown = comboEndCooldown;
                body.velocity = new Vector2(0f, body.velocity.y);
                return;
            }
        }

        // Lunge during frames around the claw swing (20%-65% of this clip).
        // Integrate the overlap with this physics step to keep distance consistent.
        float start = hitStart * 0.6f;
        float end = hitEnd;
        float nextTime = Mathf.Min(attackElapsed + Time.fixedDeltaTime, duration);
        // Frames 3-4 of the six-frame swing. Scan throughout the active window.
        attackWindowActive = nextTime >= hitStart && attackElapsed < hitEnd;
        if (attackWindowActive) CheckAttackHits();
        float overlap = Mathf.Max(0f, Mathf.Min(nextTime, end) - Mathf.Max(attackElapsed, start));
        float distance = attackStep == 1 ? attack01Distance
                       : attackStep == 2 ? attack02Distance : attack03Distance;
        float speed = Mathf.Max(0f, distance) * overlap / ((end - start) * Time.fixedDeltaTime);
        body.velocity = new Vector2(attackFacing * speed, body.velocity.y);
        attackElapsed = nextTime;
    }

    private void PlayState(string state, bool restart = false)
    {
        if (extraActions != null && extraActions.IsSuper)
        {
            if (state == "Idle") state = "SuperIdle";
            else if (state == "Attack01" || state == "Attack02" || state == "Attack03") state = "SuperAttack";
        }
        if (!restart && currentState == state) return;
        currentState = state;
        animator.Play("Base Layer." + state, 0, 0f);
    }

    private Vector2 AttackCenter()
    {
        Vector2 center = box != null ? (Vector2)box.bounds.center : (Vector2)transform.position;
        int direction = attackStep > 0 ? attackFacing : facing;
        return center + new Vector2(attackBoxOffset.x * equipmentReachMult * direction, attackBoxOffset.y);
    }

    private void CheckAttackHits()
    {
        attackFilter.SetLayerMask(enemyLayer);
        Vector2 hitSize = new Vector2(attackBoxSize.x * equipmentReachMult, attackBoxSize.y);
        int count = Physics2D.OverlapBox(AttackCenter(), hitSize, 0f, attackFilter, attackHits);
        for (int i = 0; i < count; i++)
        {
            CombatTestDummy target = attackHits[i].GetComponentInParent<CombatTestDummy>();
            if (target == null || target.IsDead || hitTargets.Contains(target)) continue;
            // Ground-layer walls block attacks across the wall.
            if (Physics2D.Linecast(box.bounds.center, attackHits[i].bounds.center, groundLayer).collider != null) continue;
            hitTargets.Add(target);
            target.ReceiveHit(attackStep, segmentDamage);
        }
    }

    public void InterruptForDamage()
    {
        if (extraActions != null) extraActions.CancelForDamage();
        ResetTestActions();
        if (animator == null || animator.runtimeAnimatorController == null) return;
        bool hasHurt = animator.HasState(0, Animator.StringToHash("Base Layer.Hurt"));
        PlayState(hasHurt ? "Hurt" : "Idle", true);
    }

    public void ResetTestActions()
    {
        horizontal = 0f;
        jumpPressed = false;
        attackPressed = false;
        nextAttackQueued = false;
        attackInputFacing = facing;
        queuedAttackFacing = facing;
        attackStep = 0;
        attackElapsed = 0f;
        landRemaining = 0f;
        cooldown = 0f;
        jumpsUsed = 0;
        grounded = false;
        groundChecked = false;
        attackWindowActive = false;
        hitTargets.Clear();
        currentState = null;
    }

    public float GetAnimationDuration(string state, float fallback = 0f)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return fallback;
        if (!animator.HasState(0, Animator.StringToHash("Base Layer." + state))) return fallback;
        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            if (clip.name == state) return clip.length;
        return fallback;
    }

    public void PlayExtraAnimation(string state)
    {
        PlayState(state, true);
    }

    private void OnDrawGizmosSelected()
    {
        if (box == null) box = GetComponent<BoxCollider2D>();
        Gizmos.color = attackWindowActive ? Color.red : Color.yellow;
        Gizmos.DrawWireCube(AttackCenter(), new Vector3(attackBoxSize.x, attackBoxSize.y, 0f));
    }

    private void OnDisable()
    {
        jumpPressed = false;
        attackPressed = false;
        nextAttackQueued = false;
        attackStep = 0;
        landRemaining = 0f;
        groundChecked = false;
        currentState = null;
        if (body != null) body.velocity = new Vector2(0f, body.velocity.y);
    }
}
}
