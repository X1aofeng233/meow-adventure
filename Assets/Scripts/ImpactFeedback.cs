using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
// Only accepted contacts enter this short-lived display list. In particular a
// strike which missed or was cancelled has no recovery hold, impulse or flash.
internal enum ImpactKind { Strike, Block, Push, Metal, Crystal }
public sealed partial class Game {
    internal struct Contact {
        public float at,x,y;
        public int face,ink;
        public bool gold;
        public ImpactKind kind;
    }
    internal readonly Contact[] impacts=new Contact[3];
    internal int ImpactCount {get;private set;}
    internal int HeavyCount {get;private set;}
    internal int visibleImpacts,impactVersion;
    internal bool CurrentContacts=>impactVersion==version&&visibleImpacts>0&&transit==null&&visualTime-impacts[0].at<.4f;
    internal float ShakeAt=-10;
    internal int ShakeDir;
    internal bool ShakeGold;
    int priority;
    bool blockedThisSwing;

    void StartContacts(){
        ImpactCount=HeavyCount=visibleImpacts=priority=0;
        blockedThisSwing=false;
        impactVersion=version;
    }
    // The round cat's two helpers have their own anchors. Neither counts as
    // damage to the shielded boss, even when both are hit on the same tick.
    void NoteHelperContact(){
        for(int i=cues.Count-1;i>=0&&cues[i].at==visualTime;i--){
            var c=cues[i];
            if(c.id=="neonHit"||c.id=="neonOut")
                NoteContact(c.x,c.y,c.dir,ImpactKind.Strike,c.id=="neonOut");
        }
    }
    void NoteFoeHit(Foe f,int face){
        if(sceneTime-f.lastContact>=.16f)f.firstHurt=sceneTime;
        f.lastContact=sceneTime;
        f.hitSide=face;
        f.bodyYield=act=="j3"&&claws==2?3:act=="j2"?2:1;
        NoteContact(f.x-face*.14f,f.y+(act=="slam"?.19f:act=="j2"?.59f:.41f),face,ImpactKind.Strike,f.hp<=0);
    }
    void NoteShove(Foe f,int side){
        f.pushedAt=sceneTime;
        f.pushOrigin=f.x;
        f.metalSkid=f.Shield;
        if(act=="kick"||f.Shield)
            NoteContact(f.x-side*.33f,f.y+.4f,side,f.Shield?ImpactKind.Metal:ImpactKind.Push);
    }
    void NoteContact(float x,float y,int face,ImpactKind kind,bool ends=false){
        bool block=kind==ImpactKind.Block;
        if(block&&blockedThisSwing)return;
        blockedThisSwing|=block;
        bool strike=kind==ImpactKind.Strike||kind==ImpactKind.Crystal;
        bool heavy=strike&&act=="j3"&&claws<=2&&(claws==2||ends);
        int ink=act=="dash"?39:act=="slam"?40:act=="hiss"?41:act=="j2"?36:
                act=="j3"&&claws<=2?(heavy?38:37):35;
        var note=new Contact{at=visualTime,x=x,y=y,face=face,kind=kind,ink=ink,gold=powered&&act!="roll"};
        // A second target in J3's second hitbox must not replay an earlier
        // finisher. Promote a graze as soon as a killing hit is confirmed.
        int rank=block?1:!strike?2:ink==37?3:claws==3&&act=="j3"?2:ends?6:heavy?5:4;
        ImpactCount++;
        bool firstHeavy=heavy&&HeavyCount==0;
        if(firstHeavy)HeavyCount++;
        bool main=visibleImpacts==0||firstHeavy||rank>priority&&(impacts[0].at==visualTime||priority<3);
        if(main){
            if(visibleImpacts>0 && visibleImpacts<impacts.Length &&
                (impacts[0].kind!=kind||Abs(impacts[0].x-x)>.27f))impacts[visibleImpacts++]=impacts[0];
            impacts[0]=note;priority=rank;
            visibleImpacts=Max(1,visibleImpacts);
            if((firstHeavy||ink==40&&strike)&&visualTime-ShakeAt>=.179f&&BreakAge>=.179f){
                ShakeAt=visualTime;ShakeDir=firstHeavy?face:0;ShakeGold=firstHeavy&&powered;
            }
        }else if(visibleImpacts<impacts.Length)impacts[visibleImpacts++]=note;
    }
}

public sealed partial class WorldView {
    internal bool impactShake=true;
    bool nearWarning;
    // Never move a reticle separately from its projectile or its platform.
    // Avoid starting an impulse when a landing or a dodge needs precision.
    bool PrecisionMoment(){
        if(g.hitFlash>0||g.HurtAge<.2f||g.transit!=null||g.Crossing||g.RidingPipe||
           p.floor==null||p.landing>0||g.won||g.page!=Page.Play||g.act=="roll"||
           p.x-p.floor.x<.42f||p.floor.x2-p.x<.42f)return true;
        foreach(var shot in g.shots)
            if(Abs(shot.x-p.x)<2.2f&&Abs(shot.y-p.y)<1.8f)return true;
        foreach(var f in g.foes)
            if(!f.Dead&&(f.charge>0||f.wind>0&&f.wind<=.21f))return true;
        if(g.b!=null)foreach(var m in g.b.marks)
            if(m.phase==1||m.phase==2)return true;
        return false;
    }
    void ImpactCamera(bool animate){
        nearWarning=PrecisionMoment();
        if(!impactShake||!animate)return;
        float age=g.visualTime-g.ShakeAt;
        bool crack=g.BreakAge<.06f&&age>=.18f;
        if(crack)age=g.BreakAge;
        if(age<0||age>=.079f||!crack&&!g.CurrentContacts||nearWarning)return;
        int tick=RoundToInt(age/Motor.Dt);
        float impulse=!crack&&g.ShakeGold?(tick==0?2:tick==1?1:tick==3?-1:0):(tick<2?1:0);
        float delta=Round(impulse*Cam.pixelHeight/720f)*(2*hh/Max(Cam.pixelHeight,1));
        int side=crack?g.BreakSide:g.ShakeDir;
        Cam.transform.position+=side==0?new Vector3(0,-delta,0):new Vector3(-delta*side,0,0);
    }
    // Frame corrections affect the dressed sprite and all accessories together.
    // The movement root, shadow, input buffering and hitboxes are left alone.
    void ContactPose(string k,int dir,ref float clock,ref float x,ref float y){
        if(k=="hurt"){clock=Clamp(clock-.01f,0,.158f);return;}
        bool claw=k=="j1"||k=="j2"||k=="j3";
        if(!claw&&k!="kick"&&k!="slam"&&k!="hiss")return;
        float tick=Round(clock*1000f)*.001f+.0001f;
        if(claw&&g.InkClaws==0){
            float key=k=="j1"?.05f:k=="j2"?.06f:.07f;
            tick=Max(tick,key+.0001f);
        }
        if(k=="kick"&&tick<.04f)tick=.0401f;
        clock=Min(tick,Art.Duration(k)-.001f);
        if(!g.CurrentContacts||g.act!=k)return;
        ref var c=ref g.impacts[0];
        float age=MobClock(g.visualTime-c.at);
        if(age<0||age>.159f)return;
        float px=hh/360;
        if(c.kind==ImpactKind.Block){
            if(!claw)return;
            if(age<.06f)clock=k=="j1"?.055f:k=="j2"?.065f:.075f;
            x-=dir*px*Round(2*Clamp01(1-age/.08f));
            return;
        }
        if(k=="kick"){
            x+=dir*px*Round(3*Clamp01(1-age/.12f));
            if(tick<.24f)clock=.14f;
            return;
        }
        if(k=="j2"&&tick>=.23f&&tick<.25f)clock=.229f;
        if(k=="j3"&&c.ink==38&&tick>=.3f&&tick<(c.gold?.34f:.32f))clock=.299f;
        if(k=="slam"&&tick>=.325f&&tick<.345f)clock=.324f;
        if(k=="hiss"||c.ink==37)return;
        float force=Clamp01(1-age/(c.ink==38?.1f:k=="j1"?.04f:.06f));
        x-=dir*px*Round((c.ink==38?2:1)*force);
        y+=px*Round((k=="j2"?1:c.ink==38||k=="slam"?-1:0)*force);
    }
    void DrawImpacts(){
        if(!g.CurrentContacts)return;
        for(int i=g.visibleImpacts-1;i>=0;i--){
            ref var c=ref g.impacts[i];
            float age=MobClock(g.visualTime-c.at);
            if(age<0||age>.2f||!Seen(c.x,c.y,2))continue;
            if(c.kind==ImpactKind.Push||c.kind==ImpactKind.Metal||c.kind==ImpactKind.Block){
                PalmContact(c,age,i!=0);
                continue;
            }
            int ink=c.ink;
            bool main=i==0,graze=ink==37;
            float lifetime=main?(graze?.06f:ink==38||ink==40?.14f:ink==35?.08f:.10f):.06f;
            if(age>=lifetime)continue;
            float u=age/lifetime,glint=1-u*u;
            float x=c.x,y=c.y,px=hh/360;
            bool cool=ink==36||graze||ink==39||c.kind==ImpactKind.Crystal;
            int color=cool?0x8BF3FF:ink==41?0xE2A5FF:0xFFCE69;
            float size=main?(graze?.52f:ink==38?.89f:.74f):.4f;
            if(g.hitFlash>0)size*=.65f;
            if(effects&&main&&c.kind!=ImpactKind.Crystal)
                Vfx(ink,age,x,y,c.face,size,size,alpha:glint*.86f);
            if(effects&&main&&c.kind!=ImpactKind.Crystal&&!g.Introducing){
                if(c.gold&&!graze&&age<.1f)
                    LightAt(GlowKey.KGlint,x+.14f*c.face,y+.1f,.8f*glint,c.face,.42f,.42f);
                continue;
            }
            float radius=(main?(ink==38?5:3):2)*px;
            if(age<.041f){
                RectAt(x,y,radius*1.55f,radius*1.55f,C(color,glint),45);
                RectAt(x,y,radius,radius,C(0xFFFFDF,glint),45);
            }
            int n=!main?1:graze?2:ink==38?5:ink==35?2:3;
            for(int j=0;j<n;j++){
                float a=(j-(n-1)*.5f)*.86f+(ink==36?1.24f:ink==40?.88f:.14f);
                float dx=Cos(a)*c.face,dy=Sin(a),r=(4+u*(j%2==0?15:11))*px*size;
                float length=(1-u)*(j%2==0?8:6)*px*size;
                Line(x+dx*r,y+dy*r,x+dx*(r+length),y+dy*(r+length),px*(c.gold&&main?2.7f:1.6f),C(c.gold?0xFFD95E:color,glint));
            }
            if(c.gold&&main&&!graze&&age<.1f){
                float h=px*(1-age/.1f);
                for(int j=-1;j<=1;j+=2){
                    float star=x+j*px*(8+u*8),tip=y+px*(j==1?13:7);
                    RectAt(star,tip,h*2,h*8,C(0xFFEB8C,glint));
                    RectAt(star,tip,h*6,h*2,C(0xFFFEDC,glint));
                }
            }
        }
    }
    void PalmContact(Game.Contact c,float age,bool secondary){
        bool block=c.kind==ImpactKind.Block,metal=c.kind!=ImpactKind.Push;
        float u=age/(block?.12f:.18f);
        if(u>=1)return;
        float f=1-u,dx=c.face,x=c.x,y=c.y,px=hh/360;
        int rim=metal?0x87CDFF:0xFFB469,core=metal?0xE2FCFF:0xFFF0CD;
        float lead=x+dx*.09f*u;
        if(!block&&age<.085f){
            float q=Clamp01(1-age/.09f);
            Halo(lead,y,.64f,C(rim,.31f*q));
            for(int j=-1;j<=1;j+=2){
                RectAt(lead,y+j*.09f,.15f*q,.19f*q,C(rim,q),35*j);
                RectAt(lead,y+j*.09f,.09f*q,.14f*q,C(core,q),35*j);
            }
        }
        int n=block||secondary||!effects?3:5;
        for(int i=0;i<n;i++){
            float sy=(i%2==0?1:-1)*(.24f+.08f*i),sx=dx*(block?-.09f:(i-1)*.11f);
            float along=.22f+.78f*(1-f*f);
            float tx=x+sx*along,ty=y+sy*along-.12f*u*u;
            Line(tx,ty,tx-sx*.36f*f,ty-sy*.36f*f,px*2.4f,C(rim,f));
            RectAt(tx,ty,px*2,px*2,C(core,f),45);
        }
    }
    void Skid(Foe f){
        float age=MobClock(t-f.pushedAt);
        if(age<0||age>=.22f||Abs(f.x-f.pushOrigin)<.01f||!f.moving||f.vy!=0||Abs(f.push)<.001f)return;
        float side=Sign(f.x-f.pushOrigin),x=f.x-side*.29f,y=f.y;
        int dust=g.L==2?0xEBC983:g.L==5?0xBCABF6:0xE0EBF6;
        if(effects)Strip("fx/dust",x-side*.18f,y+.13f,.95f,.42f,age,-(int)side,A(Color.white,.55f));
        for(int i=0;i<(effects?3:1);i++){
            float u=Repeat(6*age+i*.32f,1),r=1-u;
            float xx=x-side*(u*.38f+.04f),yy=y+.04f+u*r*(i+1)*.24f;
            if(f.metalSkid){
                Line(xx,yy,xx+side*r*.23f,yy-.08f*r,.044f,C(0xFF962C,Min(1,1.55f*r)));
                RectAt(xx,yy,.066f,.066f,C(0xFFF5B7,Min(1,1.7f*r)),45);
            }else RectAt(xx,yy,.09f*r,.06f*r,C(dust,.84f*r),28);
        }
    }
}
}
