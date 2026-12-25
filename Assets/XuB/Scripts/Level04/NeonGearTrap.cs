using System.Collections.Generic;
using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// Level 4 v1.5 Reciprocating Gear Trap (往返齿轮):
/// - Track length: 6.0U (6 格), Gear diameter: 1.4U (1.4 格).
/// - Single leg cycle = 3.00s (round-trip = 6.00s) per v1.5 Trap Timing Table (line 484):
///   * 0.00 .. 0.60s: Warning (预警 0.60s — track direction arrow flashes, gear spins up, no damage)
///   * 0.60 .. 2.10s: Danger Travel (危险 1.50s — moves 6.0U along track, 1 hit per target per leg)
///   * 2.10 .. 3.00s: Safe Rest (安全 0.90s — rests at destination before reversing direction!)
/// - Return leg increments legCycleId so enemies on the mid-track take a 2nd half-life hit on return (line 348).
/// </summary>
public class NeonGearTrap : MonoBehaviour
{
    public Vector2 pointA;
    public Vector2 pointB;
    public float gearDiameter = 1.4f;
    public float warningSeconds = 0.60f;
    public float travelSeconds = 1.50f;
    public float safeSeconds = 0.90f;
    public float phaseOffsetSeconds = 0f;

    public SpriteRenderer gearRenderer;
    public TextMesh arrowIndicator;

    private Sprite[] frames;
    private int currentLegIndex = -1;
    private readonly HashSet<int> hitThisLeg = new HashSet<int>();
    private float elapsedClock;

    public float LegPeriod { get { return warningSeconds + travelSeconds + safeSeconds; } } // 3.00s

    private void Awake()
    {
        frames = NeonGlassArt.Frames("Gear", 30);
        elapsedClock = Mathf.Max(0f, phaseOffsetSeconds);
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;
        AdvanceClock(Time.deltaTime);
    }

    public void AdvanceClock(float dt)
    {
        elapsedClock += Mathf.Max(0f, dt);
        float legPeriod = Mathf.Max(0.1f, LegPeriod);
        int legIdx = Mathf.FloorToInt(elapsedClock / legPeriod);
        float legTime = elapsedClock - legIdx * legPeriod;

        if (legIdx != currentLegIndex)
        {
            currentLegIndex = legIdx;
            hitThisLeg.Clear();
        }

        bool reverseLeg = (legIdx % 2) == 1;
        Vector2 startPos = reverseLeg ? pointB : pointA;
        Vector2 endPos = reverseLeg ? pointA : pointB;

        bool isWarning = legTime < warningSeconds;
        bool isDanger = !isWarning && legTime < (warningSeconds + travelSeconds);

        float tMove = 0f;
        if (isDanger) tMove = Mathf.Clamp01((legTime - warningSeconds) / Mathf.Max(0.01f, travelSeconds));
        else if (!isWarning) tMove = 1f;

        Vector2 curPos = Vector2.Lerp(startPos, endPos, tMove);
        transform.position = new Vector3(curPos.x, curPos.y, 0f);

        if (gearRenderer != null)
        {
            if (frames == null || frames.Length == 0) frames = NeonGlassArt.Frames("Gear", 30);
            int fIdx = Mathf.Clamp(Mathf.FloorToInt((legTime / legPeriod) * 30f), 0, 29);
            if (frames != null && fIdx < frames.Length && frames[fIdx] != null)
            {
                gearRenderer.sprite = frames[fIdx];
                Vector2 sz = gearRenderer.sprite.bounds.size;
                if (sz.x > 0.01f)
                {
                    float sc = gearDiameter / sz.x;
                    gearRenderer.transform.localScale = new Vector3(sc, sc, 1f);
                }
            }
            gearRenderer.color = isDanger
                ? Color.white
                : (isWarning ? new Color(1f, 0.85f, 0.35f, 0.92f) : new Color(0.75f, 0.82f, 0.92f, 0.78f));
            if (isDanger)
            {
                float spinSign = endPos.x >= startPos.x ? -1f : 1f;
                gearRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, spinSign * (legTime * 420f));
            }
            else
            {
                gearRenderer.transform.localRotation = Quaternion.identity;
            }
        }

        if (arrowIndicator != null)
        {
            bool dirRight = endPos.x >= startPos.x;
            if (isWarning)
            {
                bool blink = (Mathf.FloorToInt(legTime * 10f) % 2) == 0;
                arrowIndicator.text = dirRight ? (blink ? "▶▶ 齿轮启动 ▶▶" : "▷▷ 齿轮预警 ▷▷") : (blink ? "◀◀ 齿轮启动 ◀◀" : "◁◁ 齿轮预警 ◁◁");
                arrowIndicator.color = new Color(1f, 0.82f, 0.25f, 1f);
            }
            else if (isDanger)
            {
                arrowIndicator.text = dirRight ? "▶▶ 齿轮行进中 ▶▶" : "◀◀ 齿轮行进中 ◀◀";
                arrowIndicator.color = new Color(1f, 0.36f, 0.36f, 1f);
            }
            else
            {
                arrowIndicator.text = "齿轮停靠 (0.9s 安全)";
                arrowIndicator.color = new Color(0.55f, 0.92f, 0.78f, 0.85f);
            }
        }

        if (isDanger)
        {
            CheckHazardOverlap(curPos);
        }
    }

    private void CheckHazardOverlap(Vector2 center)
    {
        float radius = gearDiameter * 0.46f;
        Collider2D[] cols = Physics2D.OverlapCircleAll(center, radius);
        foreach (Collider2D col in cols)
        {
            if (col == null) continue;

            PlayerTestHealth pHealth = col.GetComponentInParent<PlayerTestHealth>();
            if (pHealth != null && !pHealth.IsDead)
            {
                if (hitThisLeg.Add(pHealth.gameObject.GetInstanceID()))
                {
                    Level04PlayerHUDAndSkills hud = pHealth.GetComponent<Level04PlayerHUDAndSkills>();
                    if (hud == null || !hud.TryAbsorbDamageWithShield())
                    {
                        pHealth.TryTakeDamage(center);
                    }
                }
                continue;
            }

            Level04EnemyAgent enemy = col.GetComponentInParent<Level04EnemyAgent>();
            if (enemy != null && !enemy.IsDead && !enemy.isEliteFenced && enemy.CanTakeRouteHazard)
            {
                if (hitThisLeg.Add(enemy.gameObject.GetInstanceID()))
                {
                    enemy.ReceivePeriodicTrapHalfHit("往返齿轮");
                }
            }
        }
    }
}
}
