using System;
using System.Collections.Generic;
using UnityEngine;

namespace Paws {
    // The library's HD atlas is 6x its 640x360 layout. HudLayer uses 1280x720.
    static class UiArt {
        const string Path="PawsUI/";
        static readonly Dictionary<string,Sprite> art=new Dictionary<string,Sprite>();

        static void LoadAtlas(){
            var atlas=Resources.Load<Texture2D>(Path+"HD");
            var data=Resources.Load<TextAsset>(Path+"Slices");
            // Each row of Slices.txt comes from Kit/HD.json: name, x, y, w, h, L, T, R, B.
            foreach(string row in data.text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)){
                string[] a=row.Split(' ');
                int N(int i)=>int.Parse(a[i]);
                var region=new Rect(N(1),atlas.height-N(2)-N(4),N(3),N(4));
                var border=new Vector4(N(5),N(8),N(7),N(6));
                var s=Sprite.Create(atlas,region,Vector2.one*.5f,3,0,SpriteMeshType.FullRect,border);
                s.name=a[0];
                art.Add(a[0],s);
            }
        }

        public static Sprite Get(string id){
            if(art.Count==0)LoadAtlas();
            if(art.TryGetValue(id,out var s))return s;
            // Load the four full-screen illustrations on demand.
            var tex=Resources.Load<Texture2D>(Path+id);
            if(tex){
                s=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
                s.name=id;
            }else Debug.LogWarning("Missing UI sprite: "+id);
            art[id]=s;
            return s;
        }

        public static void Draw(HudLayer layer,string id,float x,float y,float w,float h,float opacity=1){
            var s=Get(id);
            if(!s||w<=0||h<=0)return;
            bool slice=s.border!=Vector4.zero;
            float sx=slice?w:w/s.bounds.size.x,sy=slice?h:h/s.bounds.size.y;
            layer.Stamp(s,x+w/2,y+h/2,sx,sy,new Color(1,1,1,opacity),slice);
        }
    }
}
