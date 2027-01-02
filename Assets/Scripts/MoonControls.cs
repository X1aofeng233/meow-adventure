using UnityEngine;
using static UnityEngine.Mathf;
namespace Paws {
public sealed partial class Adventure {
    static readonly Vector2[] moonMarketLights={
        new Vector2(1164,175),new Vector2(641,550),new Vector2(443,576),new Vector2(819,519),
        new Vector2(676,364),new Vector2(858,379),new Vector2(1100,275)
    };
    static readonly Vector2[] moonShoreLights={
        new Vector2(1138,157),new Vector2(848,136),new Vector2(625,558),new Vector2(503,550),
        new Vector2(759,518),new Vector2(397,566)
    };
    static readonly Vector2[] entrustedPieces={
        new Vector2(526,290),new Vector2(551,268),new Vector2(579,255),new Vector2(609,252),
        new Vector2(639,259),new Vector2(667,275),new Vector2(690,298),new Vector2(708,326)
    };
    void MoonMark(string id,float x,float y,float w,float h,int color,float alpha=1){
        if(alpha<=0)return;
        var sprite=UiArt.Get(id);
        if(!sprite)return;
        var size=sprite.bounds.size;
        layer.Stamp(sprite,x,y,w/size.x,h/size.y,Col(color,Clamp01(alpha)));
    }
    void MoonHalo(float x,float y,float rx,float ry,int color,float alpha){
        MoonMark("ember",x,y,rx*2,ry*2,color,alpha);
    }
    void MoonSpark(float x,float y,float radius,int color,float alpha){
        MoonMark("glowStar",x,y,radius*2.15f,radius*2.77f,color,alpha);
    }
    // Keep the floating shards registered with the painted paws, even on an
    // ultrawide display. Coordinates follow the full-bleed illustration.
    void MoonArtBackdrop(string id){
        Backdrop(id);
        float scale=Max(layer.Width/1280,layer.Height/720);
        float X(float x)=>640+(x-640)*scale;
        float Y(float y)=>360+(y-360)*scale;
        float t=lowFX?0:Time.unscaledTime;
        void Gem(float x,float y,float size){
            float extent=size*2.2f*scale;
            Ui("quest",X(x)-extent/2,Y(y)-extent/2,extent,extent);
        }
        if(id=="Entrust"){
            MoonHalo(X(620),Y(279),146*scale,85*scale,0x17275b,.53f);
            Ui("arc",X(514),Y(241),214*scale,100*scale);
            for(int i=0;i<entrustedPieces.Length;i++){
                var v=entrustedPieces[i];
                float pulse=Cos(i*.89f-1.65f*t);
                MoonHalo(X(v.x),Y(v.y),27*scale,33*scale,0x00dbff,.22f+.09f*pulse);
                Gem(v.x,v.y+1.5f*pulse,34);
            }
            return;
        }
        bool river=id=="StarRiver";
        float cx=river?865:845,cy=(river?284:278)+2.4f*Sin(t*1.34f);
        MoonHalo(X(cx),Y(cy),79*scale,87*scale,0x219dcd,.16f+.07f*Cos(1.58f*t));
        for(int i=0;i<32;i++){
            float a=i*2.39f,r=23+Repeat(i*19+t*7,45);
            float x=X(cx+Cos(a)*r*.92f),y=Y(cy+Sin(a)*r);
            float f=.5f+.49f*Sin(i*.96f+t*1.54f);
            if(i%6==0)MoonSpark(x,y,(1+f*2.1f)*scale,0x9ceefb,f*.86f);
            else RectFill(x,y,1.3f*scale,1.3f*scale,0xa5fffc,.61f);
        }
        Gem(cx,cy,river?55:58);
        if(!lowFX){
            var lights=river?moonMarketLights:moonShoreLights;
            for(int i=0;i<lights.Length;i++){
                var p=lights[i];
                MoonHalo(X(p.x),Y(p.y),(i==0?89:36)*scale,(i==0?100:48)*scale,0xff9624,.15f+.06f*Sin(t*1.8f+i*3.5f));
            }
            for(int i=0;i<27;i++)
                MoonHalo(X(i*121%188+620+Sin(t+i)*6),Y(528+i*53%157),(7+i%7)*scale,.75f*scale,0xffcc67,.17f+.17f*Cos(t*2+i*4.12f));
            for(int i=0;i<19;i++){
                float pulse=Pow(.5f+.5f*Cos(t*1.6f+i*47.8f),6);
                MoonSpark(X(462+421*i%627),Y(12+i*109%279),(1.2f+3.5f*pulse)*scale,i%3>0?0xabfdff:0xfff4c3,.13f+.69f*pulse);
            }
        }
        MoonHalo(151,319,369,495,0x122942,.31f);
    }
    static readonly string[] frontZh={"front_zh0","front_zh1","front_zh2","front_zh3","front_zh4"};
    static readonly string[] frontEn={"front_en0","front_en1","front_en2","front_en3","front_en4"};
    int moonFocus=-1;
    float moonFocusTime;
    void MoonMenuRow(int i,float x,float top,float w,bool active,bool disabled){
        int tint=active?0xfff1c9:0x94aeb8;
        MoonMark(titleBadges[i],x+31.5f,top+30.5f,35,35,tint,disabled?.46f:1);
        if(active){
            float now=Time.unscaledTime;
            if(moonFocus!=i){moonFocus=i;moonFocusTime=now;}
            float enter=lowFX?1:Clamp01((now-moonFocusTime)*7);
            float drift=lowFX?0:Sin(now*2.68f)*2.35f;
            MoonHalo(223,top+31,156,28,0x80e7db,.09f);
            float k=english?.66f:.91f;
            Ui("selector",x+w-(english?47:65)+drift+(1-enter)*7-9*k,top+31-20*k,80*k,40*k);
            if(english)MoonSpark(x+64,top+31,3,0xeec487,1);
            else Ui("bow",x+50+drift,top+20,36,22);
            MoonSpark(x+w-7,top+30,1.95f,0xfff1c9,1);
            MoonSpark(x+w-23,top+33,1.4f,0xfff1c9,1);
        }
        MoonMark((english?frontEn:frontZh)[i],x+w/2+4,top+31,218,62,
            active?0xfff6d8:0xc6d5d7,disabled?.43f:1);
    }
}
}
