using UnityEngine;

/// <summary>
/// Cross-level universal Combat Windup Telegraph & Vulnerable Recovery / Stun FX enhancer:
/// 1. Windup Visuals (加强前摇视觉):
///    - Animated 6-frame flash burst (`00_跨关通用/独立特效/通用_预警`) at head/weapon anchor.
///    - Squash-and-Stretch crouch deformation + high-contrast warning tint pulse.
///    - Ground danger zone strip / ranged aim laser line showing impending attack reach!
/// 2. Vulnerable Recovery / Trap Stun Visuals (配合陷阱加长后摇破绽):
///    - Dual orbiting golden stun stars + pulsing floor vulnerability halo so players clearly read counterattack windows.
/// </summary>
public class XuAttackFX : MonoBehaviour
{
    public Transform spriteVisualTransform;
    public SpriteRenderer targetSpriteRenderer;
    public Vector2 flashAnchorOffset = new Vector2(0.15f, 1.05f);
    public Vector2 stunStarCenterOffset = new Vector2(0f, 1.25f);

    private Sprite[] warningFlashFrames;
    private GameObject flashObj;
    private SpriteRenderer flashRenderer;

    private GameObject groundDangerBar;
    private SpriteRenderer groundDangerSr;

    private GameObject stunRoot;
    private Transform starA;
    private Transform starB;
    private SpriteRenderer floorVulnRing;

    private bool windupActive;
    private float windupElapsed;
    private float windupTotal = 0.6f;

    private bool stunActive;
    private float stunElapsed;
    private Vector3 baseVisualScale = Vector3.one;
    private bool scaleCached;

    private void Awake()
    {
        EnsureFXObjects();
    }

    public void EnsureFXObjects()
    {
        if (!scaleCached && spriteVisualTransform != null)
        {
            baseVisualScale = spriteVisualTransform.localScale;
            scaleCached = true;
        }

        if (warningFlashFrames == null || warningFlashFrames.Length == 0)
        {
            warningFlashFrames = XuEnemyGraphics.LoadSequentialFrames(
                "00_跨关通用/独立特效/通用_预警/逐帧",
                new[] { "01_出现", "02_展开", "03_展开", "04_展开", "05_展开", "06_结束" });
        }

        if (flashObj == null)
        {
            Transform old = transform.Find("FX_WindupSpark");
            if (old != null) DestroyImmediate(old.gameObject);
            flashObj = new GameObject("FX_WindupSpark");
            flashObj.transform.SetParent(transform, false);
            flashRenderer = flashObj.AddComponent<SpriteRenderer>();
            flashRenderer.sortingOrder = 52;
            flashObj.transform.localScale = new Vector3(1.35f, 1.35f, 1f);
            flashObj.SetActive(false);
        }

        if (groundDangerBar == null)
        {
            Transform old = transform.Find("FX_GroundDangerZone");
            if (old != null) DestroyImmediate(old.gameObject);
            groundDangerBar = new GameObject("FX_GroundDangerZone");
            groundDangerBar.transform.SetParent(transform, false);
            groundDangerSr = groundDangerBar.AddComponent<SpriteRenderer>();
            groundDangerSr.sprite = XuEnemyGraphics.GetWhiteSquare();
            groundDangerSr.color = new Color(1f, 0.24f, 0.20f, 0.55f);
            groundDangerSr.sortingOrder = 17;
            groundDangerBar.SetActive(false);
        }

        if (stunRoot == null)
        {
            Transform old = transform.Find("FX_VulnerableStun");
            if (old != null) DestroyImmediate(old.gameObject);
            stunRoot = new GameObject("FX_VulnerableStun");
            stunRoot.transform.SetParent(transform, false);

            starA = CreateOrbitStar(stunRoot.transform, "StarA", new Color(1f, 0.90f, 0.25f, 1f));
            starB = CreateOrbitStar(stunRoot.transform, "StarB", new Color(0.45f, 0.96f, 1f, 1f));

            GameObject ringObj = new GameObject("VulnFloorHalo");
            ringObj.transform.SetParent(stunRoot.transform, false);
            ringObj.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            ringObj.transform.localScale = new Vector3(1.8f, 0.28f, 1f);
            floorVulnRing = ringObj.AddComponent<SpriteRenderer>();
            floorVulnRing.sprite = XuEnemyGraphics.GetRingOrDiscSprite(true);
            floorVulnRing.color = new Color(1f, 0.88f, 0.25f, 0.72f);
            floorVulnRing.sortingOrder = 16;

            stunRoot.SetActive(false);
        }
    }

    private static Transform CreateOrbitStar(Transform parent, string name, Color col)
    {
        GameObject s = new GameObject(name);
        s.transform.SetParent(parent, false);
        SpriteRenderer sr = s.AddComponent<SpriteRenderer>();
        Sprite warnSp = XuEnemyGraphics.LoadSprite("00_跨关通用/独立特效/通用_预警/逐帧/03_展开");
        sr.sprite = warnSp != null ? warnSp : XuEnemyGraphics.GetRingOrDiscSprite(false);
        sr.color = col;
        sr.sortingOrder = 54;
        s.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
        return s.transform;
    }

    /// <summary>
    /// Activates vivid windup telegraph (spark + crouch squash + ground danger preview).
    /// </summary>
    public void ShowWindupTelegraph(int facing, float totalDuration, float dangerReachX, float dangerHeight = 0.14f)
    {
        EnsureFXObjects();
        windupActive = true;
        stunActive = false;
        windupTotal = Mathf.Max(0.15f, totalDuration);

        int dir = facing >= 0 ? 1 : -1;
        if (flashObj != null)
        {
            flashObj.SetActive(true);
            flashObj.transform.localPosition = new Vector3(flashAnchorOffset.x * dir, flashAnchorOffset.y, 0f);
            if (warningFlashFrames != null && warningFlashFrames.Length > 0)
            {
                int idx = Mathf.Clamp(Mathf.FloorToInt((windupElapsed / windupTotal) * warningFlashFrames.Length * 1.6f) % warningFlashFrames.Length, 0, warningFlashFrames.Length - 1);
                flashRenderer.sprite = warningFlashFrames[idx];
                flashRenderer.color = new Color(1f, 0.42f, 0.25f, 0.95f);
            }
        }

        if (groundDangerBar != null && dangerReachX > 0.1f)
        {
            groundDangerBar.SetActive(true);
            groundDangerBar.transform.localPosition = new Vector3(dir * dangerReachX * 0.5f, 0.08f, 0f);
            groundDangerBar.transform.localScale = new Vector3(dangerReachX, dangerHeight, 1f);
            float alpha = 0.35f + 0.35f * Mathf.Abs(Mathf.Sin(Time.time * 18f));
            groundDangerSr.color = new Color(1f, 0.25f, 0.18f, alpha);
        }

        if (stunRoot != null) stunRoot.SetActive(false);

        // Subtle anticipation crouch squash
        if (spriteVisualTransform != null)
        {
            float pulse = Mathf.Sin(windupElapsed * 24f) * 0.04f;
            spriteVisualTransform.localScale = new Vector3(baseVisualScale.x * (1.10f + pulse), baseVisualScale.y * (0.90f - pulse), 1f);
        }
    }

    /// <summary>
    /// Activates vulnerable post-attack / post-trap stun feedback (orbiting stars + floor vulnerability halo).
    /// </summary>
    public void ShowVulnerableRecovery(float haloWidth = 1.85f)
    {
        EnsureFXObjects();
        windupActive = false;
        stunActive = true;

        if (flashObj != null) flashObj.SetActive(false);
        if (groundDangerBar != null) groundDangerBar.SetActive(false);

        if (stunRoot != null)
        {
            stunRoot.SetActive(true);
            float angle = Time.time * 5.5f + stunElapsed * 4f;
            float rx = 0.48f;
            float ry = 0.14f;
            if (starA != null)
            {
                starA.localPosition = new Vector3(stunStarCenterOffset.x + Mathf.Cos(angle) * rx, stunStarCenterOffset.y + Mathf.Sin(angle) * ry, 0f);
                starA.localRotation = Quaternion.Euler(0f, 0f, angle * 45f);
            }
            if (starB != null)
            {
                starB.localPosition = new Vector3(stunStarCenterOffset.x + Mathf.Cos(angle + Mathf.PI) * rx, stunStarCenterOffset.y + Mathf.Sin(angle + Mathf.PI) * ry, 0f);
                starB.localRotation = Quaternion.Euler(0f, 0f, -angle * 45f);
            }
            if (floorVulnRing != null)
            {
                floorVulnRing.transform.localScale = new Vector3(haloWidth, 0.32f, 1f);
            }
        }

        // Exhausted panting squash
        if (spriteVisualTransform != null)
        {
            float pant = Mathf.Sin(Time.time * 10f) * 0.035f;
            spriteVisualTransform.localScale = new Vector3(baseVisualScale.x * (1.05f + pant), baseVisualScale.y * (0.94f - pant), 1f);
        }
    }

    public void ClearAllTelegraphs()
    {
        windupActive = false;
        stunActive = false;
        windupElapsed = 0f;
        stunElapsed = 0f;
        if (flashObj != null) flashObj.SetActive(false);
        if (groundDangerBar != null) groundDangerBar.SetActive(false);
        if (stunRoot != null) stunRoot.SetActive(false);
        if (spriteVisualTransform != null && scaleCached)
        {
            spriteVisualTransform.localScale = baseVisualScale;
        }
    }

    private void Update()
    {
        if (windupActive) windupElapsed += Time.deltaTime;
        if (stunActive) stunElapsed += Time.deltaTime;
    }
}
