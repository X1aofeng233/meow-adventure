using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    internal bool EntranceEnglish;
    static readonly int[] crestColors={0,0xffbd58,0x83ffc2,0xffcd77,0xff94cb,0x81fffb};
    static readonly int[] flareColors={0,0xff7136,0x3bda95,0xf58c46,0xfe389c,0x7386ff};
    static readonly float[] plateZoom={0,1.064f,1.045f,1.19f,1.06f,1.04f};
    static readonly float[] beatTime={0,1.026f,1.03f,1.452f,.979f,.79f};
    static readonly int[] floorLeft={0,288,730,177,297,307};
    static readonly int[] floorTop={0,532,482,529,519,568};
    static readonly int[] floorWidth={0,687,488,803,711,666};
    int entranceArt;
    Sprite introVista,introFloor,introName,introEnglish;
    float unit,fadeInk,shakeX,shakeY,lensScale;
    float entryBlend,entryHome;
    Portrait entryBody;
    static float PulseAt(float t,float a,float b,float c,float d)=>Curve(t,a,b)*(1-Curve(t,c,d));
    Sprite LoadPlane(string path,int x=0,int y=0,int w=0,int h=0){
        var tex=Resources.Load<Texture2D>("Entrance/"+path);
        if(!tex){Debug.LogError("Missing entrance "+path);return null;}
        if(w==0){w=tex.width;h=tex.height;}
        return Sprite.Create(tex,new Rect(x,tex.height-y-h,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
    }
    void ReleaseEntranceArt(){
        void Drop(Sprite s){
            if(!s)return;
            var tex=s.texture;Destroy(s);
            if(tex)Resources.UnloadAsset(tex);
        }
        Drop(introVista);Drop(introFloor);Drop(introName);Drop(introEnglish);
        introVista=introFloor=introName=introEnglish=null;entranceArt=0;
    }
    void ReadyPortrait(int id){
        if(entranceArt==id)return;
        ReleaseEntranceArt();entranceArt=id;
        introVista=LoadPlane("Vista"+id);
        introName=LoadPlane("Title"+id);
        introEnglish=LoadPlane("English"+id);
        int w=floorWidth[id];
        introFloor=LoadPlane("Ground"+id,floorLeft[id],floorTop[id],w,RoundToInt(w*112f/960));
    }
    void EntranceCamera(){
        int id=g.L;
        ReadyPortrait(id);
        float now=g.IntroTime,remain=g.IntroDuration-now;
        entryHome=1-Curve(remain,.048f,.455f);
        entryBlend=Curve(now,.106f,.435f)*(1-entryHome);
        // The boss position comes from the same Battle instance to which
        // control will be returned. Never move its body to stage a shot.
        float zoom=now<.46f?1.18f+1.03f*Curve(now,0,.353f):1+.51f*Curve(remain,.05f,.395f);
        float dx=hw-hw/zoom,dy=hh-hh/zoom;
        float push=Curve(now,0,.353f);
        float focusX=now<.46f?Lerp(g.p.x,g.b.x,push):Lerp(cx,g.b.x,Curve(remain,.05f,.395f));
        float focusY=g.b.y+(id==5?.42f:.81f);
        cx+=Clamp(focusX-cx,-dx,dx);
        cy+=Clamp(focusY-cy,-dy,dy);
        hw/=zoom;hh/=zoom;
        unit=Min(hw/480,hh/270);
        Cam.orthographicSize=hh;
        Cam.transform.position=new Vector3(cx,cy,-10);
    }
    float IX(float x)=>cx+((x-480)*lensScale+shakeX)*unit;
    float IY(float y)=>cy-((y-270)*lensScale+shakeY)*unit;
    void IntroDecal(Sprite sprite,float x,float y,float w,float h,int rgb,float alpha=1,float angle=0,bool flip=false){
        if(!sprite||alpha<=0||fadeInk<=0)return;
        var dim=sprite.bounds.size;
        Paint(sprite,IX(x),IY(y),unit*lensScale*w/dim.x,unit*lensScale*h/dim.y,C(rgb,Clamp01(alpha*fadeInk)),flip,-angle*Rad2Deg);
    }
    void IntroRect(float x,float y,float w,float h,int rgb,float alpha=1,float angle=0){
        IntroDecal(white,x,y,w,h,rgb,alpha,angle);
    }
    void IntroGlow(float x,float y,float rx,float ry,int rgb,float alpha,bool add=true){
        float k=unit*lensScale;
        SkyPool(SkyX(IX(x)),SkyY(IY(y)),rx*1280*k/hw,ry*720*k/hh,rgb,alpha*fadeInk,add);
    }
    void IntroLine(float x1,float y1,float x2,float y2,float width,int rgb,float alpha=1){
        float dx=x2-x1,dy=y2-y1;
        IntroRect((x1+x2)*.5f,(y1+y2)*.5f,Sqrt(dx*dx+dy*dy),width,rgb,alpha,Atan2(dy,dx));
    }
    int IntroFrame(string key,float time)=>Art.IndexAt(key,time);
    void IntroSpr(string key,float f,float x,float y,float scale,bool flip=false,float rot=0,float alpha=1){
        PortraitInk(key,f,x,y,scale,flip,rot,alpha,0xffffff);
    }
    void PortraitInk(string key,float f,float x,float y,float scale,bool flip,float rot,float alpha,int tint){
        if(alpha*fadeInk<=0||scale<=0)return;
        var s=Art.Pose(key,FloorToInt(f));
        if(!s)return;
        var ink=Art.Bounds(s);
        float k=scale*100,angle=(flip?rot:-rot);
        float dx=-ink.center.x*k*(flip?-1:1),dy=-ink.yMin*k;
        int prev=used;
        Paint(s,IX(x+dx*Cos(angle)-dy*Sin(angle)),IY(y-dx*Sin(angle)-dy*Cos(angle)),
            k*unit*lensScale,k*unit*lensScale,C(tint,Clamp01(alpha*fadeInk)),flip,angle*Rad2Deg);
        if(key=="starCrystal"&&used>prev)
            UseLayerMaterial(pool[prev],StarCrystals.Finish(Clamp(g.b.ActiveCabinIndex,0,3)));
    }
    void IntroSheet(int key,float time,float start,float len,float x,float y,float width,bool mirror=false,float angle=0,float alpha=1){
        if(!effects||time<start||time>=start+len||alpha*fadeInk<=0)return;
        var track=Track(key);
        float scale=unit*lensScale*width*track.ppu/track.size;
        int index=FloorToInt((time-start)/len*(track.cels.Length/2));
        Vfx(key,index*.02f,IX(x),IY(y),mirror?-1:1,scale,scale,-angle*Rad2Deg,Clamp01(alpha*fadeInk));
    }
    void FrameBands(){
        float w=hw-480*unit,h=hh-270*unit;
        if(w>.0001f){
            RectAt(cx-hw+w/2,cy,w,hh*2,C(0x050a18));
            RectAt(cx+hw-w/2,cy,w,hh*2,C(0x050a18));
        }
        if(h>.0001f){
            RectAt(cx,cy-hh+h/2,2*hw,h,C(0x050a18));
            RectAt(cx,cy+hh-h/2,2*hw,h,C(0x050a18));
        }
    }
    void PortraitStage(int id,float now,float hit,float flash){
        int main=crestColors[id];
        float z=plateZoom[id]+.065f*(1-Curve(now,.5f,g.IntroDuration-1.82f))+.03f*flash;
        float drift=8*Sin(.88f*(now+.72f));
        IntroDecal(introVista,480+drift,241+29*z,960*z,540*z,0xffffff);
        IntroRect(480,270,960,540,0x021125,.18f);
        IntroGlow(480,-135,930,485,0x02091b,.94f,false);
        if(id<=2){
            float source=id==1?181:689;
            IntroGlow(source,id==1?142:90,121,121,main,.27f);
            for(int i=0;i<4;i++){
                float x=source+i*50+12*Sin(now*.73f+i);
                IntroLine(x,-30,x+(id==1?292:-292),476,7+7*i,0xd4ffff,.032f);
            }
        }else if(id==3){
            IntroGlow(480,159,280,280,0xffb452,.22f);
            for(int i=0;i<3;i++)IntroGlow(390+300*Sin(now*.59f+i*2),264+62*i,491,91,0xaecfe4,.14f);
        }else if(id==4){
            IntroGlow(691,116,98,98,0xc1ebff,.45f);
            IntroGlow(156,369+10*Sin(3*now-1),250,152,0x00eaff,.20f);
            IntroGlow(804,369+10*Sin(3*now+1),250,152,0xff4cc6,.16f);
        }else{
            IntroGlow(736,144,133,133,0xffc576,.32f);
            IntroGlow(479,342,469,150,0x7377ff,.24f);
        }
        if(effects)IntroWeather(id,now,false);
        if(hit>=0){
            IntroGlow(480,85,950,544,0x081128,.64f,false);
            IntroGlow(480,294,469,155,flareColors[id],.25f);
        }
        float floorY=id==5?466:433;
        IntroDecal(introFloor,480,floorY+56,960,112,0xffffff);
        IntroRect(480,(floorY+540)*.5f,960,540-floorY,0x030d23,.38f);
        IntroGlow(480,floorY+2,542,17,main,.31f);
        IntroGlow(480,573,844,184,0x000411,.95f,false);
        IntroGlow(-53,270,300,603,0x02091c,.75f,false);
        IntroGlow(1013,270,300,603,0x02091c,.75f,false);
        IntroRect(480,270,960,540,0x010513,.61f*PulseAt(hit,-.29f,-.14f,-.04f,0));
        IntroRect(480,270,960,540,main,.17f*flash);
    }
    void NameBehindBoss(float h,int main){
        if(h<0||entryHome>.94f)return;
        var title=EntranceEnglish?introEnglish:introName;
        float impact=Pow(1-Phase(h,0,.145f),3),a=(1-.23f*impact)*(1-Curve(entryHome,0,.74f));
        float x=480+impact*2*Sin(96*h),y=218+impact*Cos(87*h),k=1+.005f*impact;
        IntroDecal(title,x,y+4,912*k,424*k,0x030916,.68f*a);
        IntroDecal(title,x,y,912*k,424*k,0xffffff,a);
        if(h<.49f&&effects)IntroGlow(105+779*h/.49f,83+105*h/.49f,118,12,main,Sin(PI*h/.49f)*.20f);
    }
    void DrawEntrance(){
        int id=g.L,main=crestColors[id];
        float now=g.IntroTime,h=now-g.IntroDuration+1.82f,u=h+.91f,q=entryBlend;
        drawOrder=100;shakeX=shakeY=0;lensScale=fadeInk=1;
        entryBody=default;
        if(q<.9999f){
            if(id==3)SteamArena(g.b);
            if(id==4)for(int i=0;i<2;i++)NeonBoard(g.b,i);
            Arena();Player();
            signs.Clear();
        }
        drawOrder=2000;
        if(now<.102f)IntroRect(480,270,961,541,0x102438,1-Curve(now,0,.102f));
        if(q>0){
            float flash=h<0?0:1-Curve(h,.01f,.21f);
            float impulse=.43f*Max(0,1-Abs(now-beatTime[id])/.112f)+flash;
            if(effects){shakeX=Round(impulse*5*Sin(now*134));shakeY=Round(impulse*5*Cos(now*119));}
            lensScale=1+.035f*impulse+.054f*PulseAt(h,-.3f,-.065f,-.03f,0);
            fadeInk=q;
            PortraitStage(id,now,h,flash);
            float zoom=lensScale,dx=shakeX,dy=shakeY;
            lensScale=1;shakeX=shakeY=0;
            NameBehindBoss(h,main);
            lensScale=zoom;shakeX=dx;shakeY=dy;
            var pose=PickPortrait(id,now,u,h);
            float x=pose.x,y=pose.y,k=pose.z;
            if(q<1&&entryBody.key!=null){
                float s=SmoothStep(0,1,q);
                if(q<.16f)pose=entryBody;
                var ink=Art.Bounds(Art.Pose(pose.key,FloorToInt(pose.frame)));
                x=Lerp(480+(entryBody.x-cx)/unit,x,s);
                y=Lerp(270-(entryBody.y-cy)/unit,y,s);
                k=Lerp(entryBody.z/(Max(.01f,ink.height)*100*unit),k,s);
            }
            if(h>=0)IntroGlow(x,y-113,id==1?321:249,176,0x00091a,.80f,false);
            IntroAccents(id,now,h,u,x,y,k,false);
            float dim=PulseAt(h,-.29f,-.137f,-.042f,.004f);
            if(h>=0)PortraitInk(pose.key,pose.frame,x,y+5,k,pose.left,pose.angle,.84f,0x020c1e);
            PortraitInk(pose.key,pose.frame,x+(pose.left?2:-2),y-2,k,pose.left,pose.angle,.82f,main);
            fadeInk=1;
            IntroSpr(pose.key,pose.frame,x,y,k,pose.left,pose.angle);
            fadeInk=q;
            if(dim>0){
                PortraitInk(pose.key,pose.frame,x,y,k,pose.left,pose.angle,.9f*dim,0x222033);
                IntroGlow(x,y-127,343,13,main,dim*.56f);
                IntroGlow(x,y-127,285,2,0xfffddd,dim*.78f);
            }
            IntroAccents(id,now,h,u,x,y,k,true);
            if(effects){fadeInk=.77f*q;IntroWeather(id,now,true);}
            shakeX=shakeY=0;lensScale=fadeInk=1;
            float head=PulseAt(now,.26f,.46f,g.IntroDuration-2.01f,g.IntroDuration-1.848f);
            float op=PulseAt(now,g.IntroDuration-3.09f,g.IntroDuration-2.97f,g.IntroDuration-.38f,g.IntroDuration-.11f);
            IntroGlow(480,26,263,52,0x020a1a,head*.93f,false);
            float width=EntranceEnglish?304:238;
            for(int d=-1;d<=1;d+=2){
                IntroLine(480+d*171,25,480+d*233,25,1,main,.86f*head);
                IntroRect(480+d*171,25,6,6,main,head,PI/4);
            }
            IntroGlow(480,488,width+220,75,0x010a1b,op,false);
            IntroGlow(480,488,width+94,54,0x010b1d,op,false);
            for(int d=-1;d<=1;d+=2){
                IntroRect(480+d*width,488,9,9,main,op,PI/4);
                IntroLine(480+d*width,488,480+d*(width+77),488,1.5f,main,.90f*op);
            }
        }
        FrameBands();
    }
}
}
