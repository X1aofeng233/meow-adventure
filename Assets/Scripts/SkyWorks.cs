using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    // Reproduce the approved light mask and embers without sharing the
    // combat random stream. The hall plate already contains all six beams.
    static readonly Vector4[] foundryDust=FoundrySeeds();
    static Vector4[] FoundrySeeds(){
        uint state=32866;
        float Rand(){state=unchecked(1664525u*state+1013904223u);return state/4294967296f;}
        var v=new Vector4[218];
        for(int i=0;i<v.Length;i++)v[i]=new Vector4(Rand(),Rand(),Rand(),Rand());
        return v;
    }
    // Keep the clock circular. Extend only the side galleries beyond 16:9.
    void DrawWorksHall(){
        const string hall="Works/Hall";
        const int span=330;
        float scale=hh*16/(hw*9);
        if(Abs(scale-1)<.00001f)scale=1;
        float left=640*(1-scale);
        SkyImage(hall,left,0,1280*scale,720);
        float width=span*scale;
        for(int i=0;i*width<left;i++){
            float edge=left-i*width;
            int first=used;
            SkyCrop(hall,0,0,span,720,edge-width,0,width,720);
            SkyCrop(hall,1280-span,0,span,720,1280-edge,0,width,720);
            if((i&1)==0)for(int j=first;j<used;j++)pool[j].flipX=true;
        }
    }
    void SkyWorks(){
        var b=g.b;
        float time=skyTime;
        float deep=SmoothStep(0,1,(7.05f-cy)/5.36f);
        if(b==null){
            const string vista="Works/Horizon";
            float u=Clamp01((cx-8)/103.3f);
            float y=Round(-285+279*Clamp01((cy-1.1f)/14.9f));
            float x=Round(-1750*u);
            // The connected entry deck extends left of the old camera limit.
            // Ease the original source crop out to full width by the first tower.
            float extra=SmoothStep(0,1,(8-cx)/32);
            float scale=1+.055f*extra;
            float top=y-430*(scale-1);
            SkyImage(vista,x,top,3030*scale,1010*scale);
            float water=top+884*scale;
            if(effects&&water<720){
                for(int row=884;row<=1007;row+=3){
                    float yy=top+row*scale;
                    if(yy>720)break;
                    float shift=Round((.45f+Min(2,(yy-water)/61))*(Sin(yy*.365f+time*1.23f)+Cos(yy*.23f-time*1.7f)));
                    if(shift!=0)SkyCrop(vista,0,row,3030,3,x+shift,yy,3030*scale,3*scale);
                }
                SkyGlow(x+697*scale,water+28,448,128,0xffd06e,.18f+.035f*Cos(time*1.7f));
            }
            float wet=SmoothStep(0,1,(cx-23)/13)*SmoothStep(0,1,(80-cx)/15);
            if(wet>.01f||deep>.01f){
                float edge=Round(SkyY(6.25f)-47);
                SkyImage("Works/Cellar",Round(-4-753*Clamp01((cx-29)/46)),edge,2041,816,Max(wet,deep));
                SkyPool(657,edge+132,2600,440,0x112338,.94f*.97f*wet,false);
                SkyGlow(614,edge+320,1468,420,0x5aacae,.12f*deep);
            }
            SkyImage("Market/SoftFalloff",0,0,1280,720);
        }else{
            DrawWorksHall();
            float charge=b.step=="SteamPrep"?SmoothStep(0,1,(b.SteamFrame-10)/12f)*SmoothStep(0,1,(107-b.SteamFrame)/34f):0;
            // The approved background already contains the clock and beams.
            SkyImage("Works/HallHaze",0,0,1280,720,1-charge,0,true);
            SkyImage("Works/HallSteamHaze",0,0,1280,720,charge,0,true);
            if(charge>0)SkyPool(640,208,708,500,0x20172a,.44f*charge,false);
        }
        if(!effects)return;
        bool clear=b!=null&&!g.won&&(b.FanLive||b.Feather||b.Locked||b.FanWarning);
        foreach(var m in foundryDust){
            if(clear&&m.w>.34f)continue;
            float x=Round(Repeat(m.x*1860+16500-cx*(b!=null?0:22+m.z*11)+time*6+Sin(time*.54f+m.w*48)*9,1573))-128;
            if(x<0||x>1280||clear&&x>298&&x<970)continue;
            float y=Round(Repeat(m.y*820+(b==null?cy*18:0)-time*(7+m.z*13),820))-61;
            if(y<0||y>672)continue;
            float alpha=SmoothStep(0,1,(671-y)/190)*(.37f+.32f*Sin(m.z*711+time*1.3f)+.30f*Cos(m.x*80-time))*(1-deep*.78f);
            if(alpha<.056f)continue;
            if(m.w>.86f)SkyGlow(x,y,12,12,0xff933c,alpha*.77f);
            SkyBox(x,y,m.z>.82f?2:1,m.z>.7f?2:1,m.z>.82f?0xfff8df:0xffc479,alpha*.81f);
        }
    }
}
}
