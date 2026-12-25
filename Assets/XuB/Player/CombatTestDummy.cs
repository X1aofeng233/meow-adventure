using UnityEngine;

namespace CatAdventure.XuB
{
// Stationary target for the combat test, not the final enemy AI.
public class CombatTestDummy : MonoBehaviour
{
    [Min(1)] public int hitsToDefeat = 3;
    public SpriteRenderer visual;
    [SerializeField] protected int remainingHits;
    protected Collider2D[] colliders;
    protected bool[] originalColliderStates;
    protected Color originalColor;
    protected bool originalVisible;
    protected float flashUntil;
    protected Vector3 startPosition;
    protected bool initialized;
    protected Rigidbody2D body;
    public float pushSlowdown = 12f;
    public float fallBelowY = -6f;
    protected PlayerExtraActions lastPusher;
    protected float environmentCreditUntil;
    public virtual bool IsDead { get { return initialized && remainingHits <= 0; } }
    public int RemainingHits { get { return remainingHits; } }

    protected virtual void Awake()
    {
        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
        colliders = GetComponentsInChildren<Collider2D>();
        originalColliderStates = new bool[colliders.Length];
        for (int i = 0; i < colliders.Length; i++) originalColliderStates[i] = colliders[i].enabled;
        if (visual != null) { originalColor = visual.color; originalVisible = visual.enabled; }
        startPosition = transform.position;
        body = GetComponent<Rigidbody2D>();
        initialized = true;
        ResetForTest();
    }

    protected bool pendingHalfGraze;
    public virtual void ReceiveGraze(float damage)
    {
        if (IsDead || damage <= 0f) return;
        if (damage < 1f)
        {
            pendingHalfGraze = !pendingHalfGraze;
            if (pendingHalfGraze) return;
        }
        ReceiveHit(0, 1);
    }

    public virtual void ReceiveHit(int comboStep, int hitDamage = 1)
    {
        if (IsDead) return;
        remainingHits = Mathf.Max(0, remainingHits - Mathf.Max(1, hitDamage));
        flashUntil = Time.time + 0.12f;
        Debug.Log(name + " hit by Attack0" + comboStep + "; remaining hits: " + remainingHits, this);
        if (IsDead)
        {
            if (body != null) { body.velocity = Vector2.zero; body.simulated = false; }
            foreach (Collider2D item in colliders) item.enabled = false;
            if (visual != null) visual.enabled = false;
            Debug.Log(name + " defeated. Press R to reset the combat test.", this);
        }
    }

    protected virtual void Update()
    {
        if (!IsDead && transform.position.y < fallBelowY) DefeatByEnvironment();
        if (visual != null && !IsDead)
            visual.color = Time.time < flashUntil ? Color.red : originalColor;
    }

    public virtual void ResetForTest()
    {
        if (!initialized) return;
        pendingHalfGraze = false;
        remainingHits = Mathf.Max(1, hitsToDefeat);
        flashUntil = 0f;
        transform.position = startPosition;
        if (body != null) { body.simulated = true; body.position = startPosition; body.velocity = Vector2.zero; body.angularVelocity = 0f; }
        lastPusher = null;
        for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = originalColliderStates[i];
        if (visual != null) { visual.enabled = originalVisible; visual.color = originalColor; }
        IgnorePlayerCollisions();
    }

    protected virtual void Start() { IgnorePlayerCollisions(); }

    public void RefreshPlayerCollisionRules() { IgnorePlayerCollisions(); }

    protected void IgnorePlayerCollisions()
    {
        foreach (HajimiPlayerController player in FindObjectsOfType<HajimiPlayerController>())
            foreach (Collider2D playerCollider in player.GetComponentsInChildren<Collider2D>())
                foreach (Collider2D item in colliders)
                    if (item.enabled && playerCollider.enabled) Physics2D.IgnoreCollision(item, playerCollider, true);
    }

    protected virtual void FixedUpdate()
    {
        if (body != null && !IsDead)
            body.velocity = new Vector2(Mathf.MoveTowards(body.velocity.x, 0f, pushSlowdown * Time.fixedDeltaTime), body.velocity.y);
    }

    public virtual void Push(int direction, float speed, float upSpeed, PlayerExtraActions source)
    {
        if (IsDead) return;
        if (body == null || body.bodyType != RigidbodyType2D.Dynamic)
        {
            Debug.LogWarning(name + ": pushing needs a Dynamic Rigidbody2D and a non-trigger body collider.", this);
            return;
        }
        bool hasSolid = false;
        foreach (Collider2D item in colliders) if (item.enabled && !item.isTrigger) hasSolid = true;
        if (!hasSolid) { Debug.LogWarning(name + ": turn off Is Trigger on the body collider to stand on floors.", this); return; }
        lastPusher = source;
        environmentCreditUntil = Time.time + 8f;
        body.velocity = new Vector2(direction * speed, upSpeed);
        flashUntil = Time.time + 0.12f;
    }

    public virtual void DefeatByEnvironment()
    {
        if (IsDead) return;
        remainingHits = 0;
        foreach (Collider2D item in colliders) item.enabled = false;
        if (visual != null) visual.enabled = false;
        if (body != null) { body.velocity = Vector2.zero; body.simulated = false; }
        if (lastPusher != null && Time.time <= environmentCreditUntil) lastPusher.AddEnergy(20f);
        Debug.Log(name + " defeated by a pit. Environment energy: 20 (test value).", this);
    }
}
}
