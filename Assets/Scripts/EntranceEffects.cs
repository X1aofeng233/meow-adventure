using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    // Timed against the same room-local clock as the actor. No combat entity
    // or battle RNG is used by the prologue, including the mock shield break.
    enum Flourish {Fish,Feather,ShieldL,ShieldR,Ring,Mute,Note,Notes,Star,Shard,Sleep,Ripple,Swipe}
    Sprite[] flourishes;
    Sprite FlourishSprite(Flourish id){
        if(flourishes==null){
            // The tiny atlas preserves the preview's vector silhouettes.
            // Pixel coordinates are measured from its top-left corner.
            var tex=Resources.Load<Texture2D>("Entrance/FX/Flourish");
            Sprite Part(int x,int y,int w,int h)=>Sprite.Create(tex,new Rect(x,tex.height-y-h,w,h),
                new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            flourishes=new[]{
                Part(0,0,192,96),Part(192,0,64,112),Part(257,0,7,16),Part(264,0,7,16),
                Part(256,32,80,80),Part(336,0,64,48),Part(400,0,56,48),Part(456,0,56,48),
                Part(336,48,64,64),Part(400,48,48,48),Part(448,48,64,64),Part(400,96,48,16),
                Part(0,112,512,128)
            };
        }
        return flourishes[(int)id];
    }
    void ReleaseEntranceEffects(){
        if(flourishes==null)return;
        foreach(var sprite in flourishes)if(sprite)Destroy(sprite);
        flourishes=null;
    }
    const int CardIvory=0xfff5d5;
    const float CardTurn=PI*2;
    static readonly int[] cardGold={0,0xffbd58,0x83ffc2,0xffcd77,0xff94cb,0x81fffb};
    static readonly int[] cardGlow={0,0xff7136,0x3bda95,0xf58c46,0xfe389c,0x7386ff};
    static readonly int[] cardDust={0,0xffce85,0xdcff82,0xffd58b,0xaed6ff,0xa2e7ff};
    static readonly float[] cardBack={0,137,153,145,137,150};
    static readonly float[] cardGroundHit={0,1.0f,1.04f,1.43f,.97f,.88f};
    static float CardWrap(float x)=>x-Floor(x);
    // Use double precision for the deterministic positions in the source film.
    static float[] CardNoiseTable(){
        var data=new float[1392];
        for(int i=0;i<data.Length;i++){
            double n=System.Math.Sin(i*123.14+42.32)*14169.22;
            data[i]=(float)(n-System.Math.Floor(n));
        }
        return data;
    }
    static readonly float[] cardNoise=CardNoiseTable();
    static float CardRamp(float t,float start,float rise,float fall,float end)=>
        CardStep(t,start,rise)*(1-CardStep(t,fall,end));
    static float CardStep(float t,float start,float end)=>SmoothStep(0,1,(t-start)/(end-start));
    static float CardOut(float t){float r=1-Clamp01(t);return 1-r*r*r;}
    static Vector2 CardRotate(float x,float y,float angle){
        float c=Cos(angle),s=Sin(angle);
        return new Vector2(x*c-y*s,x*s+y*c);
    }
    void CardStar(float x,float y,float r,int rgb=CardIvory,float alpha=1){
        if(r<.15f||alpha<.004f)return;
        IntroDecal(FlourishSprite(Flourish.Star),x,y,r*2.76f,r*2.76f,rgb,alpha);
    }
    void CardGlint(float x,float y,float u,int rgb,float opacity=1){
        if(u<=0||u>=1)return;
        var b=Sin(PI*u);
        IntroGlow(x,y,51*b,51*b,rgb,.40f*opacity);
        CardStar(x,y,21*b,rgb,opacity);
    }
    void CardBand(float x,float y,float w,float alpha,int rgb){
        if(alpha<.004f)return;
        IntroGlow(x,y,w,12,rgb,.62f*alpha);
        IntroGlow(x,y,w*.8f,1.65f,0xfffddd,alpha);
        IntroGlow(x,y,26,26,rgb,.42f*alpha);
        CardStar(x,y,7,CardIvory,alpha);
    }
    void CardRing(float x,float y,float u,float radius,int rgb){
        if(u<0||u>=1)return;
        float a=.93f*(1-u)*(1-u),r=radius*CardOut(u);
        if(a<.004f)return;
        IntroDecal(FlourishSprite(Flourish.Ripple),x,y,r*2.22f,r*.315f,rgb,a);
        IntroDecal(FlourishSprite(Flourish.Ripple),x,y+2,radius*1.65f*u,radius*.282f*u,rgb,a);
    }
    void CardDebris(float x,float y,float progress,int rgb){
        if(progress<0||progress>=1)return;
        int count=effects?30:12;
        for(int i=0;i<count;i++){
            float side=(i&1)!=0?1:-1,s=cardNoise[i+8],dx=(145+255*s)*side,dy=-24-208*cardNoise[i*5+1];
            float px=x+dx*(.24f+.86f*CardOut(progress)),py=y+dy*progress+84*progress*progress;
            float size=(1+3*s)*3.69f;
            IntroDecal(FlourishSprite(Flourish.Shard),px,py,size,size,i%4!=0?rgb:CardIvory,
                       (1-progress)*(.3f+s*.61f),side*(.65f+i+4*progress));
        }
    }
    void IntroWeather(int id,float t,bool front){
        float now=t+.72f;
        if(!front){
            if(id==5){
                for(int i=0;i<36;i++)
                    CardStar(90+780*cardNoise[i*3],60+326*cardNoise[192+i],i%8==0?3.3f:1.3f,
                             0xc5e5ff,.46f+.36f*Cos(now*2+i));
            }else{
                int mist=id==1?0x81bbdd:id==2?0xa8f6ec:id==3?0x94b9d7:0x8abfff;
                for(int k=0;k<5;k++){
                    float x=-280+CardWrap(k*.29f+now*(.016f+.002f*k))*1510;
                    IntroGlow(x,(id==3?292:355)+k*16+Sin(now+k)*8,319,48+14*k,mist,id==3?.22f:.14f,false);
                }
            }
        }
        if(id==4){
            // Two depths of slanted rain, with the foreground ripples fixed
            // to the station floor instead of sliding with individual drops.
            int drops=front?56:182;
            for(int i=0;i<drops;i+=effects?1:3){
                float z=cardNoise[i],x=1000*CardWrap(cardNoise[i+391]+(front?.32f:0)-now*(.06f+.07f*z));
                float y=615*CardWrap(cardNoise[i+149]+now*(.89f+.41f*z))-25;
                float size=(front?19:8)*(.66f+z);
                IntroLine(x,y,x-size*.196f,y+size,front?1:.68f,front?0xd9edff:0xaed6ff,front?.26f:.19f);
            }
            if(front)for(int i=0;i<13;i++){
                float p=CardWrap(i*.13f+now*2.3f),x=cardNoise[i+244]*960;
                IntroDecal(FlourishSprite(Flourish.Ripple),x,435+cardNoise[i+31]*6,29*p,5.8f*p,0xbddcff,.58f*(1-p));
            }
            return;
        }
        int count=front?13:id==2?44:30;
        for(int i=0;i<count;i+=effects?1:2){
            int k=i+(front?113:0);
            float z=cardNoise[k*8+4],v=CardWrap(cardNoise[k*11]+now*(.038f+z*.05f));
            float x=960*cardNoise[k*3+14]+Sin(2*v*PI+k)*24,y=(front?498:442)-v*(front?340:434);
            float size=front?2.1f:1.16f+z*.6f,a=(.58f+.38f*Sin(now*3+k*57))*Sin(PI*v);
            if((k%3==1||id==2)&&id!=5)IntroGlow(x,y,7*size,7*size,cardDust[id],.345f*a);
            if(i%6==0)CardStar(x,y,size*2.1f,cardDust[id],a);
            else IntroRect(x,y,size,size,cardDust[id],a);
        }
    }
    void CourtKoi(float t,float h,float x,float y){
        float p=CardStep(t,.24f,.87f),a=1-CardStep(t,.83f,1.15f);
        if(a>0){
            float fx=488-382*p,fy=391-128*Sin(p*PI),angle=.34f*Sin(8*t);
            IntroGlow(fx,fy,73,73,0xffcc70,.345f*a);
            Vector2 center=CardRotate(42*1.05f,0,angle);
            IntroDecal(FlourishSprite(Flourish.Fish),fx+center.x,fy+center.y,96*1.05f,48*1.05f,
                       0xffe39a,a,angle,true);
        }
        IntroSheet(307,t,.974f,.45f,311,377,453);
        CardRing(x,434,(t-1.006f)/.56f,210,cardGold[1]);
        if(h>=0){
            Vector2 mid=CardRotate(84/1.13f,-57/1.13f,-.15f);
            for(int i=0;i<3;i++)
                IntroDecal(FlourishSprite(Flourish.Swipe),x+38+mid.x,y-10-11*i+mid.y,
                    512/1.13f,128/1.13f,0xffffff,1,-.15f);
        }
    }
    void CourtPounce(float t,float h,float weak,float x,float y){
        if(h<0){
            IntroSheet(303,t,.71f,.32f,x-191,y-37,213,true,-.3f);
            float fade=CardRamp(weak,-.05f,.04f,.26f,.42f);
            if(fade<=0)return;
            for(int i=0;i<3;i++){
                float p=CardWrap((t+.72f)*.79f+i*.3f),size=(23+19*p)*1.22f;
                IntroDecal(FlourishSprite(Flourish.Sleep),153+16*p,261-73*p,size,size,
                           0xfff2cf,fade*Sin(p*PI));
            }
        }else{
            float a=1-CardStep(h,.28f,.48f);
            IntroSheet(303,h,-.02f,.55f,x-227,325,233,true,-.14f,a);
            CardBand(x-184,413,157,a*.5f,cardGold[1]);
        }
    }
    void GroveLeaves(float t,float h,bool front){
        float now=t+.72f,spin=1+CardStep(h,-.12f,.17f);
        for(int i=front?1:0;i<14;i+=2){
            float p=CardWrap(.31f*i+now*.41f),x=480+(i%4<2?1:-1)*((front?232:155)+cardNoise[i+3]*219+62*Sin(6*p+i));
            IntroSpr("fx/leaf",IntroFrame("fx/leaf",now+i*.17f),x,41+p*402,(.64f+cardNoise[i])*(front?1.16f:1.02f),
                     false,5*p*spin+i,Sin(PI*p)*(h<0?.83f:.51f));
        }
    }
    void GroveSweep(float t,float h,float x,float y,float z){
        GroveLeaves(t,h,false);
        if(t<.645f){
            // A two-tone quadratic vine attached to the moving upper paw.
            float x0=x-54,y0=y-z*123;
            for(int pass=0;pass<2;pass++){
                float lx=x0-pass,ly=y0;
                for(int j=1;j<=16;j++){
                    float u=j/16f;
                    float nx=x0-pass-78*u*(1-u)+84*u*u,ny=y0-242*u*(1-u)-294*u*u;
                    IntroLine(lx,ly,nx,ny,pass==0?13:5,pass==0?0x11260f:0x87ac56);
                    lx=nx;ly=ny;
                }
            }
            for(int i=0;i<4;i++)IntroSpr("fx/leaf",i,x0-20,y0-54-i*43,1.3f,i%2!=0,-.7f+.46f*i);
        }
        IntroSheet(323,t,.75f,.41f,x-36,388,613,true,-.15f);
        if(h>=0)IntroSheet(327,h,-.045f,.6f,418,322,501,false,-.04f,1-CardStep(h,.33f,.55f));
    }
    void GroveDud(float weak){
        float a=CardRamp(weak,-.48f,-.32f,.23f,.54f);
        if(a<=0)return;
        float p=CardStep(weak,-.41f,0),split=CardStep(weak,0,.16f);
        float x=619+199*p,y=358-46*Sin(PI*p);
        IntroGlow(711,341,212,112,0x061325,.886f*a,false);
        for(int n=0;n<22;n++){
            float f=n/22f,v=(n+.3f)/22;
            IntroLine(594+228*f,342-188*f*(1-f),594+228*v,342-188*v*(1-v),2.8f,0xffe4af,a);
        }
        IntroSpr("fx/paw",1,578+35*p,363,1.32f,false,.5f,a);
        if(weak<0){
            IntroGlow(x,y-25,58,58,0xd0ffb7,.49f*a);
            Vector2 bomb=CardRotate(0,24,CardTurn*p);
            IntroSpr("dud",0,x+bomb.x,y-25+bomb.y,2.35f,false,CardTurn*p,a);
        }
        // These halves are the source emblem, not the live boss's shield.
        for(int d=-1;d<=1;d+=2){
            float angle=.23f*d*split;
            var o=CardRotate(d*3.5f*5.15f,39-8*5.15f,angle);
            IntroDecal(FlourishSprite(d<0?Flourish.ShieldL:Flourish.ShieldR),820+d*split*13+o.x,333+split*5+o.y,
                        7*5.15f,16*5.15f,0xffffff,a,angle);
        }
        CardGlint(821,331,weak/.35f,0xb4fff1,a);
        float u=weak/.46f;
        if(u<0||u>=1)return;
        for(int i=0;i<10;i++){
            float angle=i*CardTurn/10+.5f,r=(20+80*(1-(1-u)*(1-u)))*(.7f+.25f*(i%3));
            float px=821+r*Cos(angle),py=341+r*Sin(angle)+40*u*u;
            if(i%4==0)CardStar(px,py,8,0xbafff2,a*(1-u*u));
            else IntroLine(px,py,px+12*(1-u)*Cos(angle),py+12*(1-u)*Sin(angle),4,0xbafff2,a*(1-u*u));
        }
    }
    void ForgeDive(float t,float h,float weak){
        if(t>.86f&&h<-.24f){
            IntroSpr("meowlVent",0,668,437,2.92f);
            IntroSheet(354,weak,-.12f,.62f,668,294,227,false,0,CardRamp(weak,-.12f,-.015f,.31f,.49f));
            IntroGlow(669,373,122,122,0x8adeff,.376f);
        }
        if(h>=0)IntroSheet(350,h,-.05f,.8f,484,308,578,false,.06f,.59f*(1-CardStep(h,.26f,.68f)));
        for(int i=0;i<5;i++){
            float p=CardWrap((t+.72f)*.46f+i*.27f);
            float x=(i%2==1?790:151)+65*Sin(p*7+3*i),y=69+384*p,angle=.3f+Sin(i+5*p)*.65f;
            float size=.6f+.82f*cardNoise[i];
            var delta=CardRotate(0,-4*size,angle);
            IntroDecal(FlourishSprite(Flourish.Feather),x+delta.x,y+delta.y,32*size,56*size,0xffffff,
                       .84f*Sin(p*PI),angle);
        }
    }
    void ForgeVapor(float h,float weak,float x){
        if(h<0){
            CardGlint(673,288,(weak+.045f)/.273f,0xeaffff);
            for(int i=0;i<7;i++){
                float q=InverseLerp(-.11f+i*.034f,.53f+i*.011f,weak);
                IntroGlow(655+75*Sin(i*21)*q,365-177*q,26+20*q,14+21*q,0xcbf4ff,.636f*Sin(PI*q),false);
            }
        }else CardBand(x+179,410,103,.57f,0xffcc80);
    }
    void StationBeat(float t,float h,float weak){
        float now=t+.72f,silence=CardRamp(weak,-.062f,.02f,.43f,.72f);
        for(int d=-1;d<=1;d+=2){
            float x=480+d*306,amp=CardStep(t,d>0?.22f:.08f,d>0?.34f:.19f)*(1-silence);
            IntroGlow(x,431,128,26,0x020a18,.92f,false);
            IntroGlow(x,376,130,130,0xff5996,.46f*amp);
            IntroGlow(x,438,117,12,0xff75bf,.6f*amp);
            bool firing=silence>.63f||h>-.27f;
            int frame=silence>.63f?1:firing?3:IntroFrame("E17",now+.16f*d);
            IntroSpr(firing?"E17attack":"E17",frame,x,435,h<-.18f?1.61f:1.34f,d>0);
            if(amp>0){
                for(int i=0;i<2;i++){
                    float p=CardWrap(now*1.68f+i*.5f),size=(20+23*p)*2.1f;
                    IntroDecal(FlourishSprite(Flourish.Ring),x+d*22,366,size,size,0xff99c2,amp*(1-p)*.72f);
                }
                if(h<0)IntroDecal(FlourishSprite(d>0?Flourish.Notes:Flourish.Note),
                    x+d*51,285+Sin(now*6+d)*7,39,33,0xffc6dd,amp);
            }
            if(silence>0)IntroDecal(FlourishSprite(Flourish.Mute),x,267,44.8f,33.6f,0xffffff,silence);
        }
        IntroSheet(503,t,.73f,.28f,480,253,418);
        IntroSheet(505,t,.96f,.42f,480,374,735);
        CardRing(476,434,(t-.975f)/.36f,399,0xff9fd6);
        if(h>=0){
            IntroSheet(503,h,-.07f,.61f,455,282,456,false,0,1-CardStep(h,.22f,.49f));
            IntroGlow(473,437,329,9,0x9eeaff,.46f);
        }
    }
    void VesselOrbit(float t,float h,float x,float y){
        if(t<1.32f){
            IntroSheet(535,t,.71f,.56f,x+256,y-101,557,false,-.05f,1-CardStep(t,.99f,1.24f));
            IntroSheet(526,t,.76f,.36f,x-258,310,326,false,-.09f,.86f*Sin(PI*InverseLerp(.76f,1.12f,t)));
        }
        if(h<0)return;
        for(int j=0;j<2;j++){
            float a=-.179f-j*.052f,rx=336-33*j,ry=59+31*j;
            var prev=CardRotate(rx,0,a);
            int edges=effects?64:32;
            for(int i=1;i<=edges;i++){
                float u=i*CardTurn/edges;
                var next=CardRotate(rx*Cos(u),ry*Sin(u),a);
                IntroLine(484+prev.x,343+prev.y,484+next.x,343+next.y,1.5f,
                    j==1?0xcffdff:0xafa8ff,j==1?.514f:.58f);
                prev=next;
            }
            for(int i=0;i<3;i++){
                float p=(t+.72f)*1.22f+i*2.1f+j*.75f;
                var pt=CardRotate(rx*Cos(p),ry*Sin(p),a);
                IntroGlow(484+pt.x,343+pt.y,27,27,0x98e4ff,.5f);
                CardStar(484+pt.x,343+pt.y,5);
            }
        }
        IntroGlow(502,458,204,19,0x68ffff,.65f);
    }
    void VesselGem(float t,float h,float weak,float x,float y){
        if(h<0){
            float fade=CardRamp(weak,-.26f,-.08f,.49f,.74f);
            if(fade<=0)return;
            // The silhouette extends 96 source pixels from tip to foot.
            // Match the active cabin palette and leave all six pips intact.
            int cyan=StarCrystals.RGB(0);
            IntroGlow(624,394.5f,136.5f,136.5f,0x60bbff,.36f*fade);
            IntroGlow(624,466,71.5f,5,0x050821,.9f*fade,false);
            IntroSpr("starCrystal",0,624,466,130f/96,false,0,fade);
            IntroRect(623.5f,317.5f,123,13,0x101735,fade);
            for(int i=0;i<6;i++)IntroRect(573+20*i,317.5f,18,9,cyan,fade);
            CardStar(624,395.8f,11,0xfff6c1,fade*(.35f+.25f*Cos((t+.72f)*10)));
            float a=fade*CardStep(weak,.05f,.55f);
            IntroRect(189,433,39.6f,39.6f,cyan,a,PI*.25f);
            IntroRect(189,433,33.94f,33.94f,0x061426,a,PI*.25f);
            IntroRect(189,433,14.14f,14.14f,0xa3fff1,a,PI*.25f);
            for(int i=0;i<3;i++){
                float p=CardStep(weak,-.035f+.055f*i,.47f+i*.055f),sx=589-360*p,sy=446-17*p-14*Sin(p*PI);
                IntroGlow(sx,sy,29,29,cyan,.74f*fade);
                CardStar(sx,sy,8,0xa7fffc,fade);
            }
            return;
        }
        float px=x+188,py=y-172;
        IntroGlow(px,py,81,81,0x75fdec,.604f);
        IntroGlow(px,py,36,36,0xacfffd,.824f);
        CardBand(px,py,133,.84f,0xb8fff4);
        IntroSheet(520,h,-.045f,.55f,px,py,190,false,0,.97f);
    }
    void IntroAccents(int id,float t,float h,float weak,float x,float y,float z,bool front){
        int color=cardGold[id];
        if(!front){
            IntroGlow(x,y-cardBack[id],268,268,color,h<0?.188f:.298f);
            IntroGlow(x,433,id==4?236:289,20,0x00071e,.86f,false);
            if(h>=0){
                IntroGlow(x,419,286,56,cardGlow[id],.34f);
                if(effects)for(int i=0;i<28;i++){
                    float q=CardWrap(i*.25f+(t+.72f)*(.13f+.2f*cardNoise[i+3]));
                    float w=cardNoise[i+117]*75,dx=i%2==1?1:-1;
                    float px=480+dx*(134+q*375),py=391-q*cardNoise[i+684]*201+19*Sin(i);
                    IntroLine(px,py,px+w*dx,py-w*.24f,1+cardNoise[i],color,.52f*q*(1-q));
                }
            }
            switch(id){
                case 1:CourtKoi(t,h,x,y);break;
                case 2:GroveSweep(t,h,x,y,z);break;
                case 3:ForgeDive(t,h,weak);break;
                case 4:StationBeat(t,h,weak);break;
                case 5:VesselOrbit(t,h,x,y);break;
            }
        }else{
            switch(id){
                case 1:CourtPounce(t,h,weak,x,y);break;
                case 2:GroveDud(weak);GroveLeaves(t,h,true);break;
                case 3:ForgeVapor(h,weak,x);break;
                case 4:if(h>=0)IntroSheet(505,h,-.01f,.46f,451,409,649,false,0,1-CardStep(h,.15f,.41f));break;
                case 5:VesselGem(t,h,weak,x,y);break;
            }
            CardDebris(x,433,(t-cardGroundHit[id])/.56f,color);
            CardDebris(x,438,h/.68f,color);
        }
    }
}
}
