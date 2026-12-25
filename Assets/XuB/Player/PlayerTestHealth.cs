using UnityEngine;

namespace CatAdventure.XuB
{
// Test HUD/reset helper. Every valid damage event always removes exactly one life.
[RequireComponent(typeof(Rigidbody2D), typeof(HajimiPlayerController))]
public class PlayerTestHealth : MonoBehaviour
{
    public const int MaxLives = 9;
    [Min(0.1f)] public float invincibilitySeconds = 1f;
    [Min(0.05f)] public float hurtLockSeconds = 0.3f;
    public float knockbackSpeed = 3f;
    public float knockbackUpSpeed = 3f;
    public bool showTestHud = true;
    public bool enableTestResetKey = true;
    [SerializeField] private int currentLives = MaxLives;
    private Rigidbody2D body;
    private HajimiPlayerController controller;
    private SpriteRenderer visual;
    private Color originalColor;
    private Vector2 startPosition;
    private float invincibleUntil;
    private float hurtUntil;
    private PlayerExtraActions extraActions;
    public Vector2 StartPosition { get { return startPosition; } }
    public bool IsDead { get { return currentLives <= 0; } }
    public bool ControlsBlocked { get { return IsDead || Time.time < hurtUntil; } }
    public int CurrentLives { get { return currentLives; } }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        controller = GetComponent<HajimiPlayerController>();
        extraActions = GetComponent<PlayerExtraActions>();
        visual = GetComponentInChildren<SpriteRenderer>();
        if (visual != null) originalColor = visual.color;
        startPosition = body.position;
        currentLives = MaxLives;
    }

    public void PipeProtection(){invincibleUntil=Mathf.Max(invincibleUntil,Time.time+.25f);}
    public bool TryTakeDamage(Vector2 sourcePosition)
    {
        if (OneWayPipePortal.Busy || IsDead || Time.time < invincibleUntil
            || (extraActions != null && (extraActions.IsPitSequence || extraActions.HasRollProtection))) return false;
        currentLives--;
        hurtUntil = Time.time + hurtLockSeconds;
        invincibleUntil = Time.time + Mathf.Max(invincibilitySeconds, hurtLockSeconds);
        controller.InterruptForDamage();
        float direction = body.worldCenterOfMass.x >= sourcePosition.x ? 1f : -1f;
        body.velocity = new Vector2(direction * knockbackSpeed, knockbackUpSpeed);
        Debug.Log("Hajimi damaged: " + currentLives + "/9 lives remaining.", this);
        if (IsDead) Debug.Log(enableTestResetKey ? "TEST: Hajimi defeated. Press R to reset." : "Hajimi defeated.", this);
        return true;
    }

    private void Update()
    {
        if (enableTestResetKey && Input.GetKeyDown(KeyCode.R)) ResetCombatTest();
        if (visual == null) return;
        Color color = IsDead ? Color.gray : originalColor;
        if (!IsDead && extraActions != null && extraActions.IsSuper) color = new Color(1f, 0.85f, 0.45f, originalColor.a);
        if (!IsDead && Time.time < invincibleUntil)
            color.a = Mathf.FloorToInt(Time.time * 14f) % 2 == 0 ? 0.3f : originalColor.a;
        visual.color = color;
    }

    public void ResetCombatTest()
    {
        if (extraActions != null) extraActions.ResetAll();
        currentLives = MaxLives;
        hurtUntil = 0f;
        invincibleUntil = Time.time + 0.5f;
        controller.ResetTestActions();
        body.position = extraActions != null ? extraActions.SpawnPosition : startPosition;
        body.velocity = Vector2.zero;
        body.angularVelocity = 0f;
        foreach (CombatTestDummy target in FindObjectsOfType<CombatTestDummy>()) target.ResetForTest();
        Debug.Log("Combat test reset: 9/9 lives; targets restored.", this);
    }

    public void TakeFallDamage()
    {
        if (IsDead) return;
        currentLives--;
        hurtUntil = 0f;
        invincibleUntil = 0f;
        Debug.Log("Pit damage: " + currentLives + "/9 lives. Return only if still alive.", this);
    }

    public void CompletePitReturn()
    {
        hurtUntil = 0f;
        invincibleUntil = Time.time + invincibilitySeconds;
    }

    private void OnGUI()
    {
        if (!showTestHud) return;
        Color oldColor = GUI.color;
        GUI.Box(new Rect(12, 12, 330, 112), GUIContent.none);
        GUI.Label(new Rect(24, 18, 300, 24), "HP: " + currentLives + " / 9" + (enableTestResetKey ? "    |    R: Reset test" : ""));
        for (int i = 0; i < MaxLives; i++)
        {
            GUI.color = i < currentLives ? new Color(1f, 0.4f, 0.25f) : Color.gray;
            GUI.DrawTexture(new Rect(24 + i * 32, 48, 26, 22), Texture2D.whiteTexture);
        }
        GUI.color = oldColor;
        GUI.Label(new Rect(24, 80, 300, 30), IsDead ? (enableTestResetKey ? "DEFEATED - press R" : "DEFEATED") : "A/D move | Space jump | J attack");
    }

    private void OnDisable()
    {
        if (visual != null) visual.color = originalColor;
    }
}
}
