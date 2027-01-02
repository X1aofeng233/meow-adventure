using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Paws
{
    // The hero and every accessory use the same 160 x 120 canvas and exposure times.
    // Sprite rectangles are trimmed in the atlas. Offsets restore the original canvas.
    public static class Wardrobe
    {
        internal sealed class Cell
        {
            public Rect rect;
            public Vector2 offset;
            public bool underlay;
            Sprite sprite;

            public Sprite Image
            {
                get
                {
                    if (!sprite)
                    {
                        sprite = Sprite.Create(underlay ? bases : layers, rect, new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
                        sprite.name = "wear:" + (int)rect.x + "," + (int)rect.y;
                    }
                    return sprite;
                }
            }
        }

        internal sealed class Frame
        {
            public int until;
            public Cell body, front;
            public readonly Cell[] pieces = new Cell[15];
        }

        internal struct Outfit
        {
            public Frame frame;
            public int head, neck, tail;
            public Cell Part(int slot)
            {
                int set = slot == 0 ? head : slot == 1 ? neck : tail;
                return set >= 1 && set <= 5 ? frame.pieces[(set - 1) * 3 + slot] : null;
            }
        }

        static readonly Dictionary<string, Frame[]> tracks = new Dictionary<string, Frame[]>(StringComparer.OrdinalIgnoreCase);
        static Texture2D layers, bases;
        static bool ready;

        static void Load()
        {
            const string path = "Art/Wear/Action";
            var file = Resources.Load<TextAsset>(path + "Index");
            layers = Resources.Load<Texture2D>(path + "Layers");
            bases = Resources.Load<Texture2D>(path + "Base");
            if (!file || !layers || !bases)
            {
                Debug.LogError("Missing wardrobe atlas or index under " + path);
                return;
            }
            using (var reader = new StringReader(file.text))
            {
                var cells = new Cell[int.Parse(reader.ReadLine()) + 1];
                // 0 means transparent. Atlas coordinates start at bottom left, source at top left.
                for (int n = 1; n < cells.Length; n++)
                {
                    var a = reader.ReadLine().Split('\t');
                    int w = int.Parse(a[3]), h = int.Parse(a[4]);
                    cells[n] = new Cell {
                        underlay = a[0] == "1",
                        rect = new Rect(int.Parse(a[1]), int.Parse(a[2]), w, h),
                        offset = new Vector2(int.Parse(a[5]) + w * .5f - 80, 60 - int.Parse(a[6]) - h * .5f) * .01f
                    };
                }
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.Length == 0) continue;
                    var a = line.Split('\t');
                    var frames = new Frame[int.Parse(a[1])];
                    int j = 2;
                    for (int i = 0; i < frames.Length; i++)
                    {
                        var f = frames[i] = new Frame {
                            until = int.Parse(a[j++]), body = cells[int.Parse(a[j++])], front = cells[int.Parse(a[j++])]
                        };
                        for (int k = 0; k < f.pieces.Length; k++) f.pieces[k] = cells[int.Parse(a[j++])];
                    }
                    tracks.Add(a[0], frames);
                }
            }
            tracks["recover"] = tracks["idle"];
            tracks["superIdle"] = tracks["superRecover"] = tracks["super"];
            tracks["superAttack"] = tracks["superJ1"];
            ready = true;
        }

        internal static Outfit Sample(Run run, string clip, float seconds, int slot = -1, int set = 0)
        {
            var o = new Outfit {
                head = slot == 0 ? set : run.set[0],
                neck = slot == 1 ? set : run.set[1],
                tail = slot == 2 ? set : run.set[2]
            };
            if (o.head == 0 && o.neck == 0 && o.tail == 0) return o;
            if (!ready) Load();
            if (!tracks.TryGetValue(clip, out var frames)) return o;
            int ms = Mathf.FloorToInt(Mathf.Max(0, seconds) * 1000f) % frames[frames.Length - 1].until;
            int n = 0;
            while (ms >= frames[n].until) n++;
            o.frame = frames[n];
            return o;
        }

        // Try on a single replacement without changing the run or the store.
        public static void Preview(HudLayer layer, Run run, float x, float y, float w, float h, int slot = -1, int set = 0)
        {
            if (run == null || w <= 0 || h <= 0) return;
            float seconds = Time.unscaledTime;
            string key = run.power > 0 ? "super" : "idle";
            var o = Sample(run, key, seconds, slot, set);
            float scale = Mathf.Min(w / .90f, h / .70f);
            float cx = x + w * .5f, cy = y + h * .5f - .23f * scale;
            var body = o.frame?.body?.Image ?? Art.Get(key, seconds);
            layer.Stamp(body, cx, cy, scale, scale, Color.white);
            if (o.frame == null) return;
            for (int i = 2; i >= -1; i--)
            {
                var cell = i < 0 ? o.frame.front : o.Part(i);
                if (cell != null) layer.Stamp(cell.Image, cx + cell.offset.x * scale, cy - cell.offset.y * scale, scale, scale, Color.white);
            }
        }
    }

    public sealed partial class WorldView
    {
        StageLayout wardrobeStage;
        StagePicture heroPicture;

        void DrawDressed(string clip, float x, float y, float clock, int dir, Color cat, bool bindHero = true, float height = .74f)
        {
            piece = bindHero && stage ? stage.Id("hero") : null;
            if (bindHero && wardrobeStage != stage)
            {
                wardrobeStage = stage;
                heroPicture = null;
                if (stage)
                    foreach (var picture in stage.GetComponentsInChildren<StagePicture>(true))
                    {
                        if (picture.key != "idle") continue;
                        var owner = picture.GetComponentInParent<StagePiece>(true);
                        if (owner && owner.id == piece) { heroPicture = picture; break; }
                    }
            }
            if (heroPicture && g.room != 0 && !heroPicture.gameObject.activeInHierarchy) piece = null;
            int previousUsed = used;
            // Keep the original body reference and stage binding even for mixed outfits.
            ArtAt(clip, x, y, height, 0, clock, dir, cat, true);
            piece = null;
            var o = Wardrobe.Sample(g.r, clip, clock);
            bool spirit=bindHero && (clip=="glide" || clip=="superGlide");
            if (o.frame == null && !spirit) return;
            var body = used > previousUsed ? pool[previousUsed] : bindHero && heroPicture ? heroPicture.target : null;
            if (!body || !body.enabled || !body.gameObject.activeInHierarchy) return;
            var tr = body.transform;
            var scale = tr.lossyScale;
            bool custom = heroPicture && body == heroPicture.target && heroPicture.replacement;
            if (custom)
            {
                scale.x *= body.sprite.bounds.size.x / 1.60f;
                scale.y *= body.sprite.bounds.size.y / 1.20f;
            }
            if (spirit && !custom) body.sprite=CellAt((GlowKey.KCat0+Art.IndexAt(clip,clock)%12)*4).sprite;
            if (o.frame==null) return;
            bool cleaned=spirit||CombatPose(clip)!=clip;
            if (!custom && !cleaned && o.frame.body != null) body.sprite = o.frame.body.Image;
            float mirror = body.flipX ? -1 : 1;
            // Tail, neck, head, then original foreground (wing, slash, portal etc.).
            // Rotation, squash and fading of each accessory are already in the cels.
            for (int i = 2; i >= -1; i--)
            {
                var cell = i < 0 ? (custom||cleaned ? null : o.frame.front) : o.Part(i);
                if (cell == null) continue;
                var pos = tr.position + tr.rotation * new Vector3(cell.offset.x * scale.x * mirror, cell.offset.y * scale.y, 0);
                Paint(cell.Image, pos.x, pos.y, scale.x, scale.y, body.color, body.flipX, tr.eulerAngles.z);
            }
        }
    }
}
