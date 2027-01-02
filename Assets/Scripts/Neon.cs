using System;
using System.Collections.Generic;

namespace Paws
{
    // 04B runs on Motor's fixed 50 Hz clock. All delays are measured from
    // state entry (frame zero), independently of the render frame rate.
    public sealed partial class Battle
    {
        public bool NeonFatal;
        public string NeonState => step;
        public int NeonFrame { get; private set; }
        public int Clears { get; private set; }
        public int Breaks { get; private set; }
        internal int BrokenPlate { get; private set; } = -1;
        public int NeonMisses { get; private set; }
        public bool Shielded { get; private set; }
        public int LitPlate { get; private set; } = -1;
        public int BreathDir => side;
        // The 750 ms sample falls between two 20 ms ticks. Interpolate the
        // target there and carry the sub-tick remainder into the flight.
        const int TickMs = (int)(Motor.Dt * 1000f + .5f);
        const int LockMs = 750, TakeoffMs = LockMs + 700, FlightMs = 460;
        public const int JumpLockFrame = (LockMs + TickMs - 1) / TickMs;
        public const int JumpTakeoffFrame = (TakeoffMs + TickMs - 1) / TickMs;
        const float LockFraction = (LockMs - (JumpLockFrame - 1) * TickMs) / (float)TickMs;
        public float JumpWindup => NeonFrame * TickMs / (float)TakeoffMs;
        int AirborneMs => (JumpTakeoffFrame + NeonFrame) * TickMs - TakeoffMs;
        public float JumpFlightTime => AirborneMs * .001f;
        public bool NeonLocked => state == State.Leap || (state == State.Aim && NeonFrame >= JumpLockFrame);
        // The aim, the warning art and the damage test all share one locked ray.
        const int FanLockFrame = 25, FanFireFrame = 58, FanEndFrame = 66;
        public float NeonFanX => x;
        public float NeonFanY => y + .88f;
        public float FanRange => 12f;
        public float FanHalf => (float)(20 * Math.PI / 180);
        public float FanAngle { get; private set; }
        public bool FanLocked => second && state == State.Breath && NeonFrame >= FanLockFrame;
        public bool NeonFanLive => FanLocked && NeonFrame >= FanFireFrame && NeonFrame < FanEndFrame;
        // Only the Ready state draws from this stream, once per decision.
        // Use the run seed once it has been supplied by Game.Load.
        System.Random attackRng;
        int readyFrames;

        readonly float[] hp17 = { 4, 4 };
        readonly float[] aim17 = new float[2];
        readonly int[] wind17 = { -1, -1 };
        public readonly List<Shot> Waves = new List<Shot>(4);
        public int GuardCount => (hp17[0] > 0 ? 1 : 0) + (hp17[1] > 0 ? 1 : 0);
        public float GuardHP(int i) => hp17[i];
        public float GuardAim(int i) => aim17[i];
        public int GuardWind(int i) => wind17[i];
        Anchor Guard(int i) => i == 0 ? minionA : minionB;
        int volleyFrame;

        const int WarningTicks = 45, EndTicks = 100;
        int energized, recovery;
        bool shockedPlayer;
        Anchor plateA, plateB;
        Anchor Panel(int i) => i == 0 ? plateA : plateB;
        public float NeonPlateX(int i) => Panel(i).x;
        public float NeonPlateY(int i) => Panel(i).y;
        public float NeonShooterX(int i) => Guard(i).x;
        public float NeonShooterY(int i) => Guard(i).y;
        bool OverPanel(float foot, int i) => Math.Abs(foot - NeonPlateX(i)) <= 1.50001f;
        // A panel has its own clock, including during a leap or a fan attack.
        bool CanSense => Shielded && LitPlate < 0;
        public int PlateFrame => LitPlate < 0 ? -1 : energized;

        public int Plate(int i)
        {
            if (won || !second) return 0;
            if (LitPlate == i) return energized < WarningTicks ? 2 : 3;
            return CanSense ? 1 : 0;
        }
        public float PlateTime(int i)
        {
            if (LitPlate != i) return 0;
            int until = energized < WarningTicks ? WarningTicks : EndTicks;
            return (until - energized) * Motor.Dt;
        }

        void ClearNeon()
        {
            hp17[0] = hp17[1] = 0;
            guardAge[0] = guardAge[1] = -1;
            wind17[0] = wind17[1] = -1;
            Waves.Clear();
            marks.Clear();
            Shielded = shockedPlayer = hit = hurt = false;
            LitPlate = -1;
            energized = NeonMisses = 0;
            FanAngle = 0;
            Source = "";
            tx = ty = 0;
        }
        // A single area hit is tested against both independent guards before
        // the vulnerability starts. No part of that hit spills into the boss.
        bool NeonStrike(float ux, float uy, int face, float reach, float damage)
        {
            if (second || state == State.Intro || GuardCount == 0) return false;
            bool connected = false;
            for (int i = 0; i < 2; ++i)
            {
                var a = Guard(i);
                if (hp17[i] <= 0 || !Within(ux, uy, face, reach, a.x, a.y)) continue;
                hp17[i] = Math.Max(0, hp17[i] - damage);
                connected = true;
                if (hp17[i] == 0) { wind17[i] = -1; guardAge[i] = -1; helperDefeated?.Invoke(); }
                cue?.Invoke(hp17[i] == 0 ? "neonOut" : "neonHit", a.x, a.y + .5f, ux < a.x ? 1 : -1, 1);
            }
            if (!connected) return false;
            if (GuardCount == 1 && state == State.Guards) hint = "剩余射手 1";
            if (GuardCount == 0)
            {
                ++Clears;
                Waves.Clear();
                hit = hurt = false;
                tx = x;
                if (y > home.y + .0001f)
                {
                    Set(State.Drop, .2f);
                    hint = "射手已清空，等圆头猫落地";
                }
                else NeonOpen();
            }
            return true;
        }
        // 50 Hz simulation: half of 135 ticks rounded down in phase two.
        int OpenTicks => second ? 67 : 135;
        public float NeonDuration => OpenTicks * Motor.Dt;
        float neonFloor;
        void NeonOpen()
        {
            y = home.y;
            Shielded = false;
            // Even a powered burst needs two breaks to take the last 11 HP.
            neonFloor = second ? Math.Max(0, hp - 6) : split[4];
            Open(NeonDuration);
            hint = "靠近圆头猫，按 J 连抓";
        }
        void NeonHurt(string source,float dx,float dy)
        {
            if (!hurt) Source = source;
            HarmFrom(dx,dy);
        }
        void Summon()
        {
            x = home.x; y = home.y;
            hp17[0] = hp17[1] = 4;
            guardAge[0] = guardAge[1] = -1;
            volleyFrame = 0;
            Set(State.Guards);
            GuardVolley();
        }

        void GuardVolley()
        {
            if (volleyFrame == 250) volleyFrame = 0;
            for (int i = 0; i < 2; ++i)
            {
                int tick = volleyFrame - 50 * i;
                if (hp17[i] <= 0 || tick < 0 || tick > 35) continue;
                if (tick == 0) AcquireGuardTarget(i);
                var a = Guard(i);
                if (tick < 22) aim17[i] = (float)Math.Atan2(py - a.y - .10f, px - a.x);
                wind17[i] = tick < 35 ? tick : -1;
                if (tick == 35)
                    Waves.Add(new Shot { x = a.x, y = a.y + .4f,
                        dx = 6 * (float)Math.Cos(aim17[i]), dy = 6 * (float)Math.Sin(aim17[i]),
                        age = 0, life = 16f / 6, art = "E17shot" });
            }
            if (state != State.Guards) return;
            hint = GuardCount == 1 ? "剩余射手 1" : "击败两只射手，红线锁定后跳开";
            // First leap while the second archer aims. By tick 173 the boss
            // is back in the center. Leave a short beat before the ground hiss.
            if (volleyFrame == 50) StartAim();
            else if (volleyFrame == 180) StartBreath();
        }
        void FlyWaves()
        {
            // Only the flat ground is solid in 04B. One-way shelves let the
            // audio projectiles pass from either direction.
            for (int i = Waves.Count - 1; i >= 0; --i)
            {
                var w = Waves[i];
                float advance = Math.Min(dt, w.life);
                w.x += w.dx * advance; w.y += w.dy * advance;
                w.life -= advance; w.age += advance;
                bool contact = Math.Abs(w.x - px) < .37f && Math.Abs(w.y - py - .27f) < .35f;
                if (contact && w.y >= 0) NeonHurt("耳机音浪",-w.dx,-w.dy);
                if (contact || w.life <= 0 || w.y < 0) Waves.RemoveAt(i);
            }
        }

        void StartBreath()
        {
            side = px < x ? -1 : 1;
            hit = false;
            Set(State.Breath, second ? FanEndFrame * Motor.Dt : 1);
            if (second)
            {
                TrackFan();
                hint = "扇形正在追踪，等方向锁定";
            }
            else hint = "跳起躲开贴地哈气";
        }
        void TrackFan()
        {
            float dx = px - NeonFanX, dy = py + .27f - NeonFanY;
            if (Math.Abs(dx) > .0001f) side = dx < 0 ? -1 : 1;
            if (dx * dx + dy * dy > .000001f)
                FanAngle = (float)Math.Atan2(dy, dx);
        }
        bool InsideFan()
        {
            float dx = px - NeonFanX, dy = py + .27f - NeonFanY;
            float d2 = dx * dx + dy * dy;
            if (Math.Abs(px) > 10 || py + .27f < home.y || d2 > FanRange * FanRange + .0001f) return false;
            // Projection handles both sides of the -pi/pi angular seam.
            double forward = dx * Math.Cos(FanAngle) + dy * Math.Sin(FanAngle);
            return forward + .00001 >= Math.Sqrt(d2) * Math.Cos(FanHalf);
        }
        void FanTick()
        {
            if (!FanLocked) TrackFan();
            if (NeonFrame == FanLockFrame) hint = "方向已锁定，离开扇形或闪避";
            if (NeonFanLive)
            {
                hint = "扇形哈气！";
                if (!hit && InsideFan())
                {
                    hit = true;
                    NeonHurt("扇形哈气",NeonFanX-px,NeonFanY-py-.27f);
                }
            }
            if (NeonFrame >= FanEndFrame) ReadyPlate();
        }
        void StartAim()
        {
            hit = false;
            tx = px; ty = home.y;
            side = px < x ? -1 : 1;
            Set(State.Aim, TakeoffMs * .001f);
            hint = second ? "跳压瞄准中，跑上就绪电板" : "跳压将至，锁定后横移";
        }
        void Sense()
        {
            if (!CanSense || !OnGround) return;
            for (int i = 0; i < 2; ++i)
            {
                if (Math.Abs(py - NeonPlateY(i)) > .0001f || !OverPanel(px, i)) continue;
                LitPlate = i;
                energized = 0;
                shockedPlayer = false;
                return;
            }
        }
        void PowerDown()
        {
            LitPlate = -1;
            energized = 0;
            shockedPlayer = false;
        }
        void RunPlates()
        {
            if (LitPlate < 0) return;
            ++energized;
            if (energized >= EndTicks) { PowerDown(); return; }
            if (energized >= WarningTicks && !shockedPlayer && Touch(NeonPlateX(LitPlate), NeonPlateY(LitPlate), 3, .5f))
            {
                shockedPlayer = true;
                NeonHurt("感应电板",0,-1);
            }
        }
        void ReadyPlate(bool first = false)
        {
            x = home.x; y = home.y;
            Shielded = true;
            readyFrames = first ? 55 : 30;
            Set(State.Ready);
            hint = NeonMisses >= 2 ? "等瞄准圈出现，再把落点引到板上" : "在板边等跳压，扇形变红后躲开";
            Sense();
        }
        void ReturnHome(int frames)
        {
            recovery = frames;
            Set(State.Recover, frames * Motor.Dt);
            hint = LitPlate >= 0 ? "落地时没触电，等下次跳压" : "圆头猫正在回中";
        }
        void NeonLanding()
        {
            x = tx; y = home.y;
            if (Shielded && LitPlate >= 0 && Plate(LitPlate) == 3 && OverPanel(x, LitPlate) && Math.Abs(y - NeonPlateY(LitPlate)) < .5f)
            {
                // The player's electrical hit (if any) has priority over a
                // shield break and is committed by Game immediately after Tick.
                if (hurt && NeonFatal) return;
                BrokenPlate = LitPlate;
                PowerDown();
                ++Breaks;
                NeonMisses = 0;
                cue?.Invoke("shock", x, y + .55f, side, 1);
                NeonOpen();
                return;
            }
            if (Touch(x, y, 2.5f, .86f)) NeonHurt("圆身跳压",0,1);
            if (LitPlate >= 0) ++NeonMisses;
            // Return by volley tick 173, keeping the original tick-180 hiss.
            ReturnHome(27);
        }
        void JumpFlight()
        {
            if (AirborneMs >= FlightMs) { NeonLanding(); return; }
            float arc = AirborneMs / (float)FlightMs;
            x = Mix(ox, tx, arc);
            y = home.y + 12 * arc * (1 - arc);
        }
        void NeonTick()
        {
            Source = "";
            ++NeonFrame;
            // Sense on the very tick a discharge expires, even for the same plate.
            if (second) { RunPlates(); Sense(); }
            if (state == State.Intro)
            {
                if (NeonFrame >= 60) Summon();
                return;
            }
            if (!second && GuardCount > 0)
            {
                FlyWaves();
                ++volleyFrame;
                GuardVolley();
            }
            switch (state)
            {
                case State.Breath:
                    if (second) { FanTick(); break; }
                    if (NeonFrame >= 40 && NeonFrame < 50)
                    {
                        float edge = side * 10;
                        if (!hit && Touch((x + edge) * .5f, 0, Math.Abs(edge - x), .53f))
                        {
                            hit = true;
                            NeonHurt("圆头哈气",-side,0);
                        }
                    }
                    if (NeonFrame >= 50) Set(State.Guards);
                    break;
                case State.Aim:
                    if (NeonFrame <= JumpLockFrame)
                    {
                        tx = NeonFrame == JumpLockFrame ? Mix(tx, px, LockFraction) : px;
                        side = tx < x ? -1 : 1;
                    }
                    if (NeonLocked) hint = second && LitPlate >= 0 && OverPanel(tx, LitPlate)
                        ? "三角已锁定，离开电板" : "落点已锁定，快离开";
                    if (NeonFrame == JumpTakeoffFrame)
                    {
                        Set(State.Leap, FlightMs * .001f);
                        JumpFlight();
                    }
                    break;
                case State.Leap:
                    JumpFlight();
                    break;
                case State.Drop:
                    y = Mix(oy, home.y, NeonFrame / 10f);
                    if (NeonFrame >= 10) NeonOpen();
                    break;
                case State.Open:
                    window = Math.Max(0, OpenTicks - NeonFrame) * Motor.Dt;
                    if (NeonFrame >= OpenTicks)
                    {
                        if (second) ReturnHome(40);
                        else Summon();
                    }
                    break;
                case State.Shift:
                case State.Recover:
                    int total = state == State.Shift ? 40 : recovery;
                    x = Mix(ox, home.x, NeonFrame / (float)total);
                    y = Mix(oy, home.y, NeonFrame / (float)total);
                    if (NeonFrame >= total)
                    {
                        if (second) ReadyPlate(state == State.Shift);
                        else { Set(State.Guards); hint = GuardCount == 1 ? "剩余射手 1" : "击败两只射手"; }
                    }
                    break;
                case State.Ready:
                    if (NeonFrame >= readyFrames)
                    {
                        if (attackRng == null) attackRng = new System.Random(encounterSeed);
                        if (attackRng.Next(2) == 0) StartAim();
                        else StartBreath();
                    }
                    break;
            }
        }
    }
}
