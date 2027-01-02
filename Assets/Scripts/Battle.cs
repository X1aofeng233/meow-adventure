using System;
using System.Collections.Generic;

// Deterministic fixed-step encounter logic. Coordinates use feet, in draw.io units.
// The host owns movement, damage immunity, the room's platforms and all rewards.
namespace Paws
{
    public sealed partial class Battle
    {
        public struct Mark
        {
            public string kind, text;
            public float x, y, w, h;
            public int phase; // idle, warning, damaging, interactable
            public int guardIndex; // For the two independently targeting market archers.
        }

        public readonly List<Mark> marks = new List<Mark>(20);
        public readonly int level;
        public float x, y, hp, maxHp, window, warpX, warpY, protection;
        public int room, energy;
        public int encounterSeed;
        public bool hurt, warp, won, visible = true, landed, transit;
        // Incident direction of the first damaging contact on this tick. Do
        // not infer it later from a projectile that may already be gone.
        internal float HarmX,HarmY;
        void HarmFrom(float dx,float dy)
        {
            if (hurt) return;
            HarmX=dx; HarmY=dy; hurt=true;
        }
        public string hint = "";
        public int locks { get; private set; }
        public bool second { get; private set; }
        public string step { get { return state.ToString(); } }
        public float remaining { get { return left; } }

        // Read-only clocks for presentation. Damage is still driven solely by Zone and Strike.
        public float Elapsed=>t;
        public float Progress=>U;
        public bool FollowUp=>followUp;
        public float TargetX=>tx;
        public float TargetY=>ty;
        public int Facing=>tx<ox?-1:1;
        public int Side=>side;
        public int ShotFacing=>vx<0?-1:1;
        public float AimClock=>Math.Max(0,.7f-shotDelay);
        public float FeatherClock=>Feather?(SteamFrame-20)*.02f:2f;
        public string Opening {get;private set;}
        // This latch belongs to the encounter, not the current counter window.
        public bool PunishedPounce { get; private set; }
        public Action<string,float,float,int,float> cue;
        // Helpers can also disappear on phase changes. Only lethal hits count.
        public Action helperDefeated;
        public Action<string> sound;
        // Unlike roaming foes, these archers keep their target between volleys.
        // The two slots are local to a single market or neon encounter.
        readonly float[] guardAge = { -1, -1 };
        public float GuardAlertAge(int i) => guardAge[i];
        void AcquireGuardTarget(int i)
        {
            if (guardAge[i] >= 0) return;
            guardAge[i] = 0;
            sound?.Invoke("发现目标");
        }
        enum State
        {
            Intro, Shift, Open, Rest,
            Pounce, Jump, Sweep, Swipe, Recover,
            TrackA, PalmA, TrackB, PalmB, WaveTell, Wave, AmbushTell, Ambush,
            VineTell, VineSwipe, PlungeAim, Plunge, ImpactHold,
            SteamPrep, SteamAim, SteamFeint, SteamLock, SteamFall, SteamLift,
            Guards, Drop, Breath, Aim, Leap, Ready, Win,
            Shield, Door, Cabin, Descend, Low, High, Stars, Rush, RushMove, Echo
        }
        State state;
        float left, length, t, px, py, dt, tx, ty, ox, oy, first, other;
        bool interact, hit, followUp, countered;
        int round, misses, side = -1, moveIndex;
        static readonly int[] limit = { 0, 15, 16, 18, 21, 18 };
        static readonly int[] split = { 0, 8, 8, 9, 11, 9 };
        // Named, immutable encounter anchors are resolved once per room load.
        // A missing node keeps the original simulation coordinates, including in pure C# fixtures.
        readonly struct Anchor
        {
            public readonly float x, y;
            public Anchor(float x, float y) { this.x = x; this.y = y; }
        }

        Anchor home, ranger, rangerRight, core, shieldFoot;
        public const float SaucerHeight = 2.08f;
        public float CoreX => core.x;
        public float CoreY => core.y;
        Anchor pipeA, pipeB, minionA, minionB;
        Anchor[] portals, entries, latches;
        Anchor Lock => latches[room - 1];
        Anchor Door => portals[ActiveCabinIndex];

        void BindLayout(Map layout)
        {
            Node Find(string id)
            {
                if (layout != null && layout.actors != null)
                    foreach (var node in layout.actors)
                        if (node.id == id) return node;
                return null;
            }
            Anchor At(string id, float x0, float y0 = 0, float lift = 0)
            {
                var n = Find(id);
                return n == null ? new Anchor(x0, y0) : new Anchor(n.x, n.y + lift);
            }
            switch (level)
            {
                case 1:
                    home = At("arena-v2-n74", 6.6f);
                    ranger = At("arena-v2-n70", -3.3f, 3.2f); rangerRight = At("arena-v2-n71", 3.3f, 3.2f);
                    for (int i = 0; i < 5; i++)
                    {
                        var pack = At("arena-v2-n" + (53 + i * 4), shelfX[i], shelfY[i]);
                        shelfX[i] = pack.x; shelfY[i] = pack.y;
                    }
                    break;
                case 2:
                    home = At("L2-boss-v2-v21", 3.65f);
                    bushes = new[] {
                        At("L2-boss-v2-v5", -6.55f), At("L2-boss-v2-v6", -5.55f, 3.6f), At("L2-boss-v2-v7", -9.6f, 5.5f),
                        At("L2-boss-v2-v14", 6.55f), At("L2-boss-v2-v15", 5.55f, 3.6f), At("L2-boss-v2-v16", 9.6f, 5.5f)
                    };
                    forestTiles = new List<Tile>();
                    if (layout?.tiles != null) forestTiles.AddRange(layout.tiles);
                    else
                    {
                        // Isolated encounter tests have no scene. Give each bush its own supporting ledge.
                        foreach (var a in bushes)
                            forestTiles.Add(new Tile { x=a.x-(a.y==0?5:1.6f), x2=a.x+(a.y==0?5:1.6f), y=a.y, one=a.y>0, h=.4f });
                    }
                    break;
                case 3:
                    home = At("L3-boss-v2-v14", 13, 6.6f);
                    Vents = new[] { At("meowl-vent-A",5).x, At("meowl-vent-B",13).x, At("meowl-vent-C",21).x };
                    break;
                case 4:
                    home = At("L4-boss-v2-v18", 0);
                    plateA = At("L4-boss-v2-v6", -5);
                    plateB = At("L4-boss-v2-v12", 5);
                    minionA = At("L4-boss-v2-v7", -3);
                    minionB = At("L4-boss-v2-v13", 3);
                    break;
                case 5:
                    home = At("L5-boss-v2-v14", 0, SaucerHeight, SaucerHeight);
                    core = At("L5-boss-v2-v15", 0, 4.34f);
                    shieldFoot = At("nova-central", core.x);
                    portals = new[] {
                        At("L5-boss-v2-v4", -7, 2.08f), At("L5-boss-v2-v6", 7, 2.08f),
                        At("L5-boss-v2-v8", -7, 6.24f), At("L5-boss-v2-v10", 7, 6.24f)
                    };
                    entries = new[] {
                        At("L5-cabins-v2-v4",-5.6f), At("L5-cabins-v2-v13",13.1f),
                        At("L5-cabins-v2-v27",-5.6f,-12.5f), At("L5-cabins-v2-v37",14.8f,-12.5f)
                    };
                    latches = new[] {
                        At("L5-cabins-v2-v5",-.22f,3.3f), At("L5-cabins-v2-v14",27.95f),
                        At("L5-cabins-v2-v28",6.2f,-7.1f), At("L5-cabins-v2-v38",27.2f,-6.86f)
                    };
                    pipeA = At("L5-cabins-v2-v21",21.92f,5.71f); pipeB = At("L5-cabins-v2-v22",25.95f);
                    BindBulkhead(layout);
                    break;
            }
        }
        bool Near(Anchor anchor) => Near(anchor.x, anchor.y);
        void Warp(Anchor anchor, float guard = .3f) => Warp(anchor.x, anchor.y, guard);


        public Battle(int level, Map layout = null)
        {
            if (level < 1 || level > 5) throw new ArgumentOutOfRangeException("level");
            this.level = level;
            BindLayout(layout);
            x = home.x; y = home.y;
            hp = maxHp = limit[level];
            if(level==3){SteamRoundStart();return;}
            if(level==5){StartShield();return;}
            Set(State.Intro, 1.20f);
            hint = IntroText();
        }

        string IntroText()
        {
            switch (level)
            {
                case 1: return "等落点锁定，闪开后回身用 J";
                case 2: return "跳过横斩，躲开竖劈，收招时反击";
                case 3: return "将准星引到蒸汽喷口";
                case 4: return "先击败两只射手，音浪锁定后跳开";
                default: return "靠近中央水晶，按住 J 连击";
            }
        }

        void Set(State next, float seconds = 0)
        {
            state = next;
            if (level == 4) NeonFrame = 0;
            t = 0;
            length = left = seconds;
            window = next == State.Open ? seconds : 0;
            ox = x;
            oy = y;
        }

        static float Clamp(float a, float min, float max) { return Math.Max(min, Math.Min(max, a)); }
        static float Mix(float a, float b, float blend) { return a + (b - a) * blend; }
        static float Approach(float a, float b, float step) { return a + Clamp(b - a, -step, step); }
        float U { get { return length > 0 ? Clamp(t / length, 0, 1) : 1; } }
        bool Done { get { return left < .0001f; } }
        bool Near(float mx, float my = 0) { return Math.Abs(px - mx) <= 1.2f && Math.Abs(py - my) <= .95f; }
        void M(string kind, float mx, float my, float w, float h, int phase = 0, string text = "")
        {
            marks.Add(new Mark { kind = kind, x = mx, y = my, w = w, h = h, phase = phase, text = text });
        }
        bool Touch(float mx, float my, float w, float h)
        {
            return Math.Abs(px - mx) <= w * .5f + .295f && py <= my + h && py + .518f >= my;
        }
        void Zone(float mx, float my, float w, float h, bool active, string text = "")
        {
            M("zone", mx, my, w, h, active ? 2 : 1, text);
            if (!active || hit || !Touch(mx, my, w, h)) return;
            hit = true;
            switch (state)
            {
                case State.PalmA: case State.PalmB: case State.ImpactHold:
                case State.High: case State.Stars: HarmFrom(0,1); break;
                case State.Echo: case State.Low: HarmFrom(0,-1); break;
                case State.Wave: case State.Swipe: HarmFrom(x-px,0); break;
                case State.Jump: case State.VineSwipe: case State.RushMove:
                    HarmFrom(Math.Abs(mx-px)<.05f?ox-px:mx-px,my-py); break;
                default: HarmFrom(mx-px,my+h*.5f-py-.3f); break;
            }
        }
        void Warp(float wx, float wy = 0, float guard = .3f)
        {
            warp = true;
            warpX = wx;
            warpY = wy;
            protection = guard;
        }
        void Open(float seconds)
        {
            Opening=step;
            countered = false;
            Set(State.Open, seconds);
            hint = "破绽！靠近按 J 连击";
        }
        void Begin()
        {
            hit = false;
            followUp = false;
            switch (level)
            {
                case 1:
                    if (++round % 2 == 1) ReadyPounce();
                    else
                    {
                        tx = Clamp(x + (px < x ? -8 : 8), -7.8f, 7.8f);
                        Set(State.Sweep, .80f);
                    }
                    break;
                case 2:
                    BeginForest();
                    break;
                case 5:
                    if (!landed) StartShield();
                    else
                    {
                        int technique = moveIndex++ % 3;
                        if (second && technique != 0) technique = 3 - technique;
                        if (technique == 0) Set(State.Low, .85f);
                        if (technique == 1) { first = px; Set(State.Stars, 1.68f); }
                        if (technique == 2) Set(State.Rush, .95f);
                    }
                    break;
            }
        }
        public void Tick(float dt, float px, float py, bool interact)
        {
            for (int i = 0; i < guardAge.Length; ++i)
                if (guardAge[i] >= 0) guardAge[i] += dt;
            StepEncounter(dt,px,py,interact);
            // Update the projectile once, after the target's motion on this tick.
            // This also covers the early returns in Shift, Rest and Open.
            if (WuPush) FlyWuDud();
            RecordBossInk();
        }
        // Presentation samples the completed tick, including late interruptions.
        // The partial call is omitted in standalone, simulation-only builds.
        partial void RecordBossInk();
        void StepEncounter(float dt, float px, float py, bool interact)
        {
            hurt = warp = false;
            HarmX=HarmY=0;
            energy = 0;
            protection = 0;
            marks.Clear();
            if (won) return;
            this.px = px; this.py = py; this.dt = dt; this.interact = interact;
            if(level==3){SteamStep();return;}
            if (level == 2)
            {
                WuBlock = Math.Max(0, WuBlock - dt);
                WuBreak = Math.Max(0, WuBreak - dt);
                ForestProps();
                if (wuTime > 0) { WuRecover(); return; }
            }
            t += dt;
            left = Math.Max(0, length - t);
            if (level == 4) { NeonTick(); return; }
            if (state == State.Intro || state == State.Shift || state == State.Rest)
            {
                if (state == State.Shift) hint = level == 2 ? "霸体护罩开启，按 K 推哑弹破盾" : "第二阶段";
                else if (state == State.Rest) hint = "准备躲下一招";
                if (Done) Begin();
                else return;
            }
            if (level == 1) MarketItems();
            if (state == State.Open)
            {
                window = WuShield ? 0 : left;
                hint = WuShield ? WuPlan : "破绽！靠近按 J 连击";
                if (!Done) return;
                misses = countered ? 0 : misses + 1;
                if (level == 2 && second) side = -side;
                if (level == 5) Set(State.Rest, .80f);
                else Begin();
                return;
            }
            switch (level)
            {
                case 1: Market(); break;
                case 2:
                    Forest();
                    break;

                case 5: Star(); break;
            }
        }

        static bool Within(float px, float py, int face, float reach, float mx, float my, float radius = .42f)
        {
            float d = mx - px;
            return (face == 0 || face * d >= -radius) && Math.Abs(d) <= reach + radius
                && Math.Abs(py - my) <= (face == 0 ? Math.Max(1.15f, reach) : 1.15f);
        }
        // Actual secondary target of a successful attack (presentation only).
        public float contactX,contactY;
        public bool Strike(float px, float py, int face, float reach, float damage, bool claw = true)
        {
            if (won || transit || level == 2 && state == State.Shift) return false;
            if (level == 2 && ForestStrike(px, py, face, reach, damage, claw)) return true;
            if (damage <= 0 || WuShield) return false;
            if (level == 4 && state != State.Open)
                return NeonStrike(px, py, face, reach, damage);
            if (state == State.Open && window > 0 && Within(px, py, face, reach, x, y, .68f))
            {
                if (level == 2) damage = 1;
                hp = Math.Max(level == 4 ? neonFloor : second ? 0 : split[level], hp - damage);
                if (level == 1 && Opening == "Jump") PunishedPounce = true;
                countered = true;
                if (hp <= 0)
                {
                    won = true; visible = false;
                    window = 0;
                    marks.Clear();
                    if (level == 2) { wuTime = 0; WuBreak = WuBlock = 0; }
                    if (level == 4) { ClearNeon(); Set(State.Win); }
                    hint = "挑战成功";
                }
                else if (!second && hp <= split[level])
                {
                    second = true;
                    side = 1; round = 0; misses = 0;
                    if (level == 2) { hint = "霸体护罩开启，按 K 推哑弹破盾"; }
                    if (level == 1) { rangerHP = rightHP = 3; shotLife = 0; shotDelay = 2.8f; }
                    if (level == 4) { ClearNeon(); hint = "在电板边等跳压，留意扇形哈气"; }
                    if(level==3)SteamPhase();else Set(State.Shift, .8f);
                }
                return true;
            }
            if(level==5&&!landed)return HitNova(px,py,face,reach);
            if(level==1&&rightHP>0&&Within(px,py,face,reach,rangerRight.x,rangerRight.y)){
                contactX=rangerRight.x;contactY=rangerRight.y+.42f;
                rightHP-=damage;
                if(rightHP<=0){guardAge[1]=-1;helperDefeated?.Invoke();}
                return true;
            }
            if (level == 1 && rangerHP > 0 && Within(px, py, face, reach, ranger.x, ranger.y))
            {
                contactX=ranger.x;contactY=ranger.y+.42f;
                rangerHP -= damage;
                if(rangerHP<=0){guardAge[0]=-1;helperDefeated?.Invoke();}
                return true;
            }
            return false;
        }

        // 1. Market. One hit per pounce; the return pounce gets a fresh latch.
        readonly float[] shelfX = { -6.7f, 6.7f, -3.3f, 3.3f, 0 };
        readonly float[] shelfY = { 1.56f, 1.56f, 4.19f, 4.19f, 4.96f };
        readonly bool[] charge = new bool[5];
        float supply, rangerHP=3, rightHP=3, shotDelay=3.8f, shotLife, sx, sy, vx, vy;
        int packs;
        bool rightTurn;
        System.Random supplies;
        void MarketGuard(int i, Anchor at, bool aiming)
        {
            if (aiming) AcquireGuardTarget(i);
            marks.Add(new Mark { kind = "enemy", x = at.x, y = at.y, w = .9f, h = .9f,
                phase = aiming ? 1 : 0, guardIndex = i, text = "" });
        }
        void MarketItems()
        {
            supply -= dt;
            if (supply <= 0 && packs < 2)
            {
                if(supplies==null)supplies=new System.Random(encounterSeed);
                int nextPack;
                do nextPack=supplies.Next(charge.Length);while(charge[nextPack]);
                charge[nextPack] = true;

                packs++;
                supply = 6;
            }
            for (int i = 0; i < charge.Length; i++)
                if (charge[i])
                {
                    if (Touch(shelfX[i], shelfY[i], .55f, .55f))
                    {
                        cue?.Invoke("energy",shelfX[i],shelfY[i],1,1);
                        charge[i] = false; packs--; energy += 15;
                    }
                    else M("energy", shelfX[i], shelfY[i], .45f, .45f, 3, "+15");
                }
            if (rangerHP > 0 || rightHP>0)
            {
                shotDelay -= dt;
                bool right=rangerHP<=0 || rightHP>0&&rightTurn, aiming=shotDelay<=.70f;
                if(rangerHP>0)MarketGuard(0,ranger,aiming&&!right);
                if(rightHP>0)MarketGuard(1,rangerRight,aiming&&right);
                if (shotDelay <= 0)
                {
                    var source=right?rangerRight:ranger;rightTurn=!right; sx=source.x;sy=source.y+.4f;
                    float a = (float)Math.Atan2(py + .2f - sy, px - sx);
                    vx = 6 * (float)Math.Cos(a); vy = 6 * (float)Math.Sin(a);
                    shotLife = 1.5f; shotDelay = 3.2f;
                }
            }
            if (shotLife > 0)
            {
                shotLife -= dt; sx += vx * dt; sy += vy * dt;
                M("shot", sx, sy, .26f, .26f, 2);
                if (Touch(sx, sy, .26f, .26f)) { HarmFrom(-vx,-vy); shotLife = 0; }
                if(shotLife<=0)cue?.Invoke("foe/vanish",sx,sy,1,1);
            }
        }
        void ReadyPounce()
        {
            hit = false;
            Set(State.Pounce, followUp ? .85f : 1);
        }
        void Market()
        {
            switch (state)
            {
                case State.Sweep:
                case State.Swipe:
                    bool danger = state == State.Swipe;
                    hint = "跳过横扫，再避开扑击";
                    Zone((ox + tx) / 2, 0, Math.Abs(tx - ox), .45f, danger);
                    if (Done) Set(danger ? State.Recover : State.Swipe, danger ? .65f : .20f);
                    break;
                case State.Recover:
                    if (Done) ReadyPounce();
                    break;
                case State.Pounce:
                    if (left > .5f)
                    {
                        tx = Clamp(px, -7.2f, 7.2f);
                        float ax = Math.Abs(tx);
                        ty = py >= 4.9f && ax <= 1.8f ? 4.9f :
                             py >= 3.2f && ax >= 2 && ax <= 4.6f ? 3.2f :
                             py >= 1.5f && ax >= 5.4f ? 1.5f : 0;
                    }
                    hint = left > .5f ? "瞄准中，准备侧移" : "落点锁定，离开黄框";
                    Zone(tx, ty, 1.8f, .85f, false, left > .5f ? "瞄准" : "锁定");
                    if (misses >= 2 && left <= .5f && (!second || followUp))
                        M("pad", tx + (tx > 0 ? -1.6f : 1.6f), ty, .8f, .12f, 3, "回击");
                    if (Done) Set(State.Jump, .35f);
                    break;
                case State.Jump:
                    x = Mix(ox, tx, U); y = Mix(oy, ty, U) + 3 * U * (1 - U);
                    Zone(x, y, 1.8f, .85f, true);
                    if (Done)
                    {
                        if (second && !followUp) { followUp = true; ReadyPounce(); }
                        else Open(second ? 2.2f : 2);
                    }
                    break;
            }
        }


        // 2. Forest. The two bomb sketches are examples. A carrier brings the
        // only live bomb into play, from one of the six bushes in the scene.
        Anchor[] bushes;
        List<Tile> forestTiles;
        Random forestRandom;
        int ambush = -1, carrier = -1;
        float fuse, carrierHp, launchDelay, blast;
        // 83 fixed steps give players one short counterattack before the shield returns.
        const int WuLength = 83;
        public const float WuBreakDuration = WuLength * Motor.Dt;
        int wuTime;
        bool wuKicked;
        float wuLandX, wuLandY;
        public int WuBreaks { get; private set; }
        public float WuSeconds => wuTime * Motor.Dt;
        public float WuBlock { get; private set; }
        public float WuBreak { get; private set; }
        public bool WuShield => level == 2 && second && !won && wuTime == 0;
        public bool WuPush => level == 2 && !won && dud != null && wuKicked;
        const float WuSpeed = 34f, WuCenter = .355f;
        readonly Anchor[] wuTrail = new Anchor[8];
        public int WuTrailCount { get; private set; }
        public float WuTrailX(int i) => wuTrail[i].x;
        public float WuTrailY(int i) => wuTrail[i].y;
        public float WuTargetX => !visible && ambush >= 0 ? bushes[ambush].x : x;
        public float WuTargetY => (!visible && ambush >= 0 ? bushes[ambush].y : y) + .84f;
        public bool WuDudReady => dud != null && !wuKicked && launchDelay <= .12001f;
        public bool WuHasDud => dud != null;
        public bool WuCarrier => carrier >= 0 && fuse > 0;
        string WuPlan => dud != null ? "面向哑弹按 K，自动追踪老吴" :
            WuCarrier ? "点火前用 J 击败携弹怪，取得哑弹" : "避开爆炸，等下一只携弹怪";

        void FlyWuDud()
        {
            // Aim at the live body, independent of the kick direction. During a
            // phase-one ambush follow the marked bush until the boss reappears.
            float dx=WuTargetX-dud.x, dy=WuTargetY-(dud.y+WuCenter);
            float distance=(float)Math.Sqrt(dx*dx+dy*dy);
            float travel=Math.Min(distance,WuSpeed*dt);
            if (distance>.00001f)
            {
                if (WuTrailCount<wuTrail.Length) ++WuTrailCount;
                for (int j=WuTrailCount-1;j>0;--j) wuTrail[j]=wuTrail[j-1];
                wuTrail[0]=new Anchor(dud.x,dud.y+WuCenter);
                dud.x+=dx*travel/distance;
                dud.y+=dy*travel/distance;
            }
            // Clamp the final step so a fast projectile cannot pass through
            // the target. Only a shielded hit changes the boss's attack cycle.
            if (visible && state!=State.Shift && distance-travel <= (WuShield?1.1f:.72f))
            {
                DetonateWu();
                return;
            }
            M("dud",dud.x,dud.y,.58f,.71f,2);
        }
        void DetonateWu()
        {
            burst = new Anchor(dud.x,dud.y); blast=.4f;
            dud=null; wuKicked=false; WuTrailCount=0; launchDelay=0;
            if (!WuShield)
            {
                M("burst",burst.x,burst.y,3.1f,1.65f);
                return;
            }
            marks.RemoveAll(m=>m.kind=="dud" || m.kind=="zone" || m.kind=="burst");
            M("burst",burst.x,burst.y,3.1f,1.65f);
            ++WuBreaks; wuTime=WuLength; WuBreak=.5f; WuBlock=0;
            hit=hurt=false;
            // A push can intercept the vine swing. Settle on a real ledge.
            float oldX=px, oldY=py;
            px=x; py=y;
            ForestTarget(); wuLandX=tx; wuLandY=ty;
            px=oldX; py=oldY;
            Open(WuBreakDuration);
            hint="护罩炸开！靠近按住 J 连抓";
            // Breaking the shield opens the window but does not remove HP.
            // F337 and F338 draw the crack and landing, without a claw hit.
        }
        void WuRecover()
        {
            --wuTime;
            t = (WuLength-wuTime)*Motor.Dt;
            left=window=WuSeconds;
            float u=Math.Min(1,t/.16f);
            x=Mix(ox,wuLandX,u); y=Mix(oy,wuLandY,u*u);
            if (wuTime>0)
            {
                hint=wuTime>50 ? "护罩炸开！靠近按住 J 连抓" : "护罩即将恢复，抓紧反击";
                return;
            }
            side=-side; hit=false; BeginForest();
            hint="护罩已恢复，再次推哑弹破盾";
        }
        Motor dud;
        Anchor burst;
        public float Fuse => Math.Max(0, fuse);
        public float BlastAge => .40f - blast;

        void BeginForest()
        {
            if (forestRandom == null) forestRandom = new Random(encounterSeed);
            if (carrier < 0 && dud == null)
            {
                carrier = forestRandom.Next(bushes.Length);
                carrierHp = 2;
                fuse = 6.5f;
            }
            if (second)
            {
                Set(State.VineTell, 1.15f);
                return;
            }
            if (round++ == 0) Set(State.TrackA, 1.05f);
            else Set(State.WaveTell, .94f);
        }

        // Visual size only. Ground bushes use the same span as the middle ledges.
        public static void WuBushSize(IList<Tile> tiles, float x, float y, out float width, out float height)
        {
            float span = 4f;
            for (int i = 0; i < tiles.Count; i++)
            {
                var tile = tiles[i];
                if (tile.one && x >= tile.x && x <= tile.x2 && Math.Abs(tile.y - y) < .01f)
                {
                    span = tile.x2 - tile.x;
                    break;
                }
            }
            width = span * (2f / 3f);
            height = width * (46f / 104f);
        }

        void ForestProps()
        {
            for (int i = 0; i < bushes.Length; i++)
            {
                var a = bushes[i];
                WuBushSize(forestTiles, a.x, a.y, out float bushW, out float bushH);
                M("bush", a.x, a.y, bushW, bushH, state==State.AmbushTell && i==ambush ? 1 : 0);
            }
            if (blast > 0)
            {
                blast -= dt;
                M("burst", burst.x, burst.y, 3.1f, 1.65f);
            }
            if (carrier >= 0)
            {
                var a = bushes[carrier];
                if (state != State.Shift) fuse -= dt;
                if (fuse > 0)
                    M("carrier", a.x, a.y, 1, .94f, fuse <= 1.2f ? 1 : 0);
                else if (fuse > -1)
                {
                    M("lit", a.x, a.y, .65f, .76f);
                    M("zone", a.x, a.y, 3.1f, 1.65f, 1);
                }
                else
                {
                    burst = a; blast = .4f;
                    M("zone", a.x, a.y, 3.1f, 1.65f, 2);
                if (Touch(a.x, a.y, 3.1f, 1.65f)) HarmFrom(a.x-px,a.y-py);
                    carrier = -1;
                }
            }
            if (dud == null || wuKicked) return;
            launchDelay -= dt;
            // The unarmed dud and J uppercut still use ordinary floor physics.
            dud.Step(forestTiles, default);
            if (dud.y < -2.7f) { dud = null; wuKicked = false; return; }
            M("dud", dud.x, dud.y, .58f, .71f, launchDelay>0 ? 3 : 0);
        }

        bool ForestStrike(float px, float py, int face, float reach, float damage, bool claw)
        {
            // During a counter window a claw aimed at the boss takes priority.
            if (damage>0 && Within(px,py,face,reach,x,y,.68f))
            {
                if (window>0 && !WuShield) return false;
                if (WuShield) WuBlock=.24f;
            }
            if (carrier>=0 && fuse>0 && damage>0)
            {
                var a = bushes[carrier];
                if (!Within(px,py,face,reach,a.x,a.y)) return false;
                contactX=a.x;contactY=a.y+.47f;
                carrierHp -= damage;
                if (carrierHp <= 0)
                {
                    carrier = -1;
                    helperDefeated?.Invoke();
                    dud = new Motor { speed=6.6f, airAccel=0 };
                    dud.Place(a.x, a.y, Motor.Ground(forestTiles, a.x, a.y));
                    launchDelay = .26f; wuKicked = false; WuTrailCount = 0;
                }
                return true;
            }
            bool kick = !claw && damage == 0;
            if (dud == null || wuKicked || launchDelay > .00001f || face == 0 || !(claw || kick) ||
                !Within(px,py,face,reach,dud.x,dud.y)) return false;
            contactX=dud.x;contactY=dud.y+.31f;
            dud.floor = null;
            if (kick)
            {
                wuKicked=true; WuTrailCount=0;
                dud.vx=dud.vy=0;
                return true;
            }
            dud.vx = face * 2.6f;
            dud.vy = 11.8f;
            launchDelay = .36f;
            return true;
        }

        void ForestTarget()
        {
            // A jump over the central opening must never leave a stunned boss
            // hanging in the void. Lock to the nearest real landing surface.
            float distance = float.PositiveInfinity;
            foreach (var tile in forestTiles)
            {
                if (tile.y > py + .08f || tile.h < .3f) continue;
                float target = Clamp(px, tile.x+.47f, tile.x2-.47f);
                float cost = Math.Abs(target-px)*5 + Math.Abs(tile.y-py);
                if (cost >= distance) continue;
                distance = cost; tx = target; ty = tile.y;
            }
            if (float.IsPositiveInfinity(distance)) { tx=home.x; ty=home.y; }
        }

        // Pendulum pivot above the crown, with a fast pass near the ground.
        public float SwingX(float u) => side * 11.4f * (float)Math.Sin(-1.04 * Math.Cos(Math.PI*u));
        public static float SwingY(float u) => 11.52f - 11.4f * (float)Math.Cos(1.04 * Math.Cos(Math.PI*u));

        void Forest()
        {
            switch (state)
            {
                case State.TrackA:
                case State.TrackB:
                    bool horizontal = state == State.TrackA;
                    if (left>.52f) ForestTarget();
                    x = Mix(ox, tx, U);
                    y = Mix(oy, ty, U) + 5*U*(1-U);
                    hint = horizontal ? "横斩将至，跳起来" : "竖劈锁定后向侧面撤";
                    M("zone",tx,ty,horizontal?4.8f:1.8f,horizontal?.58f:3.4f,1,left>.52f?"":"锁定");
                    if (Done) Set(horizontal ? State.PalmA : State.PalmB, .22f);
                    break;
                case State.PalmA:
                    Zone(tx,ty,4.8f,.58f,true);
                    if (Done) { hit=false; Set(State.TrackB,.98f); }
                    break;
                case State.PalmB:
                    Zone(tx,ty,1.8f,3.4f,true);
                    if (Done) Open(2.5f);
                    break;
                case State.WaveTell:
                case State.Wave:
                    hint = "跳过气浪，留意发亮的草丛";
                    Zone(0,0,26,.46f,state==State.Wave);
                    if (!Done) break;
                    if (state==State.WaveTell) Set(State.Wave,.24f);
                    else
                    {
                        int pick = forestRandom.Next(bushes.Length);
                        while (pick == ambush || pick == carrier) pick = (pick+1)%bushes.Length;
                        ambush = pick;
                        visible = false; hit = false;
                        Set(State.AmbushTell,1.05f);
                    }
                    break;
                case State.AmbushTell:
                case State.Ambush:
                    var a = bushes[ambush];
                    hint = "发亮的草丛有伏击，快离开";
                    Zone(a.x,a.y,3.3f,1.44f,state==State.Ambush);
                    if (!Done) break;
                    if (state==State.AmbushTell)
                    {
                        x=a.x; y=a.y; visible=true;
                        Set(State.Ambush,.32f);
                    }
                    else { hit=false; Set(State.TrackA,1.05f); }
                    break;
                case State.VineTell:
                    hint = dud!=null ? "对着哑弹按 K，可追击荡藤中的老吴" :
                        carrier>=0 && fuse>0 ? "避开荡藤，点火前用 J 击败携弹怪" : "躲开荡藤，留意坠击落点";
                    x = Mix(ox,SwingX(0),U);
                    y = Mix(oy,SwingY(0),U) + 4*U*(1-U);
                    if (Done) Set(State.VineSwipe,1.74f);
                    break;
                case State.VineSwipe:
                    x = SwingX(U); y = SwingY(U);
                    Zone(x,y,2.25f,.94f,true);
                    if (Done) { hit=false; Set(State.PlungeAim,1.64f); }
                    break;
                case State.PlungeAim:
                    bool locked = left<=.68f;
                    if (!locked) ForestTarget();
                    x = Mix(ox,tx,Math.Min(1,U*1.55f));
                    y = Mix(oy,Math.Min(7.5f,ty+4.8f),U)+2*U*(1-U);
                    hint = locked ? "红柱锁定，立刻撤开" :
                        dud!=null ? "按 K 推弹追击，注意躲开红柱" : "等光柱变红再撤，留意携弹怪";
                    M("zone",tx,ty,2.5f,Math.Max(1.8f,y-ty),1,locked?"锁定":"");
                    if (Done) Set(State.Plunge,.3f);
                    break;
                case State.Plunge:
                    y = Mix(oy,ty,U*U);
                    M("zone",tx,ty,2.5f,1.45f,1,"锁定");
                    if (!Done) break;
                    Set(State.ImpactHold,.18f);
                    break;
                case State.ImpactHold:
                    Zone(tx,ty,2.5f,1.45f,true);
                    if (!Done) break;
                    if (!hit)
                    {
                        // Keep the original recovery. The shield still blocks all
                        // normal damage even while the boss is standing still.
                        Set(State.Open,2.7f); window=0; countered=false;
                        hint=WuPlan;
                    }
                    else { side=-side; Set(State.Rest,.8f); }
                    break;
            }
        }

        float pipeCD;
        void Star(){
            switch(state){
                case State.Shield: case State.Door: case State.Cabin: OrbitStep();break;
                case State.Descend:
                    hint = "四颗水晶已碎，准备地面战";
                    y = Mix(oy, 0, U);
                    if (Done) Begin();
                    break;
                case State.Low:
                    hint = "低扫射，跳起";
                    Zone(0, 0, 18, .45f, Done);
                    if (Done) {cue?.Invoke("starline",0,0,1,18);Set(State.High, .75f);}
                    break;
                case State.High:
                    hint = "高扫射，落地";
                    Zone(0, 1, 18, 2.3f, Done);
                    if (Done) {cue?.Invoke("starline",0,1,1,18);Open(1.6f);}
                    break;
                case State.Stars:
                    hint = "连续两次，跑出星标";
                    if (t < .65f) other = px;
                    if (t < 1.03f) Zone(first, 0, 2.2f, 1.1f, t >= .85f, "1");
                    if (t >= .65f) Zone(other, 0, 2.2f, 1.1f, t >= 1.5f, "2");
                    if (Done) Open(1.8f);
                    break;
                case State.Rush:
                    hint = "越过突进，再跳过回波";
                    if (left > .5f) tx = Clamp(x + (px < x ? -5 : 5), -7.5f, 7.5f);
                    Zone((x + tx) / 2, 0, Math.Abs(x - tx) + .8f, .85f, false, tx < x ? "←" : "→");
                    if (Done) Set(State.RushMove, .45f);
                    break;
                case State.RushMove:
                    x = Mix(ox, tx, U);
                    Zone(x, 0, 1.45f, .85f, true);
                    if (Done) { first = ox; hit = false; Set(State.Echo, .9f); }
                    break;
                case State.Echo:
                    hint = "跳过回波";
                    Zone((first + x) / 2, 0, Math.Abs(first - x) + .8f, .48f, left <= .15f);
                    if (Done) Open(2.2f);
                    break;
            }
        }
    }
}
