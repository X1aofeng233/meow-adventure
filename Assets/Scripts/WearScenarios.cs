#if PAWS_REPLAY
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Paws {
public sealed partial class Adventure {
    void InitWearProbe() {
        var args = Environment.GetCommandLineArgs();
        int flag = Array.IndexOf(args, "-wearProbe");
        if (flag < 0 || replaying) return;
        sandbox = true;
        enabled = false;
        mute = true;
        lowFX = false;
        resume = null;
        if (flag + 1 >= args.Length) {
            Debug.LogError("Missing output folder for -wearProbe");
            Application.Quit(7);
            return;
        }
        StartCoroutine(WearDriver(args[flag + 1]));
    }

    IEnumerator WearDriver(string output) {
        for (int n = 0; n < 5; n++) yield return null;
        var cases = WearCases(output);
        int captures = 0;
        while (true) {
            bool done;
            try {
                done = !cases.MoveNext();
                if (!done) {
                    WearCapture(output, (string)cases.Current);
                    captures++;
                }
            } catch (Exception e) {
                Debug.LogException(e);
                Application.Quit(7);
                yield break;
            }
            if (done) break;
            yield return null;
        }
        Debug.Log($"WEAR PROBE PASS casts=40 captures={captures}");
        Application.Quit(0);
    }

    void WearCapture(string output, string name) {
        var cam = world.Cam;
        var old = cam.targetTexture;
        var previous = RenderTexture.active;
        var target = RenderTexture.GetTemporary(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32);
        var tex = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try {
            cam.targetTexture = target;
            levelVersion = -1;
            RenderWorld();
            if (!name.StartsWith("scene-")) {
                // Keep the live scene and animation, framing the actor for pixel inspection.
                layer.Begin(cam);
                layer.End();
                cam.orthographicSize = 1.28f;
                cam.transform.position = new Vector3(g.p.x, g.p.y + .42f, -10);
            }
            cam.Render();
            RenderTexture.active = target;
            tex.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(output, name + ".png"), tex.EncodeToPNG());
            Debug.Log($"WEAR SNAP {name} {target.width}x{target.height} mode={mode} page={g.page} suit={g.r.Suit} action={g.act} power={g.r.power:F2}");
        } finally {
            RenderTexture.active = previous;
            cam.targetTexture = old;
            RenderTexture.ReleaseTemporary(target);
            Destroy(tex);
        }
    }

    static void RequireWear(bool ok, string msg) {
        if (!ok) throw new InvalidOperationException("Wear scenario failed: " + msg);
    }

    void WearStart(int suit, bool power, int level = 5) {
        StartRun(new Run {
            level = level, seed = 393, coins = 86, hp = 8, energy = 100,
            unlocked = level - 1, mask = (1 << (2 * level - 2)) - 1,
            set = new[] { suit, suit, suit }, power = power ? 12 : 0
        }, false);
        g.invul = 0;
        g.p.face = 1;
    }

    void WearTicks(int count, Keys input = default) {
        for (int i = 0; i < count; i++) g.Tick(input);
    }

    IEnumerator WearCases(string output) {
        Directory.CreateDirectory(output);
        WearStart(1, false, 1);
        RenderWorld();
        world.VerifyOutfits(output);
        var names = new[] { "dash", "slam", "glide", "hiss" };
        int casts = 0;
        for (int suit = 1; suit <= 5; suit++) {
            for (int form = 0; form < 2; form++) {
                bool power = form == 1;
                string prefix = "Q0" + suit + (power ? "-super-" : "-normal-");
                WearStart(suit, power, suit);
                yield return prefix + "idle";
                for (int skill = 1; skill <= 4; skill++) {
                    WearStart(suit, power);
                    string label = prefix + names[skill - 1];
                    if (skill == 3) {
                        g.Tick(new Keys { jump = true });
                        WearTicks(6);
                        RequireWear(g.p.floor == null && g.p.y > g.ay, label + " jump");
                    }
                    int expectedEnergy = g.r.energy - g.r.Cost(skill - 1);
                    g.Cast(skill);
                    RequireWear(g.r.cd[skill - 1] > 0 && g.r.energy == expectedEnergy, label + " cooldown/energy");
                    WearTicks(skill == 2 ? 18 : 6);
                    RequireWear(g.r.Suit == suit && (g.r.power > 0) == power && g.page == Page.Play, label + " state");
                    RequireWear(skill == 3 ? g.glide > 0 && g.p.airGlide : g.act == names[skill - 1], label + " action");
                    casts++;
                    Debug.Log($"WEAR CAST {label} time={g.actTime:F2} glide={g.glide:F2} energy={g.r.energy}");
                    yield return label;
                }
            }
        }
        RequireWear(casts == 40, "skill matrix");
        for (int form = 0; form < 2; form++) {
            bool power = form == 1;
            string prefix = power ? "mix-super-" : "mix-normal-";
            WearStart(3, power);
            g.r.set = new[] { 5, 1, 4 };
            WearTicks(7, new Keys { dx = 1 });
            RequireWear(g.p.vx > 0 && g.p.floor != null, prefix + "run");
            yield return prefix + "run";
            g.Tick(new Keys { jump = true });
            WearTicks(4);
            RequireWear(g.p.floor == null && g.p.vy > 0, prefix + "jump");
            yield return prefix + "jump";
            g.Tick(new Keys { jump = true });
            WearTicks(5);
            RequireWear(g.p.jumps == 2 && g.p.vy > 0, prefix + "double");
            yield return prefix + "double";
            WearStart(2, power);
            g.r.set = new[] { 4, 2, 3 };
            g.p.face = -1;
            g.Tick(new Keys { claw = true });
            WearTicks(7);
            RequireWear(g.act == "j1" && g.AttackDirection < 0, prefix + "j1");
            yield return prefix + "j1";
            g.Tick(new Keys { roll = true });
            WearTicks(4);
            RequireWear(g.act == "roll" && g.AttackDirection < 0, prefix + "roll");
            yield return prefix + "roll";
            WearStart(5, power);
            g.Load(true);
            g.won = g.token = true;
            g.ending = 1.15f;
            yield return power ? "scene-super-purr" : "scene-normal-purr";
        }
        WearStart(4, false);
        g.Tick(new Keys { super = true });
        WearTicks(15);
        RequireWear(g.r.power > 0 && g.Since("transform") < .856f, "transformation");
        yield return "Q04-transform";
        WearStart(1, false, 1);
        g.r.set = new[] { 1, 3, 2 };
        yield return "scene-mix";
        Switch("route");
        yield return "scene-map";
        Switch("pause");
        yield return "scene-pause";
        Switch("game");
        g.store = new Store(g.r, 393);
        g.store.set[0] = 5;
        g.page = Page.Store;
        selection = 3;
        yield return "scene-shop";
        RequireWear(g.r.set[0] == 1 && g.r.set[1] == 3 && g.r.set[2] == 2, "shop preview mutated gear");
        RequireWear(g.store.Buy(3) && g.r.set[0] == 5 && g.r.set[1] == 3 && g.r.set[2] == 2, "shop purchase");
        g.page = Page.Play;
        yield return "mix-purchased";
    }
}
}
#endif
