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
    bool Walk(Foe f,float dx,bool canFall=false){
        float next=f.x+dx;
        if(!Clear(tiles,next,f.y,.29f,.72f))return false;
        foreach(var d in devices)if(d.key=="shop"&&Abs(f.y-d.y)<1&&Abs(next-d.x)<1.8f)return false;
        if(Ground(tiles,next,f.y,.03f)==null&&(!canFall||f.Elite))return false;
        f.x=next;f.moving=true;return true;
    }
    public void Enemies(){
        int attackers=0;foreach(var f in foes)if(!f.Dead&&(f.wind>0||f.charge>0))attackers++;
        for(int i=shots.Count-1;i>=0;i--){
            var s=shots[i];s.x+=s.dx*Dt;s.y+=s.dy*Dt;s.life-=Dt;s.age+=Dt;
            bool remove=s.life<=0||!Clear(tiles,s.x,s.y,.07f,.08f);
            foreach(var d in devices)if(d.key=="shop"&&Abs(d.y-s.y)<1.1f&&Abs(s.x-d.x)<1.85f)remove=true;
            bool obstacle=remove;
            if(!remove&&Abs(s.x-p.x)<.37f&&Abs(s.y-p.y-.27f)<.35f){Hurt("飞弹");remove=true;}
            if(remove){
                ShotEnded(s,obstacle);
                FoeSound("弹体消散",s.x,s.y);
                shots.RemoveAt(i);
            }
        }
        foreach(var f in foes){
            if(f.Dead){
                f.lure=0;f.hasBellOrigin=false;
                if(f.respawn>0&&(f.respawn-=Dt)<=0){f.x=f.data.x;f.y=f.data.y;f.hp=f.max;f.tagged=false;f.vy=f.push=0;}
                continue;
            }
            // Tick even during wind-up, stun and knockback.
            f.lure=f.lure<=Dt+.00001f?0:f.lure-Dt;
            f.moving=false;f.danger-=Dt;f.flash-=Dt;f.stun-=Dt;f.rest-=Dt;
            float dist=p.x-f.x,dy=p.y-f.y;
            if(Abs(f.push)>.001f){
                float dx=Sign(f.push)*Min(f.sy,Abs(f.push));
                if(Walk(f,dx,true))f.push-=dx;else f.push=0;
                if(Ground(tiles,f.x,f.y,.03f)==null)f.push=0;
            }
            if(Ground(tiles,f.x,f.y,.03f,.008f)==null){
                f.vy-=29.43f*Dt;float ny=f.y+f.vy*Dt;
                foreach(var t in tiles)if(f.x>t.x&&f.x<t.x2&&f.y>=t.y&&ny<=t.y){ny=t.y;f.vy=0;}
                f.y=ny;f.wind=f.charge=f.lure=0;f.hasBellOrigin=false;
                if(ny<bottom-1.9f){
                    if(f.pushed&&!f.Elite)Defeat(f,"pit",f.fromSuper);
                    else {f.x=f.data.x;f.y=f.data.y;f.vy=0;}
                }
                continue;
            }
            if(f.data.tutorial||f.stun>0||Abs(f.push)>.001f)continue;
            if(f.charge>0){
                f.charge-=Dt;
                if(!Walk(f,f.face*.20f))f.charge=0;
                if(Abs(dist)<.8f&&Abs(dy)<.68f)Hurt("盾兵冲锋");
                if(f.charge<=.0001f){
                    f.charge=0;f.rest=1.8f;
                    FoeSound("盾兵垂盾",f.x,f.y);
                }
                continue;
            }
            int type=f.AttackType(L);
            if(f.wind>0){
                bool tracking=f.wind>f.LockTime;
                f.wind-=Dt;
                if(f.wind>f.LockTime){
                    f.face=dist>=0?1:-1;f.aim=(float)Atan2(dy-.1f,dist);
                }else if(tracking){
                    f.lockX=p.x;f.lockY=p.y+.3f;
                    FoeSound("锁定方向",f.x,f.y);
                }
                if(f.wind<=0){
                    f.releasedAt=sceneTime;
                    if(type==3){f.charge=.4f;FoeSound("推动",f.x,f.y);continue;}
                    if(f.shooting){
                        float v=type==2?6.5f:6;
                        shots.Add(new Shot{x=f.x,y=f.y+.4f,dx=(float)Cos(f.aim)*v,dy=(float)Sin(f.aim)*v,life=9/v,art=f.ArtKey(L)+"shot"});
                        FoeSound("敌方远射",f.x,f.y);
                    }else{
                        FoeSound(f.Elite?"J3_扑爪":type==2?"J2_挑爪":"J1_挥爪",f.x,f.y);
                        if(dist*f.face>=-.18f&&Abs(dist)<=(type==2?2.2f:1.6f)&&Abs(dy)<.7f)Hurt("近身爪击");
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
            if(f.rest>0)continue;
            bool ranged=type==1||type==2&&(Abs(dist)>=2.2f||Abs(dy)>.7f||Abs(dist)>1.6f&&f.shooting);
            float range=(ranged?8:type==3?5:6)*(f.Elite?1.2f:1);
            if(Abs(dist)>range||Abs(dy)>(ranged?(L>=4?2.45f:3.2f):.65f)||!Sight(f.x,f.y+.4f,p.x,p.y+.3f)){
                f.forget+=Dt;
                if(f.forget>2){f.aware=false;if(Abs(f.data.y-f.y)<.1f&&Abs(f.x-f.data.x)>.07f)Walk(f,Sign(f.data.x-f.x)*.046f);}
                continue;
            }
            f.forget=0;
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
