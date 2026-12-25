using System.Collections.Generic;
using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// Level 3 (废弃罐头工坊) v1.5 Exploration Route, Quota, Demo Permanent Step-Button, and Periodic/Bell-Synced Steam + Press Hazards:
/// - Demo Step-Button (Bell A, x=23): E11 steps for 0.30s -> permanently unlocks Pipe A ("踏钮只作演示，离开后通路仍可用", v1.5 line 94).
///   If the demonstration enemy dies, the next ring powers the bypass without reviving it.
/// - Bell B (Steam x=34.0 + Press x=37.0): E11 & E14 Shield Cat patrol on the incoming left side (x=29.4..32.8),
///   so ringing Bell B pulls BOTH through Steam (0.70..1.50s danger, -50% HP) and into Press (1.80..2.80s danger, -50% HP -> deterministic terrain kill!).
///   Hazards also run on v1.5 periodic loops (Steam 3.50s, Press 4.00s) so K-push into traps works at any time!
/// </summary>
[DefaultExecutionOrder(-150)]
public class WorkshopRoute : MonoBehaviour
{
    private static readonly HashSet<int> Killed = new HashSet<int>();
    public static int Terrain { get; private set; }
    public static int Count { get { return Killed.Count; } }

    public static bool Quota(int total, int env)
    {
        return total >= 7 || (total >= 5 && env >= 1);
    }

    public static void Record(Level04EnemyAgent e, bool env)
    {
        if (e != null && e.roomId != "B03" && !e.isArenaSummon && Killed.Add(e.GetInstanceID()) && env)
        {
            Terrain++;
        }
    }

    public LureBellDevice first;
    public LureBellDevice second;
    public Level04EnemyAgent demo;
    public OneWayPipePortal[] demoPipes;
    public SpriteRenderer demoButtonPlate;
    public TextMesh lamp;
    public SpriteRenderer steam;
    public SpriteRenderer press;
    public GameObject[] waves;
    public Transform player;

    private float bellBClock = 0f;
    private float steady;
    private bool manualRelay;
    private bool lit;
    private bool demoRang;

    private int lastSteamCycle = -1;
    private int lastPressCycle = -1;
    private readonly HashSet<int> steamHitIds = new HashSet<int>();
    private readonly HashSet<int> pressHitIds = new HashSet<int>();

    public bool IsDemoStepButtonLit { get { return lit; } }

    private void Awake()
    {
        Killed.Clear();
        Terrain = 0;
        Level04SessionState.StartWorkshop();
    }

    // Preserved static timing helper verified by WorkshopChecks ("03 hazard")
    public static bool Hot(float t, bool isSteam)
    {
        return isSteam ? (t >= 0.70f && t < 1.50f) : (t >= 1.80f && t < 2.80f);
    }

    private void Start()
    {
        if (demoPipes != null)
        {
            foreach (OneWayPipePortal p in demoPipes)
            {
                if (p != null) p.lockedByStepButton = true;
            }
        }
        if (first != null) first.onRing = () =>
        {
            demoRang = true;
            manualRelay = demo == null || demo.IsDead;
        };
        if (second != null)
        {
            second.onRing = () =>
            {
                // Phase-align Steam (0.7..1.5s) & Press (1.8..2.8s) to t=0 on Bell B ring for deterministic 2-trap combo!
                bellBClock = 0f;
                lastSteamCycle = -1;
                lastPressCycle = -1;
                steamHitIds.Clear();
                pressHitIds.Clear();
            };
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;
        float dt = Time.deltaTime;

        // 1. Demo Step-Button (Bell A): permanent latch once E11 steps on button for 0.30s!
        if (!lit)
        {
            bool missing = demo == null || demo.IsDead;
            if (missing && !manualRelay && lamp != null)
                lamp.text = "教学猫已离场 · 按 [E] 响铃接通备用开关";
            bool onPlate = !missing && first != null
                && Mathf.Abs(demo.transform.position.y - first.platformFloorY) < 0.25f
                && Mathf.Abs(demo.transform.position.x - first.targetLureStandPoint.x) < 0.95f;
            steady = demoRang && (onPlate || (manualRelay && missing)) ? steady + dt : 0f;

            if (steady >= 0.30f)
            {
                LatchDemoButtonOpen();
            }
        }

        // 2. Progressive wave activation across R2
        if (waves != null && waves.Length == 3 && player != null)
        {
            if (player.position.x > 22f || (player.position.y > 1.5f && player.position.x > 19f)) waves[0].SetActive(true);
            if (player.position.x > 26f) waves[1].SetActive(true);
            if (player.position.x > 38f) waves[2].SetActive(true);
        }

        // 3. Periodic + Bell-B-aligned Steam Vent (3.50s period) & Crusher Press (4.00s period)!
        bellBClock += dt;
        TickSteamHazard(bellBClock);
        TickPressHazard(bellBClock);
    }

    public void LatchDemoButtonOpen()
    {
        lit = true;
        if (lamp != null)
        {
            lamp.text = "✓ 演示踏钮常亮 · 按 [E] 穿管（离开仍常开）";
            lamp.color = new Color(0.35f, 1f, 0.68f, 1f);
        }
        if (demoButtonPlate != null)
        {
            demoButtonPlate.color = new Color(0.32f, 1f, 0.68f, 1f);
        }
        if (demoPipes != null)
        {
            foreach (OneWayPipePortal p in demoPipes)
            {
                if (p != null) p.lockedByStepButton = false;
            }
        }
    }

    private void TickSteamHazard(float clock)
    {
        if (steam == null) return;
        const float period = 3.50f; // v1.5 line 483: 预警0.70, 危险0.80, 复位0.30, 安全1.70 = 3.50s
        int cyc = Mathf.FloorToInt(clock / period);
        float t = clock - cyc * period;

        if (cyc != lastSteamCycle)
        {
            lastSteamCycle = cyc;
            steamHitIds.Clear();
        }

        bool isWarn = t < 0.70f;
        bool isDanger = Hot(t, true); // 0.70 .. 1.50s
        bool isReset = t >= 1.50f && t < 1.80f;

        if (!isWarn && !isDanger && !isReset)
        {
            steam.enabled = true;
            steam.sprite = WorkshopArt.Get("Steam01");
            steam.color = new Color(0.75f, 0.82f, 0.88f, 0.35f);
            return;
        }

        steam.enabled = true;
        int frame = isWarn
            ? Mathf.Clamp(1 + Mathf.FloorToInt((t / 0.70f) * 8f), 1, 9)
            : (isDanger
                ? Mathf.Clamp(10 + Mathf.FloorToInt(((t - 0.70f) / 0.80f) * 8f), 10, 17)
                : Mathf.Clamp(18 + Mathf.FloorToInt(((t - 1.50f) / 0.30f) * 3f), 18, 21));
        steam.sprite = WorkshopArt.Get("Steam" + frame.ToString("00"));
        steam.color = isDanger ? Color.white : new Color(1f, 0.95f, 0.78f, 0.68f);

        if (isDanger)
        {
            ApplyHazardOverlap((Vector2)steam.transform.position, new Vector2(1.5f, 2.8f), steamHitIds);
        }
    }

    private void TickPressHazard(float clock)
    {
        if (press == null) return;
        const float period = 4.00f; // v1.5 line 482: 预警0.80, 危险1.00, 复位0.70, 安全1.50 = 4.00s
        // When Bell B rings (clock=0), t in [0..4): 0..1.0 safe, 1.0..1.8 warn (0.8s), 1.8..2.8 danger (1.0s = Hot(t,false)!), 2.8..3.5 reset (0.7s), 3.5..4.0 safe!
        int cyc = Mathf.FloorToInt(clock / period);
        float t = clock - cyc * period;

        if (cyc != lastPressCycle)
        {
            lastPressCycle = cyc;
            pressHitIds.Clear();
        }

        bool isWarn = t >= 1.00f && t < 1.80f;
        bool isDanger = Hot(t, false); // 1.80 .. 2.80s
        bool isReset = t >= 2.80f && t < 3.50f;

        press.enabled = true;
        int frame = 1;
        if (isWarn) frame = Mathf.Clamp(2 + Mathf.FloorToInt(((t - 1.00f) / 0.80f) * 8f), 2, 9);
        else if (isDanger) frame = Mathf.Clamp(10 + Mathf.FloorToInt(((t - 1.80f) / 1.00f) * 9f), 10, 18);
        else if (isReset) frame = Mathf.Clamp(19 + Mathf.FloorToInt(((t - 2.80f) / 0.70f) * 4f), 19, 23);

        press.sprite = WorkshopArt.Get("Press" + frame.ToString("00"));
        press.color = isDanger
            ? Color.white
            : (isWarn ? new Color(1f, 0.82f, 0.35f, 0.88f) : new Color(0.82f, 0.86f, 0.90f, 0.65f));

        if (isDanger)
        {
            // v1.5 下压板：危险区是压头在地面上的阴影投影（宽 2.5 格），不包含上方可走的平台。
            // 美术框 Press(中心 y=1.4, 高 2.8 → 顶 2.8) 会伸到上方 Deck_34.5(top=2.6) 之上；
            // 以前直接拿 2.5×2.8 的整块美术框判定，站在上方平台走过也会被打（误伤 0.2 格重叠）。
            // 现在把判定框下移为 y=0..2.45（顶低于上方平台 2.6），只有地面阴影里的人会被打。
            float pressGroundY = press.transform.position.y - 1.4f; // 地面 y=0，按现场景 Press 中心 1.4 反推
            Vector2 pressDangerCenter = new Vector2(press.transform.position.x, pressGroundY + 2.45f * 0.5f);
            ApplyHazardOverlap(pressDangerCenter, new Vector2(2.5f, 2.45f), pressHitIds);
        }
    }

    private static void ApplyHazardOverlap(Vector2 center, Vector2 size, HashSet<int> hitSet)
    {
        Collider2D[] cols = Physics2D.OverlapBoxAll(center, size, 0f);
        foreach (Collider2D c in cols)
        {
            if (c == null) continue;
            PlayerTestHealth h = c.GetComponentInParent<PlayerTestHealth>();
            if (h != null && !h.IsDead)
            {
                if (hitSet.Add(h.gameObject.GetInstanceID()))
                {
                    Level04PlayerHUDAndSkills hud = h.GetComponent<Level04PlayerHUDAndSkills>();
                    if (hud == null || !hud.TryAbsorbDamageWithShield())
                    {
                        h.TryTakeDamage(center);
                    }
                }
                continue;
            }

            Level04EnemyAgent e = c.GetComponentInParent<Level04EnemyAgent>();
            if (e != null && !e.IsDead && !e.isEliteFenced)
            {
                if (hitSet.Add(e.gameObject.GetInstanceID()))
                {
                    e.TrapHit();
                }
            }
        }
    }
}
}
