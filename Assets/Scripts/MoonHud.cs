using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class Adventure {
    const int MoonIvory=0xfff2d4,MoonGilt=0xdcc299;
    Texture2D moonTexture;
    Sprite[] moonStamps;
    Sprite MoonSprite(MoonBit bit){
        if(moonStamps==null){
            moonTexture=Resources.Load<Texture2D>("MoonHud/Lunar");
            moonStamps=new Sprite[moonSlices.Length];
        }
        int key=(int)bit;
        if(!moonStamps[key]){
            var r=moonSlices[key];
            var rect=new Rect(2*r.x,moonTexture.height-2*r.yMax,r.width*2,r.height*2);
            var sp=Sprite.Create(moonTexture,rect,Vector2.one*.5f,2,0,SpriteMeshType.FullRect);
            sp.name=bit.ToString();moonStamps[key]=sp;
        }
        return moonStamps[key];
    }
    void ReleaseMoonHud(){
        if(moonStamps!=null)foreach(var sprite in moonStamps)if(sprite){
            if(Application.isPlaying)Object.Destroy(sprite);else Object.DestroyImmediate(sprite);
        }
        moonTexture=null;moonStamps=null;
    }
    void MoonStamp(MoonBit bit,float x,float y,float a=1,float w=0,float h=0,int color=0xffffff,bool flip=false){
        var r=moonSlices[(int)bit];
        if(w<=0)w=r.width;
        if(h<=0)h=r.height;
        layer.Stamp(MoonSprite(bit),x+.5f*w,y+.5f*h,w/r.width,h/r.height,Col(color,Clamp01(a)),false,flip);
    }
    void MoonInfo(MoonBit bit,float x,float y)=>MoonStamp(bit,x-12,y-12);
    void MoonGlow(float x,float y,float rx,float ry,int color,float a){
        MoonStamp(MoonBit.Aura,x-rx,y-ry,a,rx*2,ry*2,color);
    }
    void MoonLiquid(float x,float y,float w,float h,float fill,float trail,bool red,bool gold,float a){
        var track=red?MoonBit.TrackRed:gold?MoonBit.TrackGold:MoonBit.TrackJade;
        var ink=red?MoonBit.StripRed:gold?MoonBit.StripGold:MoonBit.StripJade;
        int light=red?0xffc5a1:gold?0xffe9b6:0xa5f4e4;
        float len=Round(w*Clamp01(fill)),edge=Round(w*Clamp01(trail));
        MoonStamp(track,x-4,y-h*.5f,a,w+8,h*2);
        if(edge>len)MoonStamp(MoonBit.StripGold,x,y,a,edge,h);
        if(len<1)return;
        MoonStamp(ink,x,y,a,len,h);
        if(len>=5&&len<w-1){
            MoonGlow(x+len-1,y+h*.5f,7,h,light,.67f*a);
            RectFill(x+len-1,y,1,h,0xfffce9,a);
        }
    }
}
}
