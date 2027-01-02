using System;
using System.Collections.Generic;
using UnityEngine;

namespace Paws
{
    /// <summary>
    /// Original sprite sheets. Frames.txt stores bottom-left pixel rectangles, ink
    /// bounds and durations in ms. No Read/Write textures or runtime pixel scans.
    /// See Art/Sources/Files.txt for the mapping to the team's original assets.
    /// </summary>
    public static class Art
    {
        const float Ppu = 100f;
        const string Root = "Art/";

        sealed class Sheet
        {
            public string path;
            public int width, height, duration;
            public Rect rest;
            public Frame[] frames;
            public Texture2D texture;

            public Rect Ink(int x, int y, int w, int h)
            {
                return new Rect((x - width * .5f) / Ppu, (y - height * .5f) / Ppu, w / Ppu, h / Ppu);
            }
        }

        sealed class Frame
        {
            public int x, y, until;
            public Rect ink, rest;
            public Sprite sprite;
        }

        static readonly Dictionary<string, Sheet> sheets = new Dictionary<string, Sheet>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<Sprite, Frame> geometry = new Dictionary<Sprite, Frame>();
        static readonly Dictionary<string, AudioClip> sounds = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
        static readonly HashSet<string> missing = new HashSet<string>();

        static void Warn(string key)
        {
            if (missing.Add(key)) Debug.LogWarning("Art asset unavailable: " + key);
        }

        static void Init()
        {
            if (sheets.Count != 0) return;
            var index = Resources.Load<TextAsset>(Root + "Frames");
            if (!index) { Warn("Frames.txt"); return; }
            foreach (string row in index.text.Split('\n'))
            {
                if (row.Length < 2) continue;
                // key, resource, w, h, reference box, then [left,bottom,ink box,ms]...
                var c = row.Split('\t');
                var s = new Sheet { path = Root + c[1], width = int.Parse(c[2]), height = int.Parse(c[3]) };
                int i = 4;
                int Next() => int.Parse(c[i++]);
                Rect Box() => s.Ink(Next(), Next(), Next(), Next());
                s.rest = Box();
                s.frames = new Frame[(c.Length - 8) / 7];
                for (int n = 0; n < s.frames.Length; n++)
                {
                    var f = new Frame { x = Next(), y = Next(), ink = Box(), rest = s.rest };
                    s.duration += Mathf.Max(1, Next());
                    f.until = s.duration;
                    s.frames[n] = f;
                }
                sheets.Add(c[0], s);
                if(c[0]=="dash"||c[0]=="j1"||c[0]=="j2"||c[0]=="j3"){
                    var clean=new Sheet {path="CombatInk/"+c[0],width=s.width,height=s.height,rest=s.rest,
                        duration=s.duration,frames=new Frame[s.frames.Length]};
                    for(int j=0;j<s.frames.Length;j++){
                        var f=s.frames[j];
                        clean.frames[j]=new Frame{x=f.x,y=f.y,ink=f.ink,rest=f.rest,until=f.until};
                    }
                    sheets.Add("clean/"+c[0],clean);
                }
            }
            void Alias(string name, string original) => sheets[name] = sheets[original];
            Alias("superAttack", "superJ1");
            Alias("superIdle", "super");
            Alias("recover", "idle");
            Alias("superRecover", "super");
            Alias("token", "token1");
            Alias("bell", "bell1");
            Alias("barrel", "barrel1");
            Alias("spikes", "spikes1");
            Alias("press", "press1");
            Alias("button", "button1");
            Alias("pressed", "pressed1");
            Alias("bucket", "barrel1");
            Alias("spike", "spikes1");
            Alias("coinFish", "fish");
            Alias("life", "heart");
            Alias("life_empty", "empty");
            Alias("B04extra", "B04alt");
            Alias("B05extra", "B05twin");
        }

        public static Sprite Get(string key, float seconds = 0)
        {
            if (string.IsNullOrEmpty(key)) return null;
            Init();
            if (!sheets.TryGetValue(key, out var sheet)) { Warn(key); return null; }
            return FrameSprite(key,sheet,IndexAt(sheet,seconds));
        }
        static int IndexAt(Sheet sheet,float seconds){
            int ms = Mathf.FloorToInt(Mathf.Max(0, seconds) * 1000f) % sheet.duration;
            int n = 0;
            while (ms >= sheet.frames[n].until) n++;
            return n;
        }
        internal static int IndexAt(string key,float seconds){
            Init();
            return sheets.TryGetValue(key,out var sheet)?IndexAt(sheet,seconds):0;
        }
        internal static Sprite Pose(string key,int n){
            Init();
            if(!sheets.TryGetValue(key,out var sheet)){Warn(key);return null;}
            return FrameSprite(key,sheet,Mathf.Clamp(n,0,sheet.frames.Length-1));
        }
        static Sprite FrameSprite(string key,Sheet sheet,int n){
            Frame f = sheet.frames[n];
            if (f.sprite) return f.sprite;
            if (!sheet.texture) sheet.texture = Resources.Load<Texture2D>(sheet.path);
            if (!sheet.texture) { Warn(sheet.path); return null; }
            var region = new Rect(f.x, f.y, sheet.width, sheet.height);
            f.sprite = Sprite.Create(sheet.texture, region, new Vector2(.5f, .5f), Ppu, 0, SpriteMeshType.FullRect);
            f.sprite.name = key + "_" + n;
            geometry[f.sprite] = f;
            return f.sprite;
        }

        /// <summary>Exact visible pixels of this frame, relative to its pivot before flip or scale.</summary>
        public static Rect Bounds(Sprite sprite)
        {
            if (!sprite) return Rect.zero;
            if (geometry.TryGetValue(sprite, out var frame)) return frame.ink;
            return new Rect(sprite.bounds.min, sprite.bounds.size);
        }

        /// <summary>Use the idle pose to anchor feet and scale the entire animation consistently.</summary>
        public static Rect Reference(Sprite sprite)
        {
            return sprite && geometry.TryGetValue(sprite, out var f) ? f.rest : Bounds(sprite);
        }

        public static float Duration(string key)
        {
            Init();
            return !string.IsNullOrEmpty(key) && sheets.TryGetValue(key, out var s) ? s.duration / 1000f : 0;
        }

        public static AudioClip Sound(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (key == "变身") key = "超级变身";
            if (sounds.TryGetValue(key, out var clip) && clip) return clip;
            clip = Resources.Load<AudioClip>(Root + "Sound/" + key);
            if (!clip) Warn("Sound/" + key);
            sounds[key] = clip;
            return clip;
        }
    }
}
