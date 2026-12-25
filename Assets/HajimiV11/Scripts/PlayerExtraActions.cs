using UnityEngine;
using System.Collections.Generic;

// Independent action lock for kick, pit recovery and the 15-second super form.
[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(HajimiPlayerController), typeof(PlayerTestHealth))]
public class PlayerExtraActions : MonoBehaviour
{
    public const float SuperDuration = SuperCatState.Duration;
    public const float MaxEnergy = SuperCatState.MaximumEnergy;
    [Header("K: push, without ordinary attack damage")]
    public float pushSpeed = 6f;
    public float pushUpSpeed = 1.5f;
    public float kickCooldown = 0.35f;
    [Header("Shift: ground roll, invincible for the whole action")]
    [Min(0.1f)] public float rollDistance = 1.5f;
    [Min(0f)] public float rollCooldown = 0.5f;
    [Header("Pit recovery")]
    public Transform spawnPoint;
    public float fallBelowY = -6f;
    [Header("Super form test values")]
    public float superMoveMultiplier = 1.4f;
    [Min(1)] public int superAttackDamage = 2;
    public bool enableTestEnergyKey = true;
    private enum Action { None, Kick, Transform, PitDisappear, SafeReturn, DeadPit, Roll }
    [SerializeField] private Action action;
    private HajimiPlayerController controller;
    private PlayerTestHealth health;
    private Rigidbody2D body;
    private BoxCollider2D box;
    private SpriteRenderer visual;
    private Vector2 initialPosition;
    private bool initialSimulated;
    private bool initialVisible;
    private bool ready;
    private readonly SuperCatState form = new SuperCatState();
    private float elapsed;
    private float actionDuration;
    private float nextKickTime;
    private float nextRollTime;
    private int actionFacing;
    private readonly HashSet<CombatTestDummy> pushed = new HashSet<CombatTestDummy>();
    private readonly HashSet<string> missingWarnings = new HashSet<string>();
    private readonly Collider2D[] hits = new Collider2D[32];
    public bool IsSuper { get { return form.Active; } }
    public bool IsRolling { get { return action == Action.Roll; } }
    public bool IsPitSequence { get { return action == Action.PitDisappear || action == Action.SafeReturn || action == Action.DeadPit; } }
    public bool BlocksController { get { return action != Action.None; } }
    public float MoveMultiplier { get { return form.Active ? Mathf.Max(1f, superMoveMultiplier) : 1f; } }
    public int AttackDamage { get { return form.Active ? Mathf.Max(1, superAttackDamage) : 1; } }
    public Vector2 SpawnPosition { get { return spawnPoint != null ? (Vector2)spawnPoint.position : initialPosition; } }

    private void Start()
    {
        controller = GetComponent<HajimiPlayerController>();
        health = GetComponent<PlayerTestHealth>();
        body = GetComponent<Rigidbody2D>();
        box = GetComponent<BoxCollider2D>();
        visual = controller.spriteRenderer;
        initialPosition = health.StartPosition;
        initialSimulated = body.simulated;
        initialVisible = visual == null || visual.enabled;
        ready = true;
    }

    private void Update()
    {
        if (!ready) return;
        form.Tick(Time.deltaTime);
        if (health.IsDead) EndSuper();
        if (!health.IsDead && !IsPitSequence && body.position.y < fallBelowY) BeginFall();
        if (action != Action.None) TickAction();
        if (health.IsDead || IsPitSequence) return;
        if (enableTestEnergyKey && Input.GetKeyDown(KeyCode.T)) AddEnergy(MaxEnergy);
        if (health.ControlsBlocked || BlocksController || !controller.enabled) return;
        // A roll may cancel a normal combo. Other extra actions keep their action lock.
        if ((Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift))
            && controller.IsGrounded && Time.time >= nextRollTime)
        {
            if (!RequireAnimation("Roll")) return;
            actionFacing = controller.Facing;
            nextRollTime = Time.time + controller.GetAnimationDuration("Roll") + Mathf.Max(0f, rollCooldown);
            BeginAction(Action.Roll, "Roll");
            return;
        }
        if (controller.IsAttacking) return;
        if (Input.GetKeyDown(KeyCode.K) && controller.IsGrounded && Time.time >= nextKickTime)
        {
            if (!RequireAnimation("Kick")) return;
            actionFacing = controller.Facing;
            pushed.Clear();
            nextKickTime = Time.time + controller.GetAnimationDuration("Kick") + kickCooldown;
            BeginAction(Action.Kick, "Kick");
        }
        else if (Input.GetKeyDown(KeyCode.F) && !form.Active && form.Energy >= MaxEnergy)
        {
            if (!RequireAnimation("SuperTransform") || !RequireAnimation("SuperIdle") || !RequireAnimation("SuperAttack")) return;
            form.TryActivate();
            BeginAction(Action.Transform, "SuperTransform");
        }
    }

    private void FixedUpdate()
    {
        if (ready && action == Action.Roll)
        {
            float step = Mathf.Min(Time.fixedDeltaTime, Mathf.Max(0f, actionDuration - elapsed));
            float speed = Mathf.Max(0f, rollDistance) * step / (actionDuration * Time.fixedDeltaTime);
            body.velocity = new Vector2(actionFacing * speed, body.velocity.y);
            elapsed += step;
            return;
        }
        if (ready && (action == Action.Kick || action == Action.Transform))
            body.velocity = new Vector2(0f, body.velocity.y);
    }

    private bool RequireAnimation(string state)
    {
        if (controller.GetAnimationDuration(state) > 0f) return true;
        if (missingWarnings.Add(state)) Debug.LogWarning("Create animation clip AND Animator state: " + state + " (Base Layer).", this);
        return false;
    }

    private void BeginAction(Action next, string animation)
    {
        controller.ResetTestActions();
        action = next;
        elapsed = 0f;
        actionDuration = controller.GetAnimationDuration(animation);
        controller.PlayExtraAnimation(animation);
    }

    private void TickAction()
    {
        if (action == Action.DeadPit) return;
        // Roll time advances with physics so its movement and damage protection end together.
        if (action == Action.Roll)
        {
            if (elapsed < actionDuration) return;
            body.velocity = new Vector2(0f, body.velocity.y);
            action = Action.None;
            controller.ResetTestActions();
            return;
        }
        float previous = elapsed;
        elapsed += Time.deltaTime;
        if (action == Action.Kick && elapsed >= actionDuration * 0.45f && previous < actionDuration * 0.8f) CheckKick();
        if (elapsed < actionDuration) return;
        if (action == Action.PitDisappear)
        {
            if (health.IsDead)
            {
                action = Action.DeadPit;
                if (visual != null) visual.enabled = false;
                return;
            }
            Vector2 spawn = SpawnPosition;
            body.position = spawn;
            transform.position = new Vector3(spawn.x, spawn.y, transform.position.z);
            Physics2D.SyncTransforms();
            if (visual != null) visual.enabled = initialVisible;
            BeginAction(Action.SafeReturn, "SafeReturn");
            return;
        }
        if (action == Action.SafeReturn)
        {
            body.simulated = initialSimulated;
            body.velocity = Vector2.zero;
            foreach (CombatTestDummy target in FindObjectsOfType<CombatTestDummy>()) target.RefreshPlayerCollisionRules();
            health.CompletePitReturn();
        }
        action = Action.None;
        controller.ResetTestActions();
    }

    private void CheckKick()
    {
        Vector2 center = (Vector2)box.bounds.center + new Vector2(controller.attackBoxOffset.x * actionFacing, controller.attackBoxOffset.y);
        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(controller.enemyLayer);
        filter.useTriggers = true;
        int count = Physics2D.OverlapBox(center, controller.attackBoxSize, 0f, filter, hits);
        for (int i = 0; i < count; i++)
        {
            CombatTestDummy target = hits[i].GetComponentInParent<CombatTestDummy>();
            if (target == null || target.IsDead || pushed.Contains(target)) continue;
            if (Physics2D.Linecast(box.bounds.center, hits[i].bounds.center, controller.groundLayer).collider != null) continue;
            pushed.Add(target);
            target.Push(actionFacing, pushSpeed, pushUpSpeed, this);
        }
    }

    public void BeginFall()
    {
        if (!ready || health.IsDead || IsPitSequence) return;
        if (!RequireAnimation("PitDisappear") || !RequireAnimation("SafeReturn")) return;
        controller.ResetTestActions();
        body.velocity = Vector2.zero;
        body.simulated = false; // Hold position while playing the disappearance/return clips.
        health.TakeFallDamage(); // Falls always cost one life, even during hit invincibility.
        BeginAction(Action.PitDisappear, "PitDisappear");
    }

    public void AddEnergy(float amount)
    {
        if (health != null && health.IsDead) return;
        form.AddEnergy(amount);
    }

    private void EndSuper()
    {
        form.Reset();
    }

    public void CancelForDamage()
    {
        if (!ready || IsPitSequence) return;
        action = Action.None;
        pushed.Clear();
    }

    public void ResetAll()
    {
        if (!ready) return;
        action = Action.None;
        elapsed = 0f;
        nextKickTime = 0f;
        nextRollTime = 0f;
        pushed.Clear();
        EndSuper();
        body.simulated = initialSimulated;
        if (visual != null) visual.enabled = initialVisible;
        controller.ResetTestActions();
    }

    private void OnGUI()
    {
        if (!ready || !health.showTestHud) return;
        GUI.Box(new Rect(12, 132, 390, 106), GUIContent.none);
        GUI.Label(new Rect(24, 138, 370, 24), form.Active ? "SUPER: " + form.Remaining.ToString("F1") + " / 15 s" : "Energy: " + form.Energy.ToString("F0") + " / 100");
        GUI.Label(new Rect(24, 166, 370, 30), enableTestEnergyKey ? "K push | T fill energy (TEST) | F transform" : "K push | F transform at full energy");
        GUI.Label(new Rect(24, 198, 370, 24), "Shift: roll | Cooldown: " + Mathf.Max(0f, nextRollTime - Time.time).ToString("F1") + " s");
    }

    private void OnDisable() { ResetAll(); }
}
