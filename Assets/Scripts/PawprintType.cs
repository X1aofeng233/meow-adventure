using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
// Source rectangles in the TSV use top-left, 1024-wide design coordinates.
// The imported textures keep their native pixels and share one sprite per line.
internal static class PawprintType {
    const string Folder="Pawprint/";
    static Font face;
    static readonly Dictionary<string,Dictionary<string,Sprite>> lines=new Dictionary<string,Dictionary<string,Sprite>>();
    static readonly Sprite[] titles=new Sprite[2];
    static bool atlasLoaded;
    static readonly bool[] titleLoaded=new bool[2];

    internal static Font Face {
        get {
            if(face)return face;
            face=Resources.Load<Font>(Folder+"Pawprint");
            if(!face){
                Debug.LogError("Missing Pawprint font. Using system text.");
                face=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","DengXian","Arial"},32);
            }
            return face;
        }
    }

    internal static Sprite Title(bool english){
        int index=english?1:0;
        if(titleLoaded[index])return titles[index];
        titleLoaded[index]=true;
        var texture=Resources.Load<Texture2D>(Folder+(english?"2-en-title":"2-zh-title"));
        if(!texture||texture.width!=1152||texture.height!=480){
            Debug.LogError("Pawprint title must be 1152 x 480.");
            return null;
        }
        return titles[index]=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),
            Vector2.one*.5f,3,0,SpriteMeshType.FullRect);
    }

    internal static Sprite Find(string role,string text){
        if(string.IsNullOrEmpty(text))return null;
        if(!atlasLoaded)LoadAtlas();
        return lines.TryGetValue(role,out var group)&&group.TryGetValue(text,out var sprite)?sprite:null;
    }

    static void LoadAtlas(){
        atlasLoaded=true;
        var texture=Resources.Load<Texture2D>(Folder+"2");
        var descriptor=Resources.Load<TextAsset>(Folder+"2.tsv");
        if(!texture||!descriptor||texture.width!=2048||texture.height%2!=0){
            Debug.LogError("Missing or resized Pawprint atlas. Using live text.");
            return;
        }
        using(var reader=new StringReader(descriptor.text.TrimStart('\uFEFF'))){
            string row;
            while((row=reader.ReadLine())!=null){
                if(row.Length==0)continue;
                var a=row.Split(new[]{'\t'},6);
                if(a.Length!=6||!int.TryParse(a[1],out int x)||!int.TryParse(a[2],out int y)
                    ||!int.TryParse(a[3],out int w)||!int.TryParse(a[4],out int h)
                    ||x<0||y<0||w<=0||h<=0||x+w>texture.width/2||y+h>texture.height/2){
                    Debug.LogError("Invalid Pawprint atlas row: "+row);
                    continue;
                }
                x*=2;w*=2;h*=2;
                y=texture.height-2*y-h;
                // All 52 key/prompt tiles in this atlas have one logical pixel
                // of side padding at alpha > .035, measured in whole design pixels.
                // Exclude those columns from the UVs so the seven-pixel gap is
                // measured between glyphs and the atlas stays GPU-only.
                if((a[0]=="key"||a[0]=="prompt")&&w>4){
                    x+=2;
                    w-=4;
                }
                var glyph=Sprite.Create(texture,new Rect(x,y,w,h),Vector2.one*.5f,2,0,SpriteMeshType.FullRect);
                if(!lines.TryGetValue(a[0],out var group))lines[a[0]]=group=new Dictionary<string,Sprite>();
                group[a[5]]=glyph;
            }
        }
    }

    internal static bool Draw(HudLayer ui,Sprite sprite,float cx,float cy,float width,float height){
        if(!sprite)return false;
        var size=sprite.bounds.size;
        float scale=Min(1,Min(width/size.x,height/size.y));
        cx=Round(cx-size.x*scale*.5f)+size.x*scale*.5f;
        cy=Round(cy-size.y*scale*.5f)+size.y*scale*.5f;
        ui.Stamp(sprite,cx,cy,scale,scale,Color.white);
        return true;
    }
}
}
