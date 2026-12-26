using System;
using static System.Math;
namespace Paws {
public sealed partial class Battle {
    // 50 Hz. The fixed tick on which the target stops moving is tick zero.
    public float[] Vents {get;private set;}
    public const int Pressure=15, JetLength=30, Contact=40, FallTime=20, OpeningTime=150;
    public int SteamFrame {get;private set;}
    public int SteamRound=>round;
    public int Blocked {get;private set;}=-1;
    public int Spent {get;private set;}
    public int Valve {get;private set;}=-1;
    public int Age {get;private set;}=-1;
    public int Shots {get;private set;}
    public int Knockdowns {get;private set;}
    public int Dodges {get;private set;}
    public bool OnGround;
    public string Source {get;private set;}="俯冲";
    public string Feedback {get;private set;}="";
    public bool Jet=>Age>=Pressure&&Age<Pressure+JetLength;
    public bool Charging=>Age>=0&&Age<Pressure;
    public bool Feint=>state==State.SteamFeint;
    public bool Tracking=>state==State.SteamAim||Feint;
    public bool Locked=>state==State.SteamLock;
    public bool Diving=>Locked&&SteamFrame>=Contact;
    public bool CanFire=>(Tracking||Locked&&SteamFrame<Contact)&&!fired;
    public bool SweetSpot=>Locked&&SteamFrame<=Contact-Pressure&&!fired;
    public bool HasShot=>fired;
    public bool Feather=>state==State.SteamPrep&&(!firstPass||second)&&SteamFrame>=20&&SteamFrame<80;
    public bool FeatherLive=>Feather&&SteamFrame>=65;
    public float FeatherX {get;private set;}

    // The ring exists only inside SteamPrep. Both rendering and contact use this
    // same clock, so no projectile can persist into aim, a feint or either dive.
    public const int FanTell=22, FanLaunch=48, FanEnd=119;
    const float FanStep=.208f, FanStart=.67f;
    public bool FanWarning=>!won&&state==State.SteamPrep&&SteamFrame>=FanTell&&SteamFrame<FanLaunch;
    public bool FanLive=>!won&&state==State.SteamPrep&&SteamFrame>=FanLaunch&&SteamFrame<FanEnd;
    public int FanCount=>FanLive||FanWarning?(second?30:24):0;
    public float FanX=>home.x;
    public float FanY=>home.y+.84f;
    public float FanRadius=>FanLive?FanStart+FanStep*(SteamFrame-FanLaunch):0;
    public int FanContact {get;private set;}=-1;
    public readonly struct Plume {
        public readonly float dx,dy,edge;
        public Plume(double angle,float x,float y) {
            dx=(float)Sin(angle);dy=-(float)Cos(angle);
            float side=Abs(dx)<.0001f?100:(dx>0?26-x:x)/Abs(dx);
            float vertical=Abs(dy)<.0001f?100:(dy>0?11.25f-y:y)/Abs(dy);
            edge=Min(side,vertical);
        }
    }
    readonly Plume[] ring=new Plume[30];
    public Plume FanRay(int i)=>ring[i];
    void ReadyFan(){
        FanContact=-1;
        int n=second?30:24;
        // In phase one the gap faces straight down. In phase two a quill does.
        for(int i=0;i<n;i++)ring[i]=new Plume((i+(second?0:.5))*2*PI/n,FanX,FanY);
    }
    void CheckFan(){
        if(!FanLive||FanContact>=0)return;
        float u=px-FanX,v=py+Motor.Height*.5f-FanY,r=FanRadius;
        // Sweep the feather's central shaft over this 20ms step. Ignore its trail.
        const float core=.34f;
        for(int i=0;i<FanCount;i++){
            var q=ring[i];
            if(r-FanStep>q.edge)continue;
            float d=Clamp(u*q.dx+v*q.dy,Max(0,r-FanStep-.18f),Min(q.edge,r+.23f));
            float sx=u-d*q.dx,sy=v-d*q.dy;
            if(sx*sx+sy*sy>core*core)continue;
            FanContact=i;
            if(!hurt){hurt=true;Source="羽毛弹幕";}
            return;
        }
    }
    public int NearestVent(float at){
        for(int i=0;i<3;i++)if(Abs(Vents[i]-at)<=1.00001f)return i;
        return -1;
    }
    public bool Available(int v)=>v>=0&&v!=Blocked&&(Spent&(1<<v))==0;
    public bool Aligned(int v)=>v>=0&&Abs(Vents[v]-tx)<=1.00001f;
    public int OverheatFlash {get;private set;}
    int previousValve=-1,noticeTicks,aimLength;
    bool fired,featherHit,impactHit,steamHit,firstPass=true,bluff,wasBluff;
    void SteamState(State s,int ticks){
        Set(s,ticks*.02f);
        SteamFrame=0;
    }
    void ClearJet(){Age=-1;Valve=-1;}
    void SteamPhase(){
        ClearJet();Feedback="";noticeTicks=0;
        Blocked=previousValve;previousValve=-1;Spent=0;round=0;followUp=false;
        fired=false;firstPass=false;
        SteamState(State.Shift,40);
        hint="第二阶段  ·  小心假动作与连续俯冲";
    }
    void SteamRoundStart(){
        if(round>0)Blocked=second?previousValve:-1;
        previousValve=-1;Spent=0;followUp=false;fired=false;round++;featherHit=false;
        firstPass=round==1&&!second;
        ReadyFan();
        SteamState(State.SteamPrep,120);
        hint=firstPass?"移向 A 口，留意紫色羽毛":"选好喷口，留意落羽和弹幕";
    }
    void SteamAimStart(bool again){
        followUp=again;impactHit=fired=false;
        bluff=second&&!again&&(round&1)==1;
        wasBluff=false;aimLength=bluff?30:60;
        SteamState(State.SteamAim,aimLength);
        tx=px;ty=0;
    }
    void SteamFeedback(string message,int ticks=56){Feedback=message;noticeTicks=ticks;}
    void SteamFire(){
        int near=NearestVent(px);
        if(state==State.Open||state==State.Shift||state==State.SteamFall)return;
        if(!OnGround||Abs(py)>.02f){SteamFeedback("先回到地面",28);return;}
        if(near<0){SteamFeedback("靠近喷口，再按 E",28);return;}
        if(!Available(near)){OverheatFlash=28;SteamFeedback("喷口过热，换到亮起的喷口",31);return;}
        if(fired){SteamFeedback("本次已经开阀",22);return;}
        if(!CanFire){SteamFeedback("等准星出现，再准备开阀",26);return;}
        previousValve=Valve=near;Spent|=1<<near;Age=0;steamHit=false;fired=true;Shots++;
        noticeTicks=0;Feedback="";
        cue?.Invoke("pull",Vents[near],0,1,1);
    }
    void SteamDamage(string cause,ref bool flag){
        if(flag)return;
        flag=true;
        if(!hurt){hurt=true;Source=cause;}
    }
    void Rise(float howFar){
        float u=Clamp(howFar,0,1);
        x=Mix(ox,home.x,u*u*(3-2*u));
        y=Mix(oy,home.y,1-(1-u)*(1-u));
    }
    void SteamStep(){
        SteamFrame++;
        t=SteamFrame*.02f;left=Max(0,length-t);
        if(OverheatFlash>0)OverheatFlash--;
        if(noticeTicks>0&&--noticeTicks==0)Feedback="";
        if(Age>=0&&++Age>=Pressure+JetLength)ClearJet();
        if(state==State.SteamPrep){
            Rise(SteamFrame/48f);
            if(SteamFrame==20)FeatherX=px;
            if(FeatherLive&&Abs(px-FeatherX)<=.8f)SteamDamage("落羽",ref featherHit);
            CheckFan();
            hint=FanWarning?(Feather?"离开红色竖带，避开紫色落点":"羽毛即将散射，避开紫色落点"):
                 FanLive?(Feather?"横移躲开落羽，穿过紫羽间隙":"从羽毛间隙穿过，靠近亮起的喷口"):
                 Feather?"落羽贯穿平台，向旁边移动":firstPass?"站到 A 口边缘，把准星引过来":
                 second?"选亮起的喷口，留意假动作":"站到喷口旁，等准星定住";
            if(SteamFrame>=120)SteamAimStart(false);
        }else if(state==State.SteamLift){
            Rise(SteamFrame/42f);
            hint="还有一扑！移向可用喷口";
            if(SteamFrame>=120)SteamAimStart(true);
        }else if(Tracking){
            if(!Feint)tx=px;
            if(SteamFrame>=aimLength){
                if(Feint){
                    wasBluff=true;bluff=false;tx=px;
                    SteamState(State.SteamAim,30);
                }else if(bluff){
                    SteamState(State.SteamFeint,30);
                }else{
                    SteamState(State.SteamLock,50);
                    Feedback="";noticeTicks=0;
                }
            }
        }else if(state==State.SteamFall){
            float q=SteamFrame/(float)FallTime;
            x=Mix(ox,Vents[previousValve],q);
            y=oy*(1-q*q)+2.5f*q*(1-q);
            if(SteamFrame>=FallTime){
                x=Vents[previousValve];y=0;ClearJet();
                cue?.Invoke("land",x,0,1,1);
                SteamState(State.Open,OpeningTime);
                hint="靠近，面向 Meowl 按住 J 连抓";
                countered=false;
            }
        }else if(state==State.Open){
            window=Max(0,OpeningTime-SteamFrame)*.02f;
            if(SteamFrame>=OpeningTime)SteamRoundStart();
        }else if(state==State.Shift){
            Rise(SteamFrame/40f);
            if(SteamFrame>=40)SteamRoundStart();
        }
        if(interact)SteamFire();
        if(Jet&&Abs(px-Vents[Valve])<=.70001f&&py<2)SteamDamage("高温蒸汽",ref steamHit);
        if(Tracking){
            int near=NearestVent(px);
            hint=fired?"已开阀，离开喷口":Feint?"假动作！等实心准星再开阀":
                  !Available(near)||!OnGround||py>.02f?"把空心准星引到亮起的喷口":
                  wasBluff?"继续等，实心准星出现再按 E":"跟踪中，等准星定住再按 E";
        }
        if(!Locked)return;
        float wind=Clamp((SteamFrame-12)/28f,0,1);
        float dive=Clamp((SteamFrame-Contact)/10f,0,1);
        x=Mix(ox,tx,wind*wind*(3-2*wind));
        y=Mix(oy,1.48f,wind*wind)*(1-dive);
        int target=NearestVent(tx);
        hint=fired?"开阀后向外跑，避开蒸汽":SweetSpot&&Available(target)&&target==NearestVent(px)&&OnGround&&py<.02f?"现在按 E 开阀，然后向外跑":"快离开落点！";
        if(SteamFrame==Contact){
            if(Jet&&Aligned(Valve)){
                Knockdowns++;hint="击落！等它落地再出爪";Feedback="";noticeTicks=0;
                cue?.Invoke("bossHit",x,y+.74f,1,1);
                SteamState(State.SteamFall,FallTime);
                return;
            }
            SteamFeedback(fired?(Valve>=0&&!Aligned(Valve)?"把准星引到喷口":Charging?"提前一点开阀":"按早了，等准星定住"):
                target<0?"把准星引到喷口":!Available(target)?"换到亮起的喷口":"实心准星出现时按 E",60);
        }
        if(SteamFrame==50)cue?.Invoke("land",tx,0,1,1);
        if(SteamFrame>=50&&SteamFrame<60&&Abs(px-tx)<=1.2f&&py<1.2f)SteamDamage("俯冲",ref impactHit);
        if(SteamFrame>=60){
            if(!impactHit)Dodges++;
            if(second&&!followUp){followUp=true;SteamState(State.SteamLift,120);hint="准备第二扑，换到可用喷口";}
            else SteamRoundStart();
        }
    }
}
}
