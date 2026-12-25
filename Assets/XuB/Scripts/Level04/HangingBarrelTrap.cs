using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// Level 4 Hanging Barrel (M02) aligned with v1.5 (lines 154-159, 207, 225, 338, 379, 413):
/// - Drop zone width = 2.5U (2.5 格, center ±1.25U).
/// - Warning after pulling rope = 0.65s, Fall duration = 0.35s.
/// - Floor displays two cat-paw markers (±0.50U) that light up individually as enemies stand inside the drop zone.
/// - Hits Hajimi for 1 heart if inside 2.5U drop zone.
/// - Exploration barrel: one-shot, instant-kills normal/shield enemies in drop zone (counts as Barrel Terrain Kill!).
/// - Boss arena barrel: never damages Boss directly; kills marked E16 adds in drop zone and notifies YuantouBossController!
/// </summary>
public class HangingBarrelTrap : MonoBehaviour, ILevel04Interactable
{
    [Header("v1.5 Configuration")]
    public string trapId = "Barrel_01";
    public bool manualKnotTrigger = true;
    public bool isDedicatedBossCrate = false;
    public int arenaSideSign = -1; // -1 = Left (x=-5), +1 = Right (x=+5) in B04 Arena
    public YuantouBossController bossOwner;
    public Vector2 knotWorldPosition;
    public float interactionRadius = 1.30f;
    public float floorY = 0f;
    public float projectionWidth = 2.5f;
    public float warningSeconds = 0.65f;
    public float fallDuration = 0.35f;

    // Legacy compatibility fields
    public float ropeCutDelay = 0.15f;
    public float fallGravity = 18f;

    [Header("Visual References")]
    public SpriteRenderer barrelRenderer;
    public SpriteRenderer ropeRenderer;
    public SpriteRenderer knotRenderer;
    public SpriteRenderer projectionRenderer;
    public SpriteRenderer dropFxRenderer;
    public SpriteRenderer pawPrintLeft;
    public SpriteRenderer pawPrintRight;
    public LineRenderer guideLineLeft;
    public LineRenderer guideLineRight;

    public bool HasTriggered { get; private set; }
    public bool IsWarningOrFalling { get { return HasTriggered && !HasLanded; } }
    public bool IsFalling { get; private set; }
    public bool HasLanded { get; private set; }
    public int LastKillsCount { get; private set; }
    public int LiveEnemiesInDropZone { get; private set; }

    private Vector3 initialBarrelPos;
    private bool initialPosCached;
    private Sprite[] impactFrames;
    private Sprite[] dropZoneFrames;
    private int dropGeneration; // Incremented on reset so stale coroutines never fire after phase switch (v1.5 line 226)

    public Vector2 InteractionPoint { get { return knotWorldPosition; } }
    public float InteractionRadius { get { return interactionRadius; } }

    public string PromptText
    {
        get
        {
            if (isDedicatedBossCrate)
            {
                return "[E] 拉桶绳砸落（当前猫印亮起 " + Mathf.Min(2, LiveEnemiesInDropZone) + "/2 · 预警0.65s后落桶）";
            }
            return "[E] 松开桶绳（预警0.65s后砸落2.5格落区 · 当前落区敌数: " + LiveEnemiesInDropZone + "）";
        }
    }

    public bool CanInteractNow
    {
        get
        {
            if (!manualKnotTrigger || HasTriggered) return false;
            if (isDedicatedBossCrate && bossOwner != null)
            {
                return bossOwner.CanPullArenaBarrelRope(arenaSideSign);
            }
            return true;
        }
    }

    private void EnsureInitialPosCached()
    {
        if (!initialPosCached)
        {
            initialBarrelPos = transform.position;
            initialPosCached = true;
        }
    }

    private void Awake()
    {
        EnsureInitialPosCached();
        impactFrames = new[]
        {
            Level04ArtLibrary.LoadSprite("00_跨关通用/机关与拾取反馈/吊桶松绳砸落/逐帧/06_松绳"),
            Level04ArtLibrary.LoadSprite("00_跨关通用/机关与拾取反馈/吊桶松绳砸落/逐帧/11_吊桶抵达地面"),
            Level04ArtLibrary.LoadSprite("00_跨关通用/机关与拾取反馈/吊桶松绳砸落/逐帧/13_过渡")
        };
        dropZoneFrames = NeonGlassArt.Frames("DropFX", 16);
    }

    private void OnEnable()
    {
        if (manualKnotTrigger) Level04InteractionManager.Register(this);
    }

    private void OnDisable()
    {
        Level04InteractionManager.Unregister(this);
    }

    private void Update()
    {
        UpdateDropZoneOccupancyAndPawMarks();

        if (!HasTriggered && projectionRenderer != null)
        {
            bool bossSideActive = !isDedicatedBossCrate || bossOwner == null || bossOwner.IsSideCurrentlyActive(arenaSideSign);
            float pulse = bossSideActive ? (0.55f + 0.30f * Mathf.Sin(Time.time * 4.8f)) : 0.16f;
            Color baseCol = LiveEnemiesInDropZone >= 2
                ? new Color(0.28f, 1f, 0.72f, pulse)
                : new Color(1f, 0.56f, 0.16f, pulse);
            projectionRenderer.color = baseCol;
        }

        if (knotRenderer != null && isDedicatedBossCrate && bossOwner != null && !HasTriggered)
        {
            bool ready = bossOwner.CanPullArenaBarrelRope(arenaSideSign);
            knotRenderer.color = ready ? Color.white : new Color(0.45f, 0.45f, 0.52f, 0.45f);
        }
    }

    private void UpdateDropZoneOccupancyAndPawMarks()
    {
        if (HasLanded)
        {
            LiveEnemiesInDropZone = 0;
            if (pawPrintLeft != null) pawPrintLeft.enabled = false;
            if (pawPrintRight != null) pawPrintRight.enabled = false;
            return;
        }

        Vector2 boxCenter = new Vector2(initialPosCached ? initialBarrelPos.x : transform.position.x, floorY + 0.70f);
        Vector2 boxSize = new Vector2(projectionWidth, 1.5f);
        Collider2D[] cols = Physics2D.OverlapBoxAll(boxCenter, boxSize, 0f);
        HashSet<int> enemyIds = new HashSet<int>();
        foreach (Collider2D c in cols)
        {
            if (c == null) continue;
            Level04EnemyAgent e = c.GetComponentInParent<Level04EnemyAgent>();
            if (e != null && !e.IsDead && !e.isEliteFenced)
            {
                enemyIds.Add(e.GetInstanceID());
            }
        }
        LiveEnemiesInDropZone = enemyIds.Count;

        bool activeSide = !isDedicatedBossCrate || bossOwner == null || bossOwner.IsSideCurrentlyActive(arenaSideSign);
        int retainedMarks = (isDedicatedBossCrate && bossOwner != null && activeSide) ? bossOwner.RetainedPawMarksThisRound : 0;
        int litMarks = Mathf.Clamp(LiveEnemiesInDropZone + retainedMarks, 0, 2);

        if (pawPrintLeft != null)
        {
            pawPrintLeft.enabled = activeSide;
            pawPrintLeft.color = litMarks >= 1
                ? new Color(0.32f, 1f, 0.78f, 0.96f)
                : new Color(1f, 0.78f, 0.40f, 0.32f);
        }
        if (pawPrintRight != null)
        {
            pawPrintRight.enabled = activeSide;
            pawPrintRight.color = litMarks >= 2
                ? new Color(0.32f, 1f, 0.78f, 0.96f)
                : new Color(1f, 0.78f, 0.40f, 0.32f);
        }

        if (dropFxRenderer != null && !HasTriggered)
        {
            dropFxRenderer.enabled = activeSide;
            if (activeSide && dropZoneFrames != null && dropZoneFrames.Length >= 8)
            {
                int idx = Mathf.FloorToInt(Time.time * 8f) % 8;
                if (dropZoneFrames[idx] != null) dropFxRenderer.sprite = dropZoneFrames[idx];
                dropFxRenderer.color = litMarks >= 2 ? new Color(0.4f, 1f, 0.8f, 0.85f) : new Color(1f, 0.75f, 0.35f, 0.55f);
            }
        }
    }

    public void ExecuteInteraction(HajimiPlayerController player)
    {
        if (!CanInteractNow) return;
        TriggerDrop();
    }

    public void TriggerDrop()
    {
        if (HasTriggered) return;
        HasTriggered = true;
        int myGen = dropGeneration;
        StartCoroutine(DropRoutine(myGen));
    }

    public void ResetTrap()
    {
        EnsureInitialPosCached();
        dropGeneration++;
        StopAllCoroutines();
        HasTriggered = false;
        IsFalling = false;
        HasLanded = false;
        LastKillsCount = 0;
        transform.position = initialBarrelPos;
        if (barrelRenderer != null)
        {
            barrelRenderer.enabled = true;
            barrelRenderer.color = isDedicatedBossCrate ? new Color(1f, 0.92f, 0.62f, 1f) : Color.white;
            barrelRenderer.sprite = Level04ArtLibrary.LoadSprite("00_跨关通用/03_机关与通行/M02-A_桶身");
        }
        if (ropeRenderer != null) ropeRenderer.enabled = true;
        if (knotRenderer != null)
        {
            knotRenderer.enabled = manualKnotTrigger;
            knotRenderer.color = Color.white;
        }
        if (projectionRenderer != null) projectionRenderer.enabled = true;
        if (dropFxRenderer != null) dropFxRenderer.enabled = true;
        if (guideLineLeft != null) guideLineLeft.enabled = true;
        if (guideLineRight != null) guideLineRight.enabled = true;
    }

    private IEnumerator DropRoutine(int expectedGen)
    {
        // Step 1: v1.5 0.65s warning flash after pulling rope!
        if (knotRenderer != null) knotRenderer.color = new Color(1f, 0.35f, 0.2f, 1f);
        float warnT = 0f;
        Vector3 startPos = initialPosCached ? initialBarrelPos : transform.position;
        while (warnT < warningSeconds)
        {
            if (expectedGen != dropGeneration) yield break;
            warnT += Time.deltaTime;
            // Subtle shake & flashing red/gold projection during 0.65s warning
            float shake = Mathf.Sin(warnT * 48f) * 0.06f;
            transform.position = new Vector3(startPos.x + shake, startPos.y, startPos.z);
            if (projectionRenderer != null)
            {
                bool flash = (Mathf.FloorToInt(warnT * 16f) % 2) == 0;
                projectionRenderer.color = flash ? new Color(1f, 0.25f, 0.20f, 0.95f) : new Color(1f, 0.88f, 0.25f, 0.85f);
            }
            if (dropFxRenderer != null && dropZoneFrames != null && dropZoneFrames.Length >= 16)
            {
                int idx = Mathf.Clamp(8 + Mathf.FloorToInt((warnT / Mathf.Max(0.01f, warningSeconds)) * 5f), 8, 13);
                if (dropZoneFrames[idx] != null) dropFxRenderer.sprite = dropZoneFrames[idx];
                dropFxRenderer.color = Color.white;
            }
            yield return null;
        }
        transform.position = startPos;
        if (ropeRenderer != null) ropeRenderer.enabled = false;
        if (knotRenderer != null) knotRenderer.enabled = false;

        // Step 2: v1.5 exact 0.35s accelerated drop to floorY!
        IsFalling = true;
        float targetY = floorY + 0.32f;
        float fallT = 0f;
        while (fallT < fallDuration)
        {
            if (expectedGen != dropGeneration) yield break;
            fallT += Time.deltaTime;
            float u = Mathf.Clamp01(fallT / Mathf.Max(0.01f, fallDuration));
            float nextY = Mathf.Lerp(startPos.y, targetY, u * u);
            transform.position = new Vector3(startPos.x, nextY, startPos.z);
            yield return null;
        }
        transform.position = new Vector3(startPos.x, targetY, startPos.z);

        IsFalling = false;
        HasLanded = true;
        SettleLandingImpact(expectedGen);

        if (projectionRenderer != null) projectionRenderer.enabled = false;
        if (dropFxRenderer != null) dropFxRenderer.enabled = false;
        if (pawPrintLeft != null) pawPrintLeft.enabled = false;
        if (pawPrintRight != null) pawPrintRight.enabled = false;
        if (guideLineLeft != null) guideLineLeft.enabled = false;
        if (guideLineRight != null) guideLineRight.enabled = false;

        if (barrelRenderer != null)
        {
            if (impactFrames != null && impactFrames.Length > 1 && impactFrames[1] != null)
            {
                GameObject dustObj = new GameObject("BarrelImpactDust");
                dustObj.transform.position = new Vector3(transform.position.x, floorY + 0.45f, 0f);
                SpriteRenderer dustSr = dustObj.AddComponent<SpriteRenderer>();
                dustSr.sprite = impactFrames[1];
                dustSr.sortingOrder = 35;
                Destroy(dustObj, 0.35f);
            }

            float fade = 0f;
            Color startCol = barrelRenderer.color;
            while (fade < 0.28f)
            {
                if (expectedGen != dropGeneration) yield break;
                fade += Time.deltaTime;
                barrelRenderer.color = new Color(startCol.r, startCol.g, startCol.b, Mathf.Lerp(1f, 0f, fade / 0.28f));
                yield return null;
            }
            barrelRenderer.enabled = false;
        }
    }

    public void ForceInstantImpactForTest()
    {
        EnsureInitialPosCached();
        HasTriggered = true;
        IsFalling = false;
        HasLanded = true;
        transform.position = new Vector3(initialBarrelPos.x, floorY + 0.32f, initialBarrelPos.z);
        SettleLandingImpact(dropGeneration);
    }

    private void SettleLandingImpact(int expectedGen)
    {
        if (expectedGen != dropGeneration) return;

        Vector2 boxCenter = new Vector2(transform.position.x, floorY + 0.75f);
        Vector2 boxSize = new Vector2(projectionWidth, 1.6f);
        Collider2D[] hits = Physics2D.OverlapBoxAll(boxCenter, boxSize, 0f);

        HashSet<int> settledIds = new HashSet<int>();
        int kills = 0;

        foreach (Collider2D col in hits)
        {
            if (col == null) continue;

            // v1.5 line 338: 砸中哈基米扣 1 格
            PlayerTestHealth pHealth = col.GetComponentInParent<PlayerTestHealth>();
            if (pHealth != null && !pHealth.IsDead && settledIds.Add(pHealth.gameObject.GetInstanceID()))
            {
                Level04PlayerHUDAndSkills hud = pHealth.GetComponent<Level04PlayerHUDAndSkills>();
                if (hud == null || !hud.TryAbsorbDamageWithShield())
                {
                    pHealth.TryTakeDamage(boxCenter);
                }
                continue;
            }

            // Note: v1.5 line 413 — Boss arena barrel NEVER hits Boss body directly; only settles marked E16 adds!
            Level04EnemyAgent enemy = col.GetComponentInParent<Level04EnemyAgent>();
            if (enemy != null && !enemy.IsDead && !enemy.isEliteFenced && settledIds.Add(enemy.GetInstanceID()))
            {
                enemy.DefeatByFallingBarrel();
                kills++;
                continue;
            }

            CombatTestDummy dummy = col.GetComponentInParent<CombatTestDummy>();
            if (dummy != null && !(dummy is YuantouBossController) && !(dummy is MeowlBossController) && !dummy.IsDead && settledIds.Add(dummy.GetInstanceID()))
            {
                dummy.DefeatByEnvironment();
                kills++;
            }
        }

        LastKillsCount = kills;
        if (isDedicatedBossCrate && bossOwner != null)
        {
            bossOwner.OnArenaBarrelLanded(arenaSideSign, kills);
        }

        Debug.Log("[Level04] " + trapId + " landed at x=" + transform.position.x.ToString("F2") + " (width=" + projectionWidth + "U); deduplicated enemy kills=" + kills);
    }
}
}
