using System.Collections.Generic;
using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// Level 4 v1.5 Electric Floor Trap (通电地板):
/// - 3 contiguous tiles (width = 3.0U, arc height = 0.5U).
/// - Exact 4.00s cycle per v1.5 Trap Timing Table (lines 349-350, 485):
///   * 0.00 .. 1.80s: Safe Idle (安全 1.80s — plates dark, safe to walk)
///   * 1.80 .. 2.70s: Sequential Flash Warning (预警 0.90s — 3 plates blink 1->2->3, no damage)
///   * 2.70 .. 3.80s: Active Arc Danger (危险 1.10s — full 3.0U x 0.5U electric arc; all 3 plates share ONE hit check!)
///   * 3.80 .. 4.00s: Reset Fade (复位 0.20s — no damage)
/// </summary>
public class NeonElectricFloorTrap : MonoBehaviour
{
    public float floorTopY = 0f;
    public int tileCount = 3;
    public float safeSeconds = 1.80f;
    public float warningSeconds = 0.90f;
    public float dangerSeconds = 1.10f;
    public float resetSeconds = 0.20f;
    public float phaseOffsetSeconds = 0f;

    public SpriteRenderer[] plateRenderers;
    public TextMesh statusLabel;

    private Sprite[] frames;
    private int currentCycleIndex = -1;
    private readonly HashSet<int> hitThisCycle = new HashSet<int>();
    private float elapsedClock;

    public float CyclePeriod { get { return safeSeconds + warningSeconds + dangerSeconds + resetSeconds; } } // 4.00s

    private void Awake()
    {
        frames = NeonGlassArt.Frames("Elec", 19);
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
        float period = Mathf.Max(0.2f, CyclePeriod);
        int cyc = Mathf.FloorToInt(elapsedClock / period);
        float t = elapsedClock - cyc * period;

        if (cyc != currentCycleIndex)
        {
            currentCycleIndex = cyc;
            hitThisCycle.Clear();
        }

        bool isSafe = t < safeSeconds;
        bool isWarn = !isSafe && t < (safeSeconds + warningSeconds);
        bool isDanger = !isSafe && !isWarn && t < (safeSeconds + warningSeconds + dangerSeconds);

        if (frames == null || frames.Length == 0) frames = NeonGlassArt.Frames("Elec", 19);

        if (plateRenderers != null)
        {
            int seqHighlight = isWarn ? Mathf.Clamp(Mathf.FloorToInt(((t - safeSeconds) / Mathf.Max(0.01f, warningSeconds)) * tileCount), 0, tileCount - 1) : -1;
            int frameIdx = 0;
            if (isWarn)
            {
                frameIdx = Mathf.Clamp(1 + Mathf.FloorToInt(((t - safeSeconds) / Mathf.Max(0.01f, warningSeconds)) * 6f), 1, 6);
            }
            else if (isDanger)
            {
                frameIdx = Mathf.Clamp(7 + Mathf.FloorToInt(((t - safeSeconds - warningSeconds) / Mathf.Max(0.01f, dangerSeconds)) * 8f), 7, 14);
            }
            else if (!isSafe)
            {
                frameIdx = 16;
            }

            for (int i = 0; i < plateRenderers.Length; i++)
            {
                SpriteRenderer sr = plateRenderers[i];
                if (sr == null) continue;
                if (frames != null && frameIdx < frames.Length && frames[frameIdx] != null)
                {
                    sr.sprite = frames[frameIdx];
                    Vector2 sz = sr.sprite.bounds.size;
                    if (sz.x > 0.01f && sz.y > 0.01f)
                        sr.transform.localScale = new Vector3(1.02f / sz.x, 0.72f / sz.y, 1f);
                }
                if (isDanger)
                {
                    sr.color = Color.white;
                }
                else if (isWarn)
                {
                    sr.color = (i <= seqHighlight) ? new Color(1f, 0.92f, 0.32f, 0.95f) : new Color(0.55f, 0.75f, 0.95f, 0.55f);
                }
                else
                {
                    sr.color = new Color(0.45f, 0.58f, 0.72f, 0.55f);
                }
            }
        }

        if (statusLabel != null)
        {
            if (isDanger)
            {
                statusLabel.text = "⚡ 电弧放电中 (3格共用判定)";
                statusLabel.color = new Color(0.35f, 0.95f, 1f, 1f);
            }
            else if (isWarn)
            {
                statusLabel.text = "⚡ 电板依次闪烁预警...";
                statusLabel.color = new Color(1f, 0.86f, 0.30f, 1f);
            }
            else
            {
                statusLabel.text = "通电地板 (安全通行)";
                statusLabel.color = new Color(0.65f, 0.82f, 0.92f, 0.75f);
            }
        }

        if (isDanger)
        {
            Vector2 boxCenter = new Vector2(transform.position.x, floorTopY + 0.26f);
            Vector2 boxSize = new Vector2(tileCount * 0.98f, 0.52f);
            Collider2D[] cols = Physics2D.OverlapBoxAll(boxCenter, boxSize, 0f);
            foreach (Collider2D col in cols)
            {
                if (col == null) continue;

                PlayerTestHealth pHealth = col.GetComponentInParent<PlayerTestHealth>();
                if (pHealth != null && !pHealth.IsDead)
                {
                    // All 3 plates share hitThisCycle so crossing plate seams NEVER double-damages!
                    if (hitThisCycle.Add(pHealth.gameObject.GetInstanceID()))
                    {
                        Level04PlayerHUDAndSkills hud = pHealth.GetComponent<Level04PlayerHUDAndSkills>();
                        if (hud == null || !hud.TryAbsorbDamageWithShield())
                        {
                            pHealth.TryTakeDamage(boxCenter);
                        }
                    }
                    continue;
                }

                Level04EnemyAgent enemy = col.GetComponentInParent<Level04EnemyAgent>();
                if (enemy != null && !enemy.IsDead && !enemy.isEliteFenced && enemy.CanTakeRouteHazard)
                {
                    if (hitThisCycle.Add(enemy.gameObject.GetInstanceID()))
                    {
                        enemy.ReceivePeriodicTrapHalfHit("通电地板");
                    }
                }
            }
        }
    }
}
}
