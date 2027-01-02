using System;
using System.Collections.Generic;
using static System.Math;
using static Paws.Motor;
namespace Paws {
public sealed partial class Game {
    // Store only rendering information, after the existing removal decision.
    // One cue per removed shot, including when several end in the same tick.
    internal static int MobWeapon(string art) {
        if(art==null||art.Length!=7||art[0]!='E'||art[1]<'0'||art[1]>'2'||art[2]<'0'||art[2]>'9')return 0;
        int n=(art[1]-'0')*10+art[2]-'0';
        return n<=25?n:0;
    }
    void ShotEnded(Shot s,bool obstacle) {
        int n=MobWeapon(s.art);
        if(n==0){Fx("foe/vanish",s.x,s.y);return;}
        int face=s.dx<0?-1:1;
        float radians=(float)Atan2(face*s.dy,face*s.dx);
        Fx(s.life<=0?"mob/fade":obstacle?"mob/wall":"mob/contact",s.x,s.y,face*n,radians);
    }
    void FoeSound(string cue,float x,float y){
        // Detection and attacks already require line of sight. Keep distant
        // impacts and shield resets outside the player's audible range.
        if(Abs(p.x-x)<=9.6f&&Abs(p.y-y)<=5.4f)Sfx(cue);
    }
    bool TrapAt(float x,float y){
        foreach(var d in devices)if(d.Period>0&&!d.used&&d.Covers(x,y))return true;
        return false;
    }
    // Projectiles and their warning rays pass through shops, but not solid tiles.
    internal bool ShotBlocked(float x,float y)=>!Clear(tiles,x,y,.07f,.08f);
    bool ShopBlocks(Foe f,float next)=>ShopBlocks(f.x,f.y,next);
    internal bool ShopBlocks(float current,float y,float next){
        foreach(var d in devices)if(d.key=="shop"&&Abs(y-d.y)<1&&Abs(next-d.x)<1.8f&&
            (current-d.x)*(next-current)<0)return true;
        return false;
    }
    // Search both ways along continuous ground. A dormant hazard is not a refuge.
    void Retreat(Foe f){
        f.wind=f.charge=f.lure=0;
        f.heardBell=null;
        f.avoidTraps=true;
        f.escaping=false;
        bool leftOpen=true,rightOpen=true;
        float ledge=float.NaN;
        // At equal distances, retreat toward the recorded bell origin.
        int firstSide=f.hasBellOrigin&&Abs(f.y-f.bellOriginY)<.1f&&f.bellOriginX>f.x?1:-1;
        for(int n=1;n<=100&&(leftOpen||rightOpen);n++){
            for(int candidate=0;candidate<2;candidate++){
                int side=candidate==0?firstSide:-firstSide;
                if(side<0?!leftOpen:!rightOpen)continue;
                float x=f.x+side*n*.10f;
                if(Ground(tiles,x,f.y,.03f)==null||!Clear(tiles,x,f.y,.29f,.72f)||ShopBlocks(f,x)){
                    if(float.IsNaN(ledge)&&!ShopBlocks(f,x)&&Ground(tiles,x,f.y,.03f)==null&&SafeLanding(x,f.y))ledge=x;
                    if(side<0)leftOpen=false;else rightOpen=false;
                    continue;
                }
                if(TrapAt(x,f.y)||TrapAt(x-.15f,f.y)||TrapAt(x+.15f,f.y))continue;
                f.refuge=x;f.escaping=true;return;
            }
        }
        if(!float.IsNaN(ledge)){f.refuge=ledge;f.escaping=true;}
    }
    // Only walk off a fully trapped platform if the first floor underneath
    // supports the whole body and the vertical route is unobstructed.
    bool SafeLanding(float x,float y){
        Tile floor=null;
        foreach(var t in tiles)if(x>t.x&&x<t.x2&&t.y<y&&(floor==null||t.y>floor.y))floor=t;
        if(floor==null||x-floor.x<.29f||floor.x2-x<.29f||y-floor.y>5)return false;
        for(float h=y;h>floor.y;h-=.1f)
            if(!Clear(tiles,x,h,.29f,.72f))return false;
        foreach(var d in devices)if(d.key=="shop"&&Abs(floor.y-d.y)<1&&Abs(x-d.x)<1.8f)return false;
        return Clear(tiles,x,floor.y,.29f,.72f)&&!TrapAt(x,floor.y);
    }
    bool Walk(Foe f,float dx,bool canFall=false){
        float next=f.x+dx;
        if(!Clear(tiles,next,f.y,.29f,.72f))return false;
        // Falling and shop entry are separate permissions. A trapped foe can always move out.
        if(ShopBlocks(f,next)){
            if(canFall&&f.kicked&&Abs(f.push)>.001f)Tell("商店保护区挡住了推击，请向外推",1.5f);
            return false;
        }
        if(f.avoidTraps&&!canFall&&!f.escaping&&f.lure<=0&&TrapAt(next,f.y)&&!TrapAt(f.x,f.y))return false;
        if(Ground(tiles,next,f.y,.03f)==null&&(!canFall||f.Elite))return false;
        f.x=next;f.moving=true;return true;
    }
    public void Enemies(){
        int attackers=0;foreach(var f in foes)if(!f.Dead&&(f.wind>0||f.charge>0))attackers++;
        for(int i=shots.Count-1;i>=0;i--){
            var s=shots[i];s.x+=s.dx*Dt;s.y+=s.dy*Dt;s.life-=Dt;s.age+=Dt;
            bool remove=s.life<=0||ShotBlocked(s.x,s.y);
            bool obstacle=remove;
            if(!remove&&Abs(s.x-p.x)<.37f&&Abs(s.y-p.y-.27f)<.35f){HurtFrom("飞弹",-s.dx,-s.dy);remove=true;}
            if(remove){
                ShotEnded(s,obstacle);
                FoeSound("弹体消散",s.x,s.y);
                shots.RemoveAt(i);
            }
        }
        foreach(var f in foes){
            if(f.Dead){
                f.hasBellOrigin=false;
                if(f.respawn>0&&(f.respawn-=Dt)<=0){f.x=f.data.x;f.y=f.data.y;f.hp=f.max;f.lostToPit=false;f.tagged=f.escaping=f.avoidTraps=false;f.heardBell=null;f.lure=f.lureCooldown=0;f.vy=f.push=0;}
                continue;
            }
            f.lureCooldown=Max(0,f.lureCooldown-Dt);
            f.lure=Max(0,f.lure-Dt);
            if(f.lure<.0001f)f.lure=0;
            f.moving=false;f.danger-=Dt;f.flash-=Dt;f.stun-=Dt;f.rest-=Dt;
            if(f.rest<=0||f.lure>0||f.escaping||f.stun>0)f.naturalOpening=false;
            float dist=p.x-f.x,dy=p.y-f.y;
            if(Abs(f.push)>.001f){
                float dx=Sign(f.push)*Min(f.sy,Abs(f.push));
                if(Walk(f,dx,true))f.push-=dx;else f.push=0;
                if(Ground(tiles,f.x,f.y,.03f)==null){f.kickFall=f.kickFlight;f.push=0;}
                if(Abs(f.push)<=.001f)f.kickFlight=false;
            }
            if(Ground(tiles,f.x,f.y,.03f,.008f)==null){
                if(f.vy==0&&f.pushed&&!f.Elite)NoteTerrainFall(f);
                f.vy-=29.43f*Dt;float ny=f.y+f.vy*Dt;
                foreach(var t in tiles)if(f.x>t.x&&f.x<t.x2&&f.y>=t.y&&ny<=t.y){ny=t.y;f.vy=0;}
                if(f.vy==0)f.kickFall=false;
                f.hasBellOrigin=false;f.escaping=false;f.y=ny;f.wind=f.charge=f.lure=0;
                if(ny<bottom-1.9f){
                    if(f.pushed&&!f.Elite)Defeat(f,"pit",f.fromSuper);
                    else {f.x=f.data.x;f.y=f.data.y;f.vy=0;}
                }
                continue;
            }
            f.kickFall=false;
            if(Abs(f.push)>.001f)continue;
            if(f.escaping){
                float dx=Motor.Clamp(f.refuge-f.x,-.10f,.10f);
                if(Abs(dx)<.001f){f.escaping=false;continue;}
                f.face=Sign(dx);
                bool stepOff=Ground(tiles,f.x+dx,f.y,.03f)==null&&SafeLanding(f.x+dx,f.y);
                if(!Walk(f,dx,stepOff)||Abs(f.x-f.refuge)<.001f){
                    f.escaping=false;
                    if(!stepOff&&TrapAt(f.x,f.y))Retreat(f);
                    else f.rest=Max(f.rest,.35f);
                }
                continue;
            }
            if(f.data.tutorial||f.stun>0)continue;
            // Keep the first level's reaction and recovery windows intact.
            // Elsewhere, losing sight during windup or recovery counts toward the same timeout.
            int type=f.AttackType(L);
            bool ranged=type==1||type==2&&(Abs(dist)>=2.2f||Abs(dy)>.7f||Abs(dist)>1.6f&&f.shooting);
            float range=(ranged?8:type==3?5:6)*(f.Elite?1.2f:1);
            bool visible=Abs(dist)<=range&&Abs(dy)<=(ranged?(L>=4?2.45f:3.2f):.65f)&&Sight(f.x,f.y+.4f,p.x,p.y+.3f);
            if(L!=1||f.rest<=0&&introGuide==null&&f.charge<=0&&f.wind<=0&&f.lure<=0&&!f.hasBellOrigin){
                f.forget=visible?0:f.forget+Dt;
                if(f.forget>2)f.aware=false;
            }
            if(f.charge>0){
                f.charge-=Dt;
                if(!Walk(f,f.face*.20f))f.charge=0;
                if(Abs(dist)<.8f&&Abs(dy)<.68f&&Sight(f.x,f.y+.4f,p.x,p.y+.3f))HurtFrom("盾兵冲锋",-dist,-dy);
                if(f.charge<=.0001f){
                    f.charge=0;f.rest=1.8f;
                    f.naturalOpening=f.rushHurts==hurts;
                    FoeSound("盾兵垂盾",f.x,f.y);
                }
                continue;
            }
            if(f.wind>0){
                bool tracking=f.wind>f.LockTime;
                f.wind-=Dt;
                if(tracking){
                    f.face=dist>=0?1:-1;f.aim=(float)Atan2(dy-.1f,dist);
                }
                if(tracking&&f.wind<=f.LockTime){
                    f.lockX=p.x;f.lockY=p.y+.3f;
                    FoeSound("锁定方向",f.x,f.y);
                }
                if(f.wind<=0){
                    f.releasedAt=sceneTime;
                    if(type==3){
                        f.charge=.4f;FoeSound("推动",f.x,f.y);
                        f.naturalOpening=false;
                        f.rushHurts=AwardPlay&&b==null&&f.data.official?hurts:-1;
                        if(f.rushHurts>=0)Reveal(10);
                        continue;
                    }
                    if(f.shooting){
                        float v=type==2?6.5f:6;
                        shots.Add(new Shot{x=f.x,y=f.y+.4f,dx=(float)Cos(f.aim)*v,dy=(float)Sin(f.aim)*v,life=9/v,art=f.ArtKey(L)+"shot"});
                        FoeSound("敌方远射",f.x,f.y);
                    }else{
                        FoeSound(f.Elite?"J3_扑爪":type==2?"J2_挑爪":"J1_挥爪",f.x,f.y);
                        if(dist*f.face>=-.18f&&Abs(dist)<=(type==2?2.2f:1.6f)&&Abs(dy)<.7f&&Sight(f.x,f.y+.4f,p.x,p.y+.3f))HurtFrom("近身爪击",-dist,-dy);
                    }
                    f.rest=(f.shooting?.95f:.75f)*(f.Elite?.75f:1);
                }
                continue;
            }
            if(f.lure>0){
                float dx=f.wait-f.x;
                if(Abs(dx)>.055f){f.face=Sign(dx);if(!Walk(f,Sign(dx)*.06f))f.lure=0;}
                continue;
            }
            if(f.hasBellOrigin){
                float remaining=f.bellOriginX-f.x;
                if(Abs(f.y-f.bellOriginY)<.1f&&Abs(remaining)>.001f){
                    f.face=Sign(remaining);
                    if(Walk(f,f.face*Min(Abs(remaining),.06f)))continue;
                }
                f.hasBellOrigin=false;
            }
            if(f.rest>0||introGuide!=null)continue;
            if(!visible){
                if(f.forget>2&&Abs(f.data.y-f.y)<.1f&&Abs(f.x-f.data.x)>.07f)Walk(f,Sign(f.data.x-f.x)*.046f);
                continue;
            }
            if(!f.aware){
                f.aware=true;f.rest=L==1&&f.data.x<41?1.5f:f.Elite?.15f:.3f;
                f.alertedAt=sceneTime;f.releasedAt=-10;
                FoeSound("发现目标",f.x,f.y);continue;
            }
            f.face=dist>=0?1:-1;
            if(!ranged&&type!=3&&Abs(dist)>(type==2?1.8f:1.28f)){Walk(f,f.face*.06f);continue;}
            if(attackGap>0||attackers>=(L==1?1:2))continue;
            attackGap=.4f;attackers++;f.shooting=ranged;f.aim=(float)Atan2(dy-.1f,dist);
            f.wind=f.WindTime;
            FoeSound("通用预警",f.x,f.y);
        }
    }
}
}
