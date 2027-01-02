using System;
using System.Collections.Generic;
using UnityEngine;

namespace Paws {
    // Controls use 1280 x 720 layout coordinates. Each moon atlas row has
    // physical pixel edges and a scale factor so fine glyphs stay crisp.
    static class UiArt {
        const string Path="PawsUI/";
        static readonly Dictionary<string,Sprite> art=new Dictionary<string,Sprite>();

        const string Moon="MoonControls/";
        static bool legacyLoaded;
        static void LoadAtlas(string folder,string name){
            var atlas=Resources.Load<Texture2D>(folder+name);
            var data=Resources.Load<TextAsset>(folder+"Slices");
            if(!atlas||!data){Debug.LogError("Missing UI atlas "+folder+name);return;}
            foreach(string row in data.text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)){
                string[] a=row.Split(' ');
                if(art.ContainsKey(a[0]))continue;
                int N(int i)=>int.Parse(a[i]);
                var region=new Rect(N(1),atlas.height-N(2)-N(4),N(3),N(4));
                var border=new Vector4(N(5),N(8),N(7),N(6));
                var s=Sprite.Create(atlas,region,Vector2.one*.5f,a.Length>9?N(9):3,0,SpriteMeshType.FullRect,border);
                s.name=a[0];
                art.Add(a[0],s);
            }
        }

        public static Sprite Get(string id){
            if(art.Count==0)LoadAtlas(Moon,"Lacquer");
            if(art.TryGetValue(id,out var s))return s;
            bool alternate=id=="StarRiver"||id=="StillWater"||id=="Entrust"||
                id.StartsWith("base",StringComparison.Ordinal)||id.StartsWith("en_base",StringComparison.Ordinal);
            // Keep authored character portraits and any remaining original assets.
            if(!alternate&&!legacyLoaded){
                legacyLoaded=true;
                LoadAtlas(Path,"HD");
                if(art.TryGetValue(id,out s))return s;
            }
            var tex=Resources.Load<Texture2D>((alternate?Moon:Path)+id);
            if(tex){
                s=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
                s.name=id;
            }else Debug.LogWarning("Missing UI sprite: "+id);
            art[id]=s;
            return s;
        }

        public static void Draw(HudLayer layer,string id,float x,float y,float w,float h,float opacity=1){
            if(opacity<=0||w<=0||h<=0)return;
            switch(id){
                case "main_off":case "main_idle":case "tassel":
                case "tool_off":case "tool_idle":case "action_off":return;
                case "slot_blue":if(w>=450&&h>=100)id="slot_wide";break;
                case "main_hover":id="main_focus";break;
                case "tool_hover":id="tool_focus";break;
                case "card_hover":id="card_focus";break;
                case "card_off":id="card_idle";opacity*=.6f;break;
                case "action_hover":case "action_focus":id=h<49||w<200?"compact_focus":"action_focus";break;
                case "action_down":if(h<49||w<200)id="compact_down";break;
                case "action_idle":if(h<49||w<200)id="compact_idle";break;
                case "mini_gem":
                    float size=Mathf.Min(w,h)*1.13f*2.2f;
                    id="quest";x+=(w-size)/2;y+=(h-size)/2;w=h=size;break;
            }
            var s=Get(id);
            if(!s)return;
            bool slice=id!="ribbon"&&s.border!=Vector4.zero;
            float sx=slice?w:w/s.bounds.size.x,sy=slice?h:h/s.bounds.size.y;
            layer.Stamp(s,x+w/2,y+h/2,sx,sy,new Color(1,1,1,opacity),slice);
        }
    }
}
