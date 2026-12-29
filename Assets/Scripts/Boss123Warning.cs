using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
// Read the completed simulation tick. A spent attack may finish its animation
// but should not keep advertising a second hit.
public sealed partial class Battle {
    internal bool WarnZoneOpen => !hit || hurt;
    internal bool WarnFeatherOpen => !featherHit || (hurt && Source=="落羽");
    internal bool WarnJetOpen => !steamHit || (hurt && Source=="高温蒸汽");
    internal bool WarnDiveOpen => !impactHit || (hurt && Source=="俯冲");
    internal int WarnAimLength => aimLength;
    internal bool WarnArrowLaunch => shotDelay>.70f;
    internal Vector2 WarnArcherTarget => new Vector2(px,py+.2f);
}

public sealed partial class WorldView {
    // One point for each future Zone call, including the clamped final step.
    // Reuse the buffers when the cat moves during the tracking phase.
    readonly Vector2[] marketArc=new Vector2[18], vineArc=new Vector2[87];

    void WarnVine(Battle b){
        if(!b.WuShield)return;
        bool start=b.step=="VineSwipe"&&b.Elapsed==0;
        if(!start&&b.step!="VineTell")return;
        float elapsed=0;
        for(int i=0;i<vineArc.Length;i++){
            elapsed+=Motor.Dt;
            float u=Clamp01(elapsed/1.74f);
            vineArc[i]=new Vector2(b.SwingX(u),Battle.SwingY(u));
        }
        WarnPath(vineArc,2.25f,.94f,start?1:b.Progress,start||b.remaining<=.30f);
    }

    void WarnPounce(Battle b,Battle.Mark m){
        float elapsed=0;
        for(int i=0;i<marketArc.Length;i++){
            elapsed+=Motor.Dt;
            float u=Clamp01(elapsed/.35f);
            marketArc[i]=new Vector2(b.x+(m.x-b.x)*u,b.y+(m.y-b.y)*u+3*u*(1-u));
        }
        WarnPath(marketArc,m.w,m.h,b.step=="Jump"?1:b.Progress,m.text=="锁定");
    }

    void WarnMarketArrow(Battle b,Battle.Mark m){
        var origin=new Vector2(m.x,m.y+.4f);
        var offset=b.WarnArcherTarget-origin;
        float angle=(float)System.Math.Atan2(offset.y,offset.x);
        var delta=new Vector2(6*(float)System.Math.Cos(angle),6*(float)System.Math.Sin(angle))*Motor.Dt;
        // MarketItems advances first and tests for contact even on the last
        // step. These darts cross the platforms and have no wall cutoff.
        var end=origin;
        for(float life=1.5f;life>0;life-=Motor.Dt)end+=delta;
        bool launch=b.WarnArrowLaunch;
        WarnRay(origin.x,origin.y,end.x,end.y,launch?1:Clamp01(b.AimClock/.7f),launch,
            Min(offset.magnitude,(end-origin).magnitude));
    }

    bool WarnEarlyBoss(Battle.Mark m){
        var b=g.b;
        if(m.kind=="enemy"&&g.L==1&&m.phase==1){
            WarnMarketArrow(b,m);
            return false; // Keep the archer, alert and energy pickup offsets.
        }
        if(m.kind=="carrier"&&g.L==2&&m.phase==1){
            WarnBox("area",m.x,m.y,3.1f,1.65f,Clamp01((1.2f-b.InkFuse)/2.2f),false);
            return false;
        }
        if(m.kind!="zone"||g.L>2)return false;
        bool live=m.phase==2,locked=m.text=="锁定";
        bool bomb=g.L==2&&m.w==3.1f;
        int face=b.Facing;
        float q=live?1:b.Progress;
        string kind="melee";
        // The simulation can already be in the following state on the last
        // tick of a tell. The emitted mark still owns that tick's geometry.
        if(g.L==1){
            if(m.h==.85f){
                if(!live)WarnPounce(b,m);
                else if(b.WarnZoneOpen)WarnBox("dash",m.x,m.y,m.w,m.h,1,true,true,b.ink?.face??face);
                kind=null;
            }else{
                if(b.step=="Swipe")q=1;
                locked=q>=.7f;
                face=m.x<b.x?-1:1;
            }
        }else if(bomb){
            kind="area";
            q=live?1:Clamp01((1.2f-b.InkFuse)/2.2f);
            locked=true;
        }else if(m.w==26||m.w==3.3f){
            kind=m.w==26?"wave":"area";
            if(b.step=="Wave"||b.step=="Ambush")q=1;
            locked=q>=.7f;
        }else if(m.w==2.25f){
            kind="dash";
            face=b.Side;
        }else if(m.w==2.5f){
            // During the fall only the landing patch is dangerous, and only
            // once ImpactHold starts. The column above it is traversable.
            kind="area";
            m.h=1.45f;
            q=live||b.step=="ImpactHold"?1:Clamp01((b.step=="Plunge"?1.64f+b.Elapsed:b.Elapsed)/1.94f);
            if(!live)WarnStamp(2,m.x,m.y+m.h+.42f,.93f,.78f,q);
        }else{
            if(b.step=="PalmA"||b.step=="PalmB")q=1;
            if(m.w==1.8f)kind="vertical";
            face=b.ink?.swipe??face;
        }
        if(kind!=null&&(!live||bomb||b.WarnZoneOpen))
            WarnBox(kind,m.x,m.y,m.w,m.h,q,locked||live,live,face);
        if(effects||live)BossZone(m);
        if(!string.IsNullOrEmpty(m.text)){
            float rise=g.L==2&&m.w==2.5f?1.18f:.31f;
            Tag(m.x,m.y+m.h+rise,m.text,live?Fire:Gold);
        }
        return true;
    }
}
}
