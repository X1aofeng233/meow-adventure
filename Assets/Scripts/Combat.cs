using System;
using System.Linq;
using System.Collections.Generic;
using static System.Math;
using static Paws.Motor;
namespace Paws {
public sealed partial class Battle {
    // A finisher's first contact can close a window before its second hitbox.
    internal int AudioTargets=>level==1?(rangerHP>0?1:0)+(rightHP>0?1:0):
        level==2?(WuCarrier?1:0):level==4?GuardCount:0;
    internal bool AudioAtFloor=>level==4&&hp<=neonFloor;
}
public sealed partial class Game {
    public string act="";
    public float actTime,remaining,attackGap;
    float nextClaw,comboTimer,start,scale,slide;
    int combo,dir,claws;
    bool powered;
    public int AttackDirection=>dir;
    public float AttackLeadCorrection=>(.08f+.02f*combo-start)*Min(1,actTime/Max(start,.001f));
    partial void SampleMotion(float oldX,float oldY,bool grounded);
    partial void Swung(int arc);
    readonly HashSet<Foe> struck=new HashSet<Foe>();
    bool bossHit,wuConnected;
    float wuPushBuffer;
    bool BoxInReach(Device d,int facing)=>d.key=="box"&&!d.used&&!d.on&&facing>0&&d.x-p.x>=-.12f&&d.x-p.x<1.55f&&Abs(p.y-d.y)<.6f;
    public bool CanPushBox(Device d)=>p.floor!=null&&pushCD<=0&&act==""&&stun<=0&&glide<=0&&BoxInReach(d,p.face);
    // Resolve contacts per swing, independently from damage and from voice throttling.
    // A kill on any target in the same tick promotes a J3 graze to one heavy hit.
    bool soundMain,soundGraze,soundFollow,soundBlock,pendingGraze;
    void BlockSound(){
        if(soundBlock)return;
        soundBlock=true;Sfx("格挡");
    }
    void ContactSound(bool finish=false,string cue=null){
        if(cue==null&&act=="j3"&&claws==3){
            if(!soundFollow){soundFollow=true;Sfx("追击");}
            return;
        }
        if(soundMain)return;
        if(cue==null&&act=="j3"&&claws==1&&!finish){
            if(!soundGraze)pendingGraze=true;
            return;
        }
        soundMain=true;pendingGraze=false;
        Sfx(cue??(act=="j1"?"轻击_01":act=="j2"?"轻击_02":
            act=="j3"?"重击":act=="kick"?"推中":"技能触击"));
    }
    void Begin(string anim,float duration,string audio){
        soundMain=soundGraze=soundFollow=soundBlock=pendingGraze=false;
        StartContacts();
        act=anim;actTime=0;remaining=duration;dir=p.face;struck.Clear();bossHit=wuConnected=false;
        if(L==5&&b!=null)b.NewSwing();
        powered=r.power>0;scale=powered?1.4f:1;claws=0;Sfx(audio);
        AwardActionStart();BossAwardSwing();
    }
    public void Player(Keys k){
        if(k.dx!=0&&act!="roll"&&act!="dash")p.face=k.dx;
        nextClaw-=Dt;comboTimer-=Dt;
        if(k.claw)nextClaw=.12f;
        if(L==2 && b!=null && !b.WuPush && b.WuHasDud){
            wuPushBuffer=k.push?.36f:Max(0,wuPushBuffer-Dt);
            k.push=wuPushBuffer>0 && b.WuDudReady;
            if(wuPushBuffer>0)nextClaw=0;
        }else wuPushBuffer=0;
        AwardFlightStep(k);
        if(glide>0){glide-=Dt;if(k.skill==3||p.floor!=null)glide=0;k.skill=0;k.roll=k.push=k.super=false;nextClaw=0;}
        if(k.super&&r.energy==100&&r.power<=0&&stun<=0&&act==""){
            r.power=r.Suit==5?20:15;Array.Clear(r.cd,0,4);Tell("超级猫咪 · 技能免费");Fx("transform",p.x,p.y,p.face);Sfx("超级变身");
            AwardTransform();
        }
        if(k.roll&&rollCD<=0&&(act==""||act.StartsWith("j")&&claws>0)&&(p.floor!=null||!p.airRoll)){
            Begin("roll",.24f,"闪避");slide=2.6f*(1+.1f*r.Mod(4,1))/.24f;
            if(p.floor==null)p.airRoll=true;
            rollCD=1.10f*(1-.12f*r.Mod(4,0));invul=Max(invul,.18f);
        }
        if(act==""&&glide<=0&&stun<=0){
            if(k.skill>0)Cast(k.skill);
            else if(k.push&&pushCD<=0&&p.floor!=null){
                wuPushBuffer=0;Begin("kick",.57f-.05f*r.Mod(3,1),"推动");pushCD=.65f;
            }else if(nextClaw>0){
                combo=comboTimer>0?combo%3+1:1;nextClaw=0;
                float speed=1-.10f*r.Mod(1,1);
                start=(.08f+.02f*combo)*speed;
                Begin("j"+combo,(combo==1?.32f:combo==2?.34f:.44f)-(.08f+.02f*combo-start)-.018f*r.Mod(1,2),
                    combo==1?"J1_挥爪":combo==2?"J2_挑爪":"J3_扑爪");
                comboTimer=remaining+.30f;
            }
        }
        float forced=float.NaN;
        if(stun>0)forced=-p.face*3.125f;
        if(act=="dash"||act=="roll"){forced=slide*dir;k.jump=k.drop=false;}
        if(act=="slam"||act=="kick"){k.dx=0;k.jump=false;}
        p.speed=Min(7.8f,5*(r.power>0?1.15f:1)*(boost>0&&r.Suit==2?1.12f:1));
        p.groundAccel=40*(1+.2f*r.Mod(2,0));p.airAccel=28*(1+.2f*r.Mod(2,1));
        p.landTime=.08f*(1-.25f*r.Mod(2,2));
        var lastVine=p.vine;var platform=p.ignored;float prevY=p.y,prevX=p.x;
        var previousFloor=p.floor;
        bool grounded=p.floor!=null;
        // Add lowered heads only for player movement. They cannot become
        // permanent platforms or alter enemy sight and projectile paths.
        int terrainCount=tiles.Count;
        if(b==null)foreach(var d in devices)
            if(d.pressBlock!=null&&d.phase==2&&!d.used)tiles.Add(d.pressBlock);
        try{p.Step(tiles,k,vines,forced,glide>0,autoGrabVines:L==2);}
        finally{if(tiles.Count>terrainCount)tiles.RemoveRange(terrainCount,tiles.Count-terrainCount);}
        // Preserve the full airtime of the double jump between upper decks.
        float ceiling=glide>0?Max(6.35f,prevY-.04f):7.65f;
        if(L==4&&b!=null&&p.y>ceiling){
            p.y=ceiling;p.vy=Min(p.vy,0);
        }
        AwardMotion(previousFloor,lastVine,prevX,prevY);
        vineMotion=p.vine==null?0:Sign(p.y-prevY);
        if(p.ignored!=null&&platform!=p.ignored)Fx("drop",p.x,p.y,p.face);
        if(lastVine!=null&&p.Jumped)Fx("leap",p.x,p.y,p.face);
        if(p.Jumped)Fx(p.jumps==2?"double":"jump",p.x,p.y,p.face);
        if(p.Landed)Fx("land",p.x,p.y,p.face,2);
        if(p.Jumped)Sfx(p.jumps==2?"二段跳":"轻步跳起");
        if(p.Landed){if(p.boosted&&r.Suit==2)boost=1.5f;Sfx("落地");glide=0;}
        if(act==""){SampleMotion(prevX,prevY,grounded);return;}
        actTime+=Dt;remaining-=Dt;
        SampleMotion(prevX,prevY,grounded);
        if(act.StartsWith("j")){
            int index=actTime+.0001f<start?0:combo!=3?1:actTime+.0001f<start+.08f?1:actTime+.0001f<start+.16f||r.Suit!=1?2:3;
            if(index>claws){if(index==3){Sfx("夜市追抓");Fx("follow",p.x,p.y,dir);}else Swung(combo==3?index+1:combo-1);claws=index;struck.Clear();bossHit=wuConnected;}
            if(index>0&&actTime<start+.08f*(index-1)+(index==3?.05f:.07f))Hit(1.6f*(1+.12f*r.Mod(1,0)),combo==3&&index<3?.5f:1,index==2?.4f:.1f,true);
        }else if(act=="kick"&&actTime>=.119f&&claws++==0){
            Hit(1.5f,0,2.5f*(1+.2f*r.Mod(3,0)),false);
            foreach(var d in devices)if(BoxInReach(d,dir)){
                d.on=true;d.fall=.6f;ContactSound();
                NoteContact(d.x-dir*.35f,d.y+.4f,dir,ImpactKind.Push);
                var ledge=Ground(tiles,d.x,d.y);
                if(ledge!=null&&d.a.tx>d.x)
                    d.slideEnd=Motor.Clamp((ledge.x2+.42f-d.x)/(2*(d.a.tx-d.x)),0,.5f);
            }
        }else if(act=="dash")Hit(.96f,2,1.5f,false,true);
        else if(act=="slam"&&actTime>=.25f&&actTime<.4f)Hit(4,3,1,false,L==4&&b!=null);
        else if(act=="hiss"&&claws++==0)Hit(4,2,4.5f,false,true);
        else if(act=="roll"&&r.Mod(4,2)>0)Hit(.8f,r.Suit==4?1:.5f,0,false,true);
        if(pendingGraze){pendingGraze=false;soundGraze=true;Sfx("擦击");}
        if(remaining<.0001f){
            if(act=="roll"){act="recover";remaining=.10f*(1-.20f*r.Mod(4,2));p.vx=0;}
            else {if(act=="dash")p.vx=0;act="";}
        }
    }
    public bool Cast(int skill){
        int i=skill-1;
        if(skill<1||skill>r.unlocked||skill>4){Tell("尚未获得这枚信物");return false;}
        if(r.cd[i]>0||r.energy<r.Cost(i)){Tell(r.cd[i]>0?"技能冷却中":"能量不足");return false;}
        if(skill==1&&p.airDash&&p.floor==null||skill==2&&p.floor==null||skill==3&&(p.airGlide||p.floor!=null)){
            Tell("当前姿态无法施放");return false;
        }
        r.energy-=r.Cost(i);r.cd[i]=r.Cool(i);
        if(skill==1){Begin("dash",.24f,"探爪冲刺");invul=Max(invul,.24f);slide=4/.24f;p.airDash=p.floor==null;}
        if(skill==2)Begin("slam",.7f,"掌心蓄力");
        if(skill==3){StartContacts();glide=3;p.airGlide=true;Sfx("夜枭滑翔");AwardFlightStart();}
        if(skill==4)Begin("hiss",.3f,"圆头哈气");
        return true;
    }
    void Hit(float reach,float damage,float push,bool claw,bool radial=false){
        if(trialTime>0)return;
        if(claw)AwardYarn(reach);
        float amp=act=="roll"?1:scale;
        if(L==5&&b!=null&&!b.landed&&!won){
            if((damage>0||act=="kick")&&b.HitNova(p.x,p.y,radial?0:dir,reach)){
                BossAwardCrystal();
                NoteContact(b.TargetCX,b.TargetCY+.34f,b.TargetCX<p.x?-1:1,ImpactKind.Crystal,true);
                ContactSound(true,b.Integrity==0||b.Unlocked?"重击":"晶触");
                if(r.power<=0)r.Gain(2);
            }
        }else if(b!=null&&!won&&(damage>0||L==2&&act=="kick")&&!bossHit){
            float hp=b.hp;
            bool second=b.second;
            int targets=b.AudioTargets;
            bossHit=b.Strike(p.x,p.y,radial?0:dir,reach,damage*amp,claw);
            // A combo finisher has two hitboxes. Count the whole swing once.
            if(L==2){
                if(b.hp<hp)wuConnected=true;
                if(bossHit&&act=="kick"&&b.WuPush)Sfx("锁定方向");
                if(!bossHit&&b.WuBlock>.21f&&Since("wuBlock")>.24f){
                    Fx("wuBlock",b.x,b.y+.8f,dir);BlockSound();
                    NoteContact(b.x-dir*.58f,b.y+.8f,dir,ImpactKind.Block);
                }
            }
            if(!bossHit&&L==4&&b.Shielded&&Since("neonBlock")>.25f&&
                Abs(p.x-b.x)<=reach+.68f&&(radial||dir*(b.x-p.x)>=-.68f)&&
                Abs(p.y-b.y)<=(radial?Max(1.15f,reach):1.15f)){
                Fx("neonBlock",b.x,b.y+.9f,dir);BlockSound();
                NoteContact(b.x-dir*.63f,b.y+.9f,dir,ImpactKind.Block);
                if(toast<=0)Tell("护盾挡住了攻击，诱导它跳上通电板",1.25f);
            }
            if(bossHit){
                bool direct=b.hp<hp;
                // The open plate has a per-window damage cap. Strike still
                // consumes this swing there, but nothing was hurt.
                if(!direct&&L==4&&b.AudioAtFloor&&b.window>0&&targets==0)return;
                bool ends=b.won||second!=b.second||b.AudioTargets<targets||direct&&(L==2||b.AudioAtFloor);
                if(direct){
                    BossAwardHit(claw);AwardCombatDamage();
                    // Keep the boss pose clock. Its actual burst belongs at the near edge.
                    Fx("bossHit",b.x,b.y+.74f,dir,0);
                    int side=b.x<p.x?-1:1;
                    NoteContact(b.x-side*Min(.56f,Abs(b.x-p.x)*.48f),b.y+(act=="slam"?.19f:.74f),side,ImpactKind.Strike,ends);
                }else if(L!=4){
                    bool dud=L==2&&b.AudioTargets==targets&&b.WuHasDud;
                    NoteContact(b.contactX,b.contactY,b.contactX<p.x?-1:1,dud?ImpactKind.Metal:ImpactKind.Strike,ends);
                }else NoteHelperContact();
                ContactSound(ends,!direct&&L==2&&b.AudioTargets==targets&&b.WuHasDud?"推中":null);
            }
            return;
        }
        foreach(var f in foes){
            float dx=f.x-p.x,dy=f.y-p.y;
            if(f.Dead||f.charge>0||struck.Contains(f)||Abs(dx)>reach||(!radial&&dx*dir<-.22f)||Abs(dy)>(act=="hiss"?4:act=="slam"?1.8f:1.05f)||!Sight(p.x,p.y+.34f,f.x,f.y+.34f))continue;
            if(act=="hiss"&&dx*dx+dy*dy>16)continue;
            struck.Add(f);
            float shove=push;
            if(f.Shield){
                if(act!="kick"&&act!="hiss"){
                    f.blockedAt=sceneTime;BlockSound();
                    NoteContact(f.x+.36f*f.face,f.y+.43f,dx<0?-1:1,ImpactKind.Block);
                    Tell("举盾中 · 等冲锋结束或按 K 推",1);continue;
                }
                ContactSound();
                shove=1.5f;
            }else if(damage>0){
                f.hp-=damage*amp;f.flash=.12f;f.hurtAt=sceneTime;
                AwardFoeDamage(f,claw);
                f.kickFlight=f.kickFall=false;
                NoteFoeHit(f,dx<0?-1:1);
                ContactSound(f.hp<=0);
                if(claw&&f.data.official&&f.hit++<3&&!powered)r.Gain(1);
                if(f.hp<=0){Defeat(f,"claw",powered);continue;}
            }
            if(act=="kick"&&shove>0)ContactSound();
            if(!claw)f.naturalOpening=false;
            if(shove>0){
                f.kickFall=false;
                f.kickFlight=act=="kick"&&AwardPlay&&b==null&&f.data.official&&!f.Elite&&Ground(tiles,f.x,f.y,.03f,.008f)!=null;
            }
            if(f.Elite)shove=Min(shove,act=="hiss"?.8f:.5f);
            if(act=="kick"||act=="hiss")NoteShove(f,dx<0?-1:1);
            if(act=="slam")f.stun=f.Elite?.35f:1.5f;
            if(!claw&&act!="roll"){f.wind=f.lure=0;f.stun=Max(f.stun,.22f);}
            if(shove>0){f.push=(act=="hiss"&&dx<0?-1:act=="hiss"?1:dir)*shove;f.sy=shove/10;f.fromSuper=powered;f.pushed=true;f.kicked=act=="kick";}
        }
    }
    public void Defeat(Foe f,string source,bool super=false){
        if(f.tagged||r.hp<=0)return;
        AwardFoeDefeat(f,source);
        NoteTerrainDefeat(f,source);
        f.tagged=true;f.defeatedAt=sceneTime;f.hp=0;
        bool environment=source!="claw"&&!f.Elite;
        if(source!="pit")Sfx(f.Elite?"精英败退":environment?"地形击败":"敌人败退");
        if(!f.data.official){if(f.data.tutorial&&f.data.x>20&&source=="claw")f.respawn=1;return;}
        defeatedByType[f.data.type]++;
        kills++;if(environment)terrain++;
        pushed|=source=="pit"&&f.pushed;spiked|=source=="spikes"&&f.data.type==3;
        steam|=source=="steam";press|=source=="press";pulse|=source=="pulse";electric|=source=="electric"||source=="gear";
        int money=f.Elite?9:environment&&r.Suit==3?4:3;
        bool lost=source=="pit"||f.y<bottom-.6f;
        float fx=lost?p.x:f.x,fy=lost?p.y:f.y;
        Fx("coin",fx,fy+.8f);Sfx("鱼干币");
        // Environment effects are drawn at the real impact or ledge, never at the reward anchor.
        r.coins+=money;int before=r.energy;
        if(!super)r.Gain(f.Elite?12:environment?6+18*(1+.25f*r.Mod(3,2)):6);
        Tell((environment?"地形击败":"击败")+"    +"+money+" 鱼干    +"+(r.energy-before)+" 能量",1.3f);
        int seed=r.seed;unchecked{foreach(char c in f.data.id)seed=seed*31+c;}
        var rng=new Random(seed);
        float x=f.x,y=f.y;
        if(Ground(tiles,x,y)==null||Danger(x,y,1)){x=ax;y=ay;}
        if(rng.NextDouble()<(f.Elite?.30:.06))drops.Add(new Drop{x=x,y=y});
        if(gearDrops<2&&rng.NextDouble()<(f.Elite?.4:.08)){
            var s=new Store(r,seed){free=true};int slot=rng.Next(3);s.freeSlot=slot;s.set[slot]=rng.Next(1,6);s.rank[slot]=Store.Quality(rng);
            drops.Add(new Drop{x=x,y=y,slot=slot,shop=s});gearDrops++;
        }
    }
    bool Sight(float x,float y,float tx,float ty){
        float n=Max(Abs(tx-x),Abs(ty-y))/.18f;
        for(int i=1;i<n;i++)if(!Clear(tiles,x+(tx-x)*i/n,y+(ty-y)*i/n,.015f,.02f))return false;
        return true;
    }
}
}
