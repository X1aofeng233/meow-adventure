using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatAdventure.XuB
{
/// <summary>
/// Level 3 Boss B03 Meowl v1.5 Controller (v1.5 Section 7.3, 9.4, Table lines 407-409, 491):
/// - 18 total effective hits (Phase 1: 9 hits [18 -> 9 cap + 0.8s mirror transition], Phase 2: 9 hits [9 -> 0]).
/// - Added v1.5 Move「听声落羽」(1.5U feather shadow at bell pull rope after ringing: 1.0s warning -> 0.30s drop, hurts ONLY player, never E11!).
/// - Added animated「通电护罩」(ShieldFX01..08),「展翼俯冲」FX (DiveFX01..16), and「破绽爪印」(Claw01..08) during 2.5s wing-fold Open state.
/// - Official S03 Feather Skill Token sprite + P08 Full Catnip Bundle + M07 Cat-Ear Exit Arch to Level 04!
/// - Preserves 100% API compatibility with WorkshopChecks.cs.
/// </summary>
public class MeowlBossController : CombatTestDummy
{
    public enum Mode { Lure, PowerOff, Transit, Line, Pass, Pause, Aim, Dive, Open, Won }
    public Mode mode;
    public Level04EnemyAgent[] helpers;
    public LureBellDevice[] bells;
    public OneWayPipePortal[] ports;
    public GameObject[] buttons;
    public Transform player, wall, feather, door;
    public GameObject catnipP08Object;
    public SpriteRenderer electricShieldRenderer;
    public SpriteRenderer clawMarkRenderer;
    public SpriteRenderer dropFeatherRenderer;
    public SpriteRenderer dropFeatherGroundZone;
    public SpriteRenderer diveFxRenderer;
    public TextMesh label;
    public LineRenderer warning;
    public SpriteRenderer shadow;
    public bool reverse;
    public float timer;

    private bool rang;
    private float held;
    private float missing;
    private bool damaged;
    private bool reward;
    private Vector2 from, to;

    // v1.5 听声落羽 (1.0s warning at bell rope -> 0.30s feather strike, player-only!)
    private bool dropFeatherActive;
    private float dropFeatherElapsed;
    private Vector2 dropFeatherPos;
    private bool dropFeatherDealtDamage;

    // v1.5 0.8s Phase Transition timer & 0.45s Feather Token drop-reveal settle timer
    private float phaseTransitionTimer;
    private float featherPickupUnlockTime;

    private Sprite[] shieldFrames;
    private Sprite[] clawFrames;
    private Sprite[] dropFeatherFrames;
    private Sprite[] diveFxFrames;

    private int Work { get { return reverse ? 1 : 0; } }
    private int Sign { get { return reverse ? -1 : 1; } }

    public bool IsVulnerableNow { get { return mode == Mode.Open && remainingHits > 0 && phaseTransitionTimer <= 0f; } }
    public float VulnerableSecondsRemaining { get { return IsVulnerableNow ? Mathf.Max(0f, timer) : 0f; } }
    public bool IsShieldPoweredOff { get { return mode == Mode.PowerOff || mode == Mode.Transit || mode == Mode.Line || mode == Mode.Pass || mode == Mode.Pause || mode == Mode.Aim || mode == Mode.Dive || mode == Mode.Open || mode == Mode.Won; } }
    public bool IsDropFeatherWarningOrActive { get { return dropFeatherActive; } }
    public Vector2 CurrentDropFeatherPos { get { return dropFeatherPos; } }

    protected override void Awake()
    {
        hitsToDefeat = 18;
        shieldFrames = WorkshopArt.Frames("ShieldFX", 8);
        clawFrames = WorkshopArt.Frames("Claw", 8);
        dropFeatherFrames = WorkshopArt.Frames("DropFeather", 16);
        diveFxFrames = WorkshopArt.Frames("DiveFX", 16);
        base.Awake();
    }

    protected override void Start()
    {
        base.Start();
        Level04SessionState.PipesEnabled = true;
        for (int i = 0; i < 2; i++)
        {
            int side = i;
            bells[i].onRing = () => OnWorkBellRung(side);
            ports[i].onEnter = () => Enter(side);
            ports[i].onArrive = Arrive;
        }
        Cycle();
    }

    private void OnWorkBellRung(int side)
    {
        if (side != Work || mode != Mode.Lure) return;
        rang = true;
        // Trigger v1.5「听声落羽」at the active bell's pull rope (width 1.5U: 1.0s warning + 0.30s drop)!
        dropFeatherActive = true;
        dropFeatherElapsed = 0f;
        dropFeatherDealtDamage = false;
        dropFeatherPos = new Vector2(bells[side].pullKnotPosition.x, 0f);
    }

    private bool exitNoticeShown;

    public void Cycle()
    {
        rang = false;
        mode = Mode.Lure;
        held = 0f;
        missing = 0f;
        timer = 0f;
        dropFeatherActive = false;
        if (dropFeatherRenderer != null) dropFeatherRenderer.enabled = false;
        if (dropFeatherGroundZone != null) dropFeatherGroundZone.enabled = false;
        if (clawMarkRenderer != null) clawMarkRenderer.enabled = false;
        if (diveFxRenderer != null) diveFxRenderer.enabled = false;

        wall.position = new Vector3(2f * Sign, 5f, 0f);
        transform.position = new Vector3(6f * Sign, 5f, 0f);

        for (int i = 0; i < 2; i++)
        {
            bool on = (i == Work);
            buttons[i].SetActive(on);
            SpriteRenderer btnSr = buttons[i].GetComponentInChildren<SpriteRenderer>();
            if (btnSr != null) btnSr.color = new Color(1f, 0.85f, 0.32f, 1f);
            bells[i].gameObject.SetActive(on);
            helpers[i].gameObject.SetActive(on);
            if (on)
            {
                helpers[i].isArenaSummon = true;
                helpers[i].ResetForTest();
            }
        }
    }

    public void StepPlate(float dt, bool occupied)
    {
        if (mode != Mode.Lure) return;
        held = occupied ? (held + dt) : 0f;
        if (held < 0.29999f) return;

        mode = Mode.PowerOff;
        timer = 5.0f;
        SpriteRenderer btnSr = buttons[Work].GetComponentInChildren<SpriteRenderer>();
        if (btnSr != null) btnSr.color = new Color(0.32f, 1f, 0.68f, 1f);
        helpers[Work].gameObject.SetActive(false);
        bells[Work].gameObject.SetActive(false);
    }

    public void Enter(int side)
    {
        if (mode == Mode.PowerOff && side == Work && timer > 0f)
        {
            mode = Mode.Transit;
        }
    }

    public void Arrive()
    {
        if (mode == Mode.Transit)
        {
            Begin(reverse ? Mode.Line : Mode.Aim, reverse ? 0.90f : 1.10f);
        }
    }

    public void Begin(Mode next, float seconds)
    {
        mode = next;
        timer = seconds;
        damaged = false;
        if (next == Mode.Line)
        {
            transform.position = new Vector3(7f * Sign, 0.80f, 0f);
            to = new Vector2(2.5f * Sign, 0.80f);
        }
        if (next == Mode.Aim)
        {
            transform.position = new Vector3(7f * Sign, 5.0f, 0f);
            to = new Vector2(6f * Sign, 0.75f);
        }
        from = transform.position;
    }

    public void Show()
    {
        if (ports != null && ports.Length == 2)
        {
            bool lockWorkPipe = (mode == Mode.Lure && phaseTransitionTimer <= 0f);
            if (ports[Work] != null)
            {
                ports[Work].lockedByStepButton = lockWorkPipe;
                ports[Work].lockedHintText = "[检修台护罩通电锁管] 先拉铃引工帽猫踩稳踏钮 0.3s 断电！";
            }
            if (ports[1 - Work] != null)
            {
                ports[1 - Work].lockedByStepButton = false;
            }
        }

        bool warn = (mode == Mode.Line || mode == Mode.Aim);
        if (warning != null) warning.enabled = warn;
        if (shadow != null) shadow.enabled = warn;
        if (warn && warning != null && shadow != null)
        {
            warning.SetPosition(0, transform.position);
            warning.SetPosition(1, to);
            bool locked = (mode == Mode.Line) || (timer <= 0.55f);
            Color wc = locked ? new Color(1f, 0.22f, 0.22f, 0.95f) : new Color(1f, 0.82f, 0.25f, 0.65f);
            warning.startColor = warning.endColor = wc;
            shadow.color = wc;
            shadow.transform.position = new Vector3(to.x, 0.10f, 0f);
        }

        // Electric maintenance shield visual along partition / inspection boundary
        if (electricShieldRenderer != null)
        {
            bool shieldOn = !IsShieldPoweredOff && phaseTransitionTimer <= 0f;
            electricShieldRenderer.enabled = shieldOn;
            if (shieldOn)
            {
                electricShieldRenderer.transform.position = new Vector3(2.25f * Sign, 1.9f, 0f);
                if (shieldFrames == null || shieldFrames.Length == 0) shieldFrames = WorkshopArt.Frames("ShieldFX", 8);
                if (shieldFrames != null && shieldFrames.Length > 0)
                {
                    int idx = Mathf.FloorToInt(Time.time * 12f) % shieldFrames.Length;
                    if (shieldFrames[idx] != null) electricShieldRenderer.sprite = shieldFrames[idx];
                }
            }
        }

        // Vulnerability Claw Mark (破绽爪印 Claw01..08) during 2.5s Open state!
        if (clawMarkRenderer != null)
        {
            bool showClaw = IsVulnerableNow;
            clawMarkRenderer.enabled = showClaw;
            if (showClaw)
            {
                clawMarkRenderer.transform.position = transform.position + new Vector3(0f, 1.25f, 0f);
                if (clawFrames == null || clawFrames.Length == 0) clawFrames = WorkshopArt.Frames("Claw", 8);
                if (clawFrames != null && clawFrames.Length > 0)
                {
                    int idx = Mathf.FloorToInt(Time.time * 12f) % clawFrames.Length;
                    if (clawFrames[idx] != null) clawMarkRenderer.sprite = clawFrames[idx];
                }
            }
        }

        // Dive FX overlay
        if (diveFxRenderer != null)
        {
            bool showDive = (mode == Mode.Aim || mode == Mode.Dive);
            diveFxRenderer.enabled = showDive;
            if (showDive)
            {
                diveFxRenderer.transform.position = transform.position;
                diveFxRenderer.flipX = reverse;
                if (diveFxFrames == null || diveFxFrames.Length == 0) diveFxFrames = WorkshopArt.Frames("DiveFX", 16);
                if (diveFxFrames != null && diveFxFrames.Length >= 16)
                {
                    int f = mode == Mode.Aim
                        ? Mathf.Clamp(Mathf.FloorToInt((1f - Mathf.Clamp01(timer / 1.1f)) * 7f), 0, 7)
                        : Mathf.Clamp(8 + Mathf.FloorToInt((1f - Mathf.Clamp01(timer / 0.45f)) * 7f), 8, 15);
                    if (diveFxFrames[f] != null) diveFxRenderer.sprite = diveFxFrames[f];
                }
            }
        }

        string[] text =
        {
            "E 拉铃引工帽猫踩钮（注意躲拉绳落羽！）",
            "⚡ 护罩已断电 · 快按 E 穿管！",
            "穿管通行中...",
            "⚠ 折返掠翼横线预警 · 管口起跳！",
            "折返掠翼扫过",
            "准备俯冲...",
            "⚠ 展翼俯冲锁线 · 离开红线落点！",
            "展翼俯冲！",
            "★ 破绽爪印开放 · 按 J 反击！",
            "触碰发光羽毛信物领取 [3键 夜枭滑翔]"
        };

        if (label != null)
        {
            if (phaseTransitionTimer > 0f)
            {
                label.text = "MEOWL   9 / 18   [第二阶段镜像转场 " + phaseTransitionTimer.ToString("0.0") + "s · 左右工作区互换！]";
                label.color = new Color(1f, 0.75f, 0.32f, 1f);
            }
            else
            {
                label.text = "MEOWL    " + remainingHits + " / 18     " + (reverse ? "II" : "I") + "     "
                    + (reward ? "已解锁 [3键 夜枭滑翔] (6/9) · 触碰猫耳出口进入第四关 →" : text[(int)mode])
                    + (timer > 0f && mode != Mode.Transit ? "   " + timer.ToString("0.0") + "s" : "");
                label.color = (mode == Mode.Open || mode == Mode.PowerOff || reward) ? new Color(0.38f, 1f, 0.68f, 1f) : Color.white;
            }
        }

        if (visual != null && mode != Mode.Won)
        {
            if (mode == Mode.Pass)
            {
                int bFrame = Mathf.Clamp(1 + Mathf.FloorToInt((1f - Mathf.Clamp01(timer / 0.65f)) * 15f), 1, 16);
                visual.sprite = WorkshopArt.Get("B03B" + bFrame.ToString("00"));
            }
            else
            {
                visual.sprite = WorkshopArt.Get(mode == Mode.Aim ? "B03A02" : mode == Mode.Dive ? "B03A04" : mode == Mode.Open ? "B03A05" : "B03");
            }
            visual.flipX = reverse;
            visual.color = Time.time < flashUntil ? new Color(1f, 0.38f, 0.38f, 1f) : Color.white;
        }
    }

    private void TickDropFeatherHazard(float dt)
    {
        if (!dropFeatherActive) return;
        dropFeatherElapsed += dt;

        // v1.5 line 407: 预警 1.0 秒后羽毛落下，持续 0.3 秒，宽 1.5 格。只伤玩家，不影响 E11 踩钮！
        if (dropFeatherElapsed >= 1.30f)
        {
            dropFeatherActive = false;
            if (dropFeatherRenderer != null) dropFeatherRenderer.enabled = false;
            if (dropFeatherGroundZone != null) dropFeatherGroundZone.enabled = false;
            return;
        }

        bool isFallingStrike = dropFeatherElapsed >= 1.00f;
        if (dropFeatherFrames == null || dropFeatherFrames.Length == 0) dropFeatherFrames = WorkshopArt.Frames("DropFeather", 16);

        if (dropFeatherGroundZone != null)
        {
            dropFeatherGroundZone.enabled = true;
            dropFeatherGroundZone.transform.position = new Vector3(dropFeatherPos.x, 0.08f, 0f);
            dropFeatherGroundZone.color = isFallingStrike
                ? new Color(1f, 0.22f, 0.20f, 0.92f)
                : new Color(1f, 0.82f, 0.25f, 0.45f + 0.35f * Mathf.Sin(dropFeatherElapsed * 18f));
        }

        if (dropFeatherRenderer != null)
        {
            dropFeatherRenderer.enabled = true;
            float y = isFallingStrike
                ? Mathf.Lerp(2.4f, 0.55f, (dropFeatherElapsed - 1.00f) / 0.30f)
                : 1.95f;
            dropFeatherRenderer.transform.position = new Vector3(dropFeatherPos.x, y, 0f);
            if (dropFeatherFrames != null && dropFeatherFrames.Length >= 16)
            {
                int idx = isFallingStrike
                    ? Mathf.Clamp(8 + Mathf.FloorToInt(((dropFeatherElapsed - 1.00f) / 0.30f) * 7f), 8, 15)
                    : Mathf.Clamp(Mathf.FloorToInt((dropFeatherElapsed / 1.00f) * 7f), 0, 7);
                if (dropFeatherFrames[idx] != null) dropFeatherRenderer.sprite = dropFeatherFrames[idx];
            }
        }

        if (isFallingStrike && !dropFeatherDealtDamage && player != null)
        {
            float dx = Mathf.Abs(player.position.x - dropFeatherPos.x);
            float dy = Mathf.Abs(player.position.y - 0.5f);
            if (dx <= 0.75f && dy <= 1.25f)
            {
                dropFeatherDealtDamage = true;
                PlayerTestHealth pHp = player.GetComponent<PlayerTestHealth>();
                Level04PlayerHUDAndSkills hud = player.GetComponent<Level04PlayerHUDAndSkills>();
                if (pHp != null && (hud == null || !hud.TryAbsorbDamageWithShield()))
                {
                    pHp.TryTakeDamage(new Vector2(dropFeatherPos.x, 1.2f));
                }
            }
        }
    }

    protected override void Update()
    {
        if (Time.timeScale == 0f) return;
        float dt = Application.isPlaying ? Time.deltaTime : 0.05f;

        TickDropFeatherHazard(dt);

        if (phaseTransitionTimer > 0f)
        {
            phaseTransitionTimer -= dt;
            Show();
            if (phaseTransitionTimer <= 0f)
            {
                reverse = true;
                Cycle();
            }
            return;
        }

        Show();

        if (mode == Mode.Won)
        {
            if (!reward && Time.time >= featherPickupUnlockTime && feather != null && Vector2.Distance(player.position, feather.position) < 1.25f)
            {
                Level04SessionState.Feather();
                reward = true;
                feather.gameObject.SetActive(false);
                if (door != null) door.gameObject.SetActive(true);

                // v1.5 line 117: 普通形态首次领技能时若能量不足一次基础费用(25)，补至该值！
                PlayerExtraActions extra = player.GetComponent<PlayerExtraActions>();
                if (extra != null && !extra.IsSuper && extra.Energy < 25f)
                {
                    extra.AddEnergy(25f - extra.Energy);
                }
                Level04PlayerHUDAndSkills hud = player.GetComponent<Level04PlayerHUDAndSkills>();
                if (hud != null)
                {
                    hud.TriggerScreenWhiteFlash(0.20f, "拾取夜枭羽毛信物！已解锁 [3键 夜枭滑翔] (6/9碎片)，走向右侧猫耳出口进入第四关！");
                }
            }
            if (reward && door != null && Vector2.Distance(player.position, door.position) < 1.25f)
            {
                OwlFlight flight = player.GetComponent<OwlFlight>();
                if (flight != null) flight.StopFlight();
                Level04SessionState.SavedLives = player.GetComponent<PlayerTestHealth>().CurrentLives;
                Level04SessionState.SavedEnergy = player.GetComponent<PlayerExtraActions>().Energy;
                NeonCityRoute.ResetQuota();
                if (!XuScene.TryOpen("Level04_NeonCity") && !exitNoticeShown)
                {
                    exitNoticeShown = true;
                    var ui = player.GetComponent<Level04PlayerHUDAndSkills>();
                    if (ui != null) ui.ShowToast("第三关已完成，已保留碎片和滑翔。请在构建中加入第四关。");
                }
            }
            return;
        }

        if (mode == Mode.Lure)
        {
            Level04EnemyAgent e = helpers[Work];
            if (e.IsDead)
            {
                missing += dt;
                if (missing >= 2.0f)
                {
                    e.ResetForTest();
                    rang = false;
                    missing = 0f;
                }
            }
            // Note: ONLY E11 helper can press the button; Hajimi cannot substitute (v1.5 line 407)!
            bool helperOnButton = rang && !e.IsDead
                && Mathf.Abs(e.transform.position.x + 2f * Sign) < 0.35f
                && Mathf.Abs(e.transform.position.y) < 0.25f;
            StepPlate(dt, helperOnButton);
            return;
        }

        if (mode == Mode.Transit) return;

        timer -= dt;
        // v1.5 line 408: 展翼俯冲预警 1.1s，最后 0.55s 锁定落点
        if (mode == Mode.Aim && timer > 0.55f)
        {
            to.x = Mathf.Clamp(player.position.x * Sign, 4.4f, 7.1f) * Sign;
        }

        if (mode == Mode.Pass || mode == Mode.Dive)
        {
            float dur = (mode == Mode.Pass) ? 0.65f : 0.45f;
            transform.position = Vector2.Lerp(from, to, 1f - Mathf.Clamp01(timer / dur));
            if (!damaged && Vector2.Distance(player.position, transform.position) < 1.02f)
            {
                damaged = true;
                PlayerTestHealth pHp = player.GetComponent<PlayerTestHealth>();
                Level04PlayerHUDAndSkills hud = player.GetComponent<Level04PlayerHUDAndSkills>();
                if (pHp != null && (hud == null || !hud.TryAbsorbDamageWithShield()))
                {
                    pHp.TryTakeDamage(transform.position);
                }
            }
        }

        if (timer > 0f) return;

        switch (mode)
        {
            case Mode.PowerOff: Cycle(); break;
            case Mode.Line: Begin(Mode.Pass, 0.65f); break;
            case Mode.Pass: Begin(Mode.Pause, 0.70f); break;
            case Mode.Pause: Begin(Mode.Aim, 1.10f); break;
            case Mode.Aim: Begin(Mode.Dive, 0.45f); break;
            case Mode.Dive: Begin(Mode.Open, 2.50f); break;
            case Mode.Open:
                if (remainingHits <= 9 && !reverse)
                {
                    if (Application.isPlaying)
                    {
                        phaseTransitionTimer = 0.80f;
                    }
                    else
                    {
                        reverse = true;
                        Cycle();
                    }
                }
                else
                {
                    Cycle();
                }
                break;
        }
    }

    public override void ReceiveGraze(float damage)
    {
        if (IsVulnerableNow) base.ReceiveGraze(damage);
    }

    public override void ReceiveHit(int comboStep, int hitDamage = 1)
    {
        if (mode != Mode.Open || remainingHits <= 0 || phaseTransitionTimer > 0f) return;

        int dmg = Mathf.Max(1, hitDamage);
        if (player != null)
        {
            Level04PlayerHUDAndSkills hud = player.GetComponent<Level04PlayerHUDAndSkills>();
            if (hud != null) dmg += hud.RegisterPlayerMeleeHitAndCheckBonus(comboStep);
        }

        // v1.5 line 119: 第一阶段阈值(9/18)锁血，多出的伤害不带入第二阶段！
        remainingHits = Mathf.Max(reverse ? 0 : 9, remainingHits - dmg);
        flashUntil = Time.time + 0.14f;

        if (!reverse && remainingHits <= 9)
        {
            pendingHalfGraze = false;
            remainingHits = 9;
            if (Application.isPlaying)
            {
                // Immediately end vulnerability and play 0.8s mirror transition in live PlayMode!
                if (warning != null) warning.enabled = false;
                if (shadow != null) shadow.enabled = false;
                if (clawMarkRenderer != null) clawMarkRenderer.enabled = false;
                if (diveFxRenderer != null) diveFxRenderer.enabled = false;
                mode = Mode.Pause;
                timer = 0f;
                phaseTransitionTimer = 0.80f;
            }
            return;
        }

        if (remainingHits != 0) return;

        // 0 / 18 Victory! Drop official Feather Token + P08 Catnip Bundle on current side!
        mode = Mode.Won;
        timer = 0f;
        dropFeatherActive = false;
        if (dropFeatherRenderer != null) dropFeatherRenderer.enabled = false;
        if (dropFeatherGroundZone != null) dropFeatherGroundZone.enabled = false;
        if (clawMarkRenderer != null) clawMarkRenderer.enabled = false;
        if (diveFxRenderer != null) diveFxRenderer.enabled = false;

        float sideSign = transform.position.x >= 0f ? 1f : -1f;
        float candA = 5.65f * sideSign;
        float candB = 3.55f * sideSign;
        float chosenFeatherX = (player != null && Mathf.Abs(player.position.x - candA) < 1.75f) ? candB : candA;
        float chosenP08X = Mathf.Abs(chosenFeatherX - candA) < 0.1f ? (2.85f * sideSign) : (5.85f * sideSign);
        featherPickupUnlockTime = Application.isPlaying ? (Time.time + 0.50f) : 0f;

        if (feather != null)
        {
            feather.position = new Vector3(chosenFeatherX, 0.78f, 0f);
            feather.gameObject.SetActive(true);
        }
        if (catnipP08Object != null)
        {
            catnipP08Object.transform.position = new Vector3(chosenP08X, 0.65f, 0f);
            catnipP08Object.SetActive(true);
        }
        if (visual != null) visual.enabled = false;
        BoxCollider2D bc = GetComponent<BoxCollider2D>();
        if (bc != null) bc.enabled = false;
    }

    public override void Push(int direction, float speed, float upSpeed, PlayerExtraActions source) { }
    public override void DefeatByEnvironment() { }
}
}
