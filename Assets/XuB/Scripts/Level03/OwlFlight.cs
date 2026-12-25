using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// v1.5 Active Skill 3「夜枭滑翔」(Key 3, 25 energy, 8s CD, max 3.0s zero-gravity flight, speed cap 4 U/s, once per airborne, press 3 or take damage to cancel).
/// Displays animated S03_夜枭滑翔/滑翔羽翼 (GlideWing01..08) on Hajimi during active flight!
/// </summary>
[DefaultExecutionOrder(-100)]
public class OwlFlight : MonoBehaviour
{
    private Rigidbody2D rb;
    private HajimiPlayerController hero;
    private PlayerExtraActions moves;
    private PlayerTestHealth hp;

    private float end;
    private float next;
    private float savedGravity = 3f;
    private int lifeAtStart;
    private bool usedThisAirborne;

    private SpriteRenderer wingRenderer;
    private Sprite[] wingFrames;
    private bool hasVirtualInput;
    private Vector2 virtualInputDir;

    public bool Flying { get; private set; }
    public float CooldownRemaining { get { return Mathf.Max(0f, next - Time.time); } }
    public float FlightRemaining { get { return Flying ? Mathf.Max(0f, end - Time.time) : 0f; } }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        hero = GetComponent<HajimiPlayerController>();
        hp = GetComponent<PlayerTestHealth>();
        moves = GetComponent<PlayerExtraActions>();
        if (rb != null && rb.gravityScale > 0.1f) savedGravity = rb.gravityScale;
        EnsureWingVisual();
    }

    private void EnsureWingVisual()
    {
        if (wingRenderer != null) return;
        wingFrames = WorkshopArt.Frames("GlideWing", 8);
        Transform existing = transform.Find("OwlGlideWingsFX");
        if (existing != null) DestroyImmediate(existing.gameObject);

        GameObject wObj = new GameObject("OwlGlideWingsFX");
        wObj.transform.SetParent(transform, false);
        wObj.transform.localPosition = new Vector3(0f, 0.62f, 0f);
        wObj.transform.localScale = new Vector3(1.35f, 1.35f, 1f);
        wingRenderer = wObj.AddComponent<SpriteRenderer>();
        wingRenderer.sortingOrder = 29;
        wingRenderer.enabled = false;
    }

    public void SetVirtualFlightDirection(bool active, Vector2 dir)
    {
        hasVirtualInput = active;
        virtualInputDir = dir;
    }

    public bool Begin()
    {
        if (rb == null) Awake();
        if (Flying || usedThisAirborne || Time.time < next || !Level04SessionState.UnlockedOwlGlide) return false;
        if (hero != null && hero.IsAttacking) return false;
        if (moves != null && !moves.SpendGlide()) return false;

        usedThisAirborne = true;
        Flying = true;
        if (rb.gravityScale > 0.1f) savedGravity = rb.gravityScale;
        lifeAtStart = hp != null ? hp.CurrentLives : 9;
        rb.gravityScale = 0f;
        rb.velocity = Vector2.zero;
        end = Time.time + 3.0f;
        // v1.5 Q05-N：先乘颈饰冷却系数，再乘变身 0.5。
        float glideCd = EquipmentV15.Round2(8.0f * (1f - EquipmentV15.Current().skillCooldownPct / 100f));
        next = Time.time + glideCd * (moves != null && moves.IsSuper ? 0.5f : 1f);
        if (hero != null) hero.enabled = false;
        EnsureWingVisual();
        if (wingRenderer != null) wingRenderer.enabled = true;
        return true;
    }

    private void Update()
    {
        bool tap = Input.GetKeyDown(KeyCode.Alpha3);
        if (!Flying && hero != null && hero.IsGrounded) usedThisAirborne = false;

        bool blocked = (hp != null && hp.ControlsBlocked)
            || (moves != null && moves.BlocksController)
            || OneWayPipePortal.Busy
            || Time.timeScale == 0f
            || (Level04InteractionManager.Instance != null && Level04InteractionManager.Instance.ModalLockActive);

        if (Flying)
        {
            if (wingRenderer != null)
            {
                wingRenderer.enabled = true;
                if (wingFrames == null || wingFrames.Length == 0) wingFrames = WorkshopArt.Frames("GlideWing", 8);
                if (wingFrames != null && wingFrames.Length > 0)
                {
                    int idx = Mathf.FloorToInt(Time.time * 14f) % wingFrames.Length;
                    if (wingFrames[idx] != null) wingRenderer.sprite = wingFrames[idx];
                }
                if (hero != null && hero.spriteRenderer != null)
                    wingRenderer.flipX = hero.spriteRenderer.flipX;
            }

            if (tap || Time.time >= end || (hp != null && hp.CurrentLives < lifeAtStart) || blocked)
            {
                StopFlight();
            }
        }
        else
        {
            if (wingRenderer != null && wingRenderer.enabled) wingRenderer.enabled = false;
            if (tap && !blocked && hero != null && !hero.IsGrounded) Begin();
        }
    }

    private void FixedUpdate()
    {
        if (!Flying || rb == null) return;
        Vector2 input = hasVirtualInput
            ? virtualInputDir
            : new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        rb.velocity = Vector2.ClampMagnitude(input, 1f) * 4.0f;
        if (hero != null && hero.spriteRenderer != null && Mathf.Abs(input.x) > 0.1f)
        {
            hero.spriteRenderer.flipX = input.x < 0f;
        }
    }

    public void StopFlight()
    {
        hasVirtualInput = false;
        if (wingRenderer != null) wingRenderer.enabled = false;
        if (!Flying) return;
        Flying = false;
        if (rb != null) rb.gravityScale = savedGravity > 0.1f ? savedGravity : 3f;
        if (hero != null) hero.enabled = true;
    }

    private void OnDisable()
    {
        StopFlight();
    }
}
}
