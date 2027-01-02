using System;
using System.Collections.Generic;
using System.Linq;
using static System.Math;
using static Paws.Motor;
namespace Paws {
public enum Page { Play, Store, Result, Branch, Confirm, Lost, Gift, Share, Guide }
public sealed partial class Game {
    public readonly Atlas atlas;
    readonly Run adventureRun;
    public Run r=>practiceRun??adventureRun;
    public int L=>r.level;
    public Map map;
    public Battle b;
    public Motor p=new Motor();
    public List<Tile> tiles=new List<Tile>();
    public List<Device> devices=new List<Device>();
    public List<Node> vines=new List<Node>();
    public List<Foe> foes=new List<Foe>();
    public List<Shot> shots=new List<Shot>();
    public List<Drop> drops=new List<Drop>();
    public Store store;
    public Drop browsing;
    public Dictionary<string,Store> stores=new Dictionary<string,Store>();
    public Page page;
    public int guideLine;
    Device introGuide;
    public int kills,terrain,hurts,round,gearDrops,room,version;
    public bool pushed,spiked,steam,press,pair,electric,pulse,token,healed,wormhole,won,landed;
    float useBuffer; bool shopBuffer,gateBuffer;
    public float time,sceneTime,invul,stun,rollCD,pushCD,glide,boost,hitFlash,ax,ay,left,right,bottom,top,toast,warp,ending;
    public string message="",lastCause="";
    public Device transit;
    // Live play gives an accepted passage its own short animation. Replays
    // and headless runs retain their original simulation step boundaries.
    internal bool ShowGateTravel { get; set; }
    internal bool Crossing { get; private set; }
    internal const float GateDuration=.72f;
    internal float GateElapsed { get; private set; }
    void TakeGate(){
        GateElapsed=0;
        if(ShowGateTravel)Crossing=true;
        else Arrive();
    }
    void Arrive(){
        Crossing=false;
        if(b==null)Load(true);
        else page=Page.Result;
    }
    // Visual events are never read by collision, save, reward or RNG code.
    public struct Cue {
        public string id;
        public float at,x,y,size;
        public int dir,room;
    }
    public readonly List<Cue> cues=new List<Cue>(64);
    public float visualTime;
    public int vineMotion;
    public void Fx(string id,float x,float y,int dir=1,float size=1){
        if(cues.Count>=96)cues.RemoveAt(0);
        cues.Add(new Cue{id=id,x=x,y=y,at=visualTime,dir=dir,size=size,room=room});
    }
    public float Since(string id){
        for(int i=cues.Count-1;i>=0;i--)if(cues[i].id==id&&cues[i].room==room)return visualTime-cues[i].at;
        return 100;
    }
    public Action<string> sound;
    public Action save,retire;
    // Enemy types follow Node.type: melee, ranged, hybrid, shield, elite.
    // The elite's attack type can vary independently of its gate credit.
    static readonly int[,] GateTargets={
        {3,2,1,1,1},
        {2,4,3,2,1},
        {6,5,2,2,1},
        {6,4,4,3,1},
        {7,7,7,2,1}
    };
    readonly int[] defeatedByType=new int[5];
    public int Quota(int type)=>GateTargets[L-1,type];
    public int Defeated(int type)=>defeatedByType[type];
    public int Remaining(int type)=>Max(0,Quota(type)-Defeated(type));
    public int Need {get{
        int total=0;
        for(int type=0;type<defeatedByType.Length;type++)total+=Quota(type);
        return total;
    }}
    public int RemainingTotal {get{
        int left=0;
        for(int type=0;type<defeatedByType.Length;type++)left+=Remaining(type);
        return left;
    }}
    public int Credited=>Need-RemainingTotal;
    public bool HuntComplete=>RemainingTotal==0;
    public bool HasMap=>L==5?(r.mask&255)==255:(r.mask&(1<<(L*2-2)))!=0;
    // The checkpoint starts a fresh exploration. A fall within the room keeps this seal open.
    public bool BPipeCrossed {get;private set;}
    public bool Ready=>HasMap&&HuntComplete;
    public int Stars=>1+(terrain>=new[]{0,2,2,3,4,5}[L]?1:0)+(hurts<=2?1:0);
    static readonly int[,] Health={{3,3,3,3,6},{3,3,4,4,7},{4,3,4,4,8},{4,4,5,5,9},{5,4,6,5,10}};
    public void Tell(string s,float duration=2){message=s;toast=duration;}
    public void Sfx(string s){sound?.Invoke(s);}
    public Game(Atlas a,Run run){atlas=a;adventureRun=run;Load(false);}
    public void Layout(){
        tiles.Clear(); room=b?.room??0;landed=b!=null&&b.landed;
        foreach(var t in map.tiles)if(t.room==room&&!(L==5&&landed&&t.one))tiles.Add(t);
        left=tiles.Min(t=>t.x);right=tiles.Max(t=>t.x2);top=tiles.Max(t=>t.y);bottom=tiles.Min(t=>t.y);
        version++;
    }
    public void Load(bool boss){
        ClearLesson();
        Introducing=boss&&ShowGateTravel;IntroTime=0;
        Crossing=false;GateElapsed=0;
        page=Page.Play;visualTime=0;vineMotion=0;cues.Clear();
        if(!boss){
            time=kills=terrain=hurts=gearDrops=0;
            Array.Clear(defeatedByType,0,defeatedByType.Length);
            BPipeCrossed=false;
            pushed=spiked=steam=press=pair=electric=pulse=token=healed=wormhole=false;
            stores.Clear();
        }
        map=atlas.maps[(L-1)*2+(boss?1:0)];b=boss?new Battle(L,map):null;
        if(b!=null){b.cue=Fx;b.sound=Sfx;b.encounterSeed=r.seed;b.helperDefeated=()=>Sfx("敌人败退");}
        won=tried=showTrialTarget=false;trialFloor=null;CoreTicks=0;trialTime=DropAge=0;Layout();
        shots.Clear();foes.Clear();devices.Clear();vines.Clear();drops.Clear();
        Array.Clear(crews,0,crews.Length);
        p=new Motor();transitionReset();
        foreach(var a in map.actors){
            if(a.name=="起点"){ax=a.x;ay=a.y;p.Place(ax,ay,Ground(tiles,ax,ay));}
            if(boss){if(L==2&&a.name=="藤蔓")vines.Add(a);continue;}
            if(a.kind=="敌人"){
                if(a.official||a.tutorial)foes.Add(new Foe{data=a,x=a.x,y=a.y,hp=a.tutorial?3:Health[L-1,a.type],max=a.tutorial?3:Health[L-1,a.type]});
            }else{
                var d=new Device(a);
                if(d.key=="press"){
                    d.h=Device.PressHeight;
                    d.pressBlock=new Tile{id=a.id,x=d.x-d.w*.5f,x2=d.x+d.w*.5f,y=d.y+d.h,h=d.h,noDrop=true};
                }
                devices.Add(d);
                if(d.key=="vine")vines.Add(a);
                if(d.key=="shop")stores[a.id]=new Store(r,r.seed+L*73+(a.stop=="mid"?1:2));
            }
        }
        BindPipes();
        introGuide=boss?null:devices.Find(d=>d.key=="guide");
        ResetActionAwards();
        ResetBossAwards();
        ResetRouteAwards();
    }
    public void ClearShopInput(){
        useBuffer=nextClaw=wuPushBuffer=p.buffer=0;
        shopBuffer=gateBuffer=false;
    }
    void transitionReset(){
        useBuffer=0;invul=1;act="";combo=0;stun=warp=ending=actTime=glide=rollCD=pushCD=boost=sceneTime=toast=attackGap=0;
        transit=null;store=null;browsing=null;nextClaw=0;lastCause="";hitFlash=0;
        hurtStamp=breakStamp=-10;damageGuard=false;
        ShakeAt=-10;StartContacts();
    }
    // The hit direction belongs to the accepted damage event, never to the
    // player's facing. Protected contacts cannot replace it or restart the HUD.
    float hurtStamp=-10,breakStamp=-10;
    int hurtVersion,breakVersion;
    bool damageGuard;
    internal float HurtAge=>version==hurtVersion?visualTime-hurtStamp:10;
    internal float BreakAge=>version==breakVersion?visualTime-breakStamp:10;
    internal float HurtX,HurtY,BreakX,BreakY;
    internal int LostHeart,BreakSide;
    internal int HurtSide=>Abs(HurtX)<.17f?0:Sign(HurtX);
    internal bool HurtGuard=>damageGuard&&version==hurtVersion&&invul>0&&r.hp>0;
    internal bool HurtPit;
    void HurtByDevice(Device d){
        switch(d.key){
            case "press": HurtFrom(d.a.name,0,1);break;
            case "electric":case "steam":case "spikes": HurtFrom(d.a.name,0,-1);break;
            case "laser": HurtFrom(d.a.name,0,d.y+d.h*.5f-p.y-.3f);break;
            case "gear": HurtFrom(d.a.name,d.x-p.x,d.y+d.h*.5f-p.y-.3f);break;
            default: HurtFrom(d.a.name,d.x-p.x,d.y-p.y);break;
        }
    }
    public void Hurt(string cause,bool pit=false)=>HurtFrom(cause,0,0,pit);
    void HurtFrom(string cause,float dx,float dy,bool pit=false){
        if(r.hp<=0||won||(!pit&&(invul>0||transit!=null)))return;
        r.hp--;hurts++;lastCause=cause;invul=1;stun=.16f;act="";glide=0;hitFlash=.16f;
        ActionAwardHurt();
        BossAwardHurt();
        hurtVersion=version;hurtStamp=visualTime;LostHeart=r.hp;damageGuard=true;HurtPit=pit;
        float len=(float)Sqrt(dx*dx+dy*dy);
        HurtX=len>.025f?dx/len:0;HurtY=len>.025f?dy/len:0;
        p.vine=null;p.vx=-p.face*4;Sfx(pit?"坠崖":"受击");Fx(pit?"pit":"hurt",p.x,p.y,p.face);Tell("−1  "+cause,1.15f);
        if(r.hp<=0){page=Page.Lost;retire?.Invoke();return;}
        if(pit){p.Place(ax,ay,Ground(tiles,ax,ay));Fx("return",ax,ay,p.face);}
    }
    // Keep input timing on the fixed simulation clock, independent of the visual cue queue.
    public const int CoreOpenTicks=40;
    public int CoreTicks {get;private set;}
    public bool CoreReady=>L==5&&won&&CoreTicks>=CoreOpenTicks;
    public bool CanWakeCore=>CoreReady&&page==Page.Play&&ending<=0&&r.hp>0&&HasMap&&Near(RewardX,0);
    public bool tried;
    public float trialTime;
    float savedPower,savedInvul,trialSafeX;
    int savedEnergy;
    float[] savedCd;
    Tile trialFloor;
    public bool showTrialTarget;
    public float trialX,trialY;
    public int trialFace;

    // Keep a location for falls, never a reference to the live motor.
    bool FindTrialFloor(){
        trialFloor=null;
        float best=float.PositiveInfinity;
        foreach(var t in tiles){
            if(t.x2-t.x<2*Radius||t.y>p.y+.04f)continue;
            float x=Motor.Clamp(p.x,t.x+Radius,t.x2-Radius);
            float distance=Abs(x-p.x)+Abs(t.y-p.y);
            if(distance>=best||!Clear(tiles,x,t.y))continue;
            trialFloor=t;trialSafeX=x;best=distance;
        }
        return trialFloor!=null;
    }
    void PlaceTrialTarget(){
        showTrialTarget=false;
        // Prefer the facing side. Only use a ledge with space for the full sprite.
        for(int side=0;side<2;side++){
            int face=side==0?p.face:-p.face;
            if(side==1&&L==1)break;
            for(int n=0;n<8;n++){
                float x=p.x+face*(1.7f-.15f*n);
                foreach(var t in tiles){
                    if(x<t.x+.32f||x>t.x2-.32f||Abs(t.y-p.y)>(L==2?1.75f:1f))continue;
                    if(!Clear(tiles,x,t.y,.32f,.9f)||!Sight(p.x,p.y+.34f,x,t.y+.34f))continue;
                    trialX=x;trialY=t.y;trialFace=-face;showTrialTarget=true;return;
                }
            }
        }
    }
    void StartTrial(){
        if(act!=""||stun>0||glide>0||p.vine!=null||r.unlocked<L||
            L==1&&p.airDash&&p.floor==null||L==3&&p.airGlide&&p.floor==null){
            Tell("当前姿态无法施放");return;
        }
        if(L==2&&(p.floor==null||!tiles.Contains(p.floor))){
            Tell("请落地后再试招");return;
        }
        if(!FindTrialFloor()){Tell("当前姿态无法施放");return;}
        PlaceTrialTarget();
        nextClaw=wuPushBuffer=useBuffer=p.buffer=0;
        if(L==3&&p.floor!=null){
            Player(new Keys{jump=true});
            if(!p.Jumped||p.floor!=null||p.vy<=0){showTrialTarget=false;Tell("上方空间不足");return;}
        }
        savedEnergy=r.energy;savedCd=r.cd;savedPower=r.power;savedInvul=invul;
        r.cd=new float[4];r.energy=100;r.power=0;
        if(!Cast(L)){
            RestoreTrialStats();showTrialTarget=false;return;
        }
        tried=true;trialTime=L==3?3:.95f;
    }
    void RestoreTrialStats(){
        r.energy=savedEnergy;r.cd=savedCd;r.power=savedPower;invul=savedInvul;savedCd=null;
    }
    bool InvalidPosition()=>float.IsNaN(p.x)||float.IsNaN(p.y)||float.IsInfinity(p.x)||float.IsInfinity(p.y);
    bool OutsideRoom()=>p.y<bottom-2.7f||p.x<left-1||p.x>right+1;
    void RecoverAfterWin(){
        if(tried&&trialFloor!=null&&tiles.Contains(trialFloor)&&Clear(tiles,trialSafeX,trialFloor.y))
            p.Place(trialSafeX,trialFloor.y,trialFloor);
        else p.Place(RewardX,0,Ground(tiles,RewardX,0));
    }
    void Practice(Keys k){
        trialTime-=Dt;
        if(!InvalidPosition()&&!OutsideRoom()){
            Player(new Keys{dx=k.dx,dy=k.dy,skill=L==3&&k.skill==3?3:0});
            if(L==3)p.x=Motor.Clamp(p.x,left+.38f,right-.38f);
        }
        bool lost=InvalidPosition()||OutsideRoom()||p.y<bottom-2||!Clear(tiles,p.x,p.y);
        if(!lost&&!k.use&&trialTime>.0001f)return;
        if(lost)RecoverAfterWin();
        if(act=="dash"||glide>0)p.vx=0;
        if(glide>0)p.vy=0;
        trialTime=actTime=remaining=glide=nextClaw=comboTimer=slide=useBuffer=0;
        act="";struck.Clear();combo=claws=0;showTrialTarget=false;
        RestoreTrialStats();
        Tell("试招结束，已恢复状态");
    }
    public void Tick(Keys k){
        if(page!=Page.Play||r.hp<=0||Introducing)return;
        bool pipeTick=RidingPipe;
        if(pipeTick){
            k=default;
            if(AdvancePipe())return;
        }
        // Keep the old room for the entry frames. Do not advance the run
        // clock, enemies, cooldowns or the next encounter during the cut.
        if(Crossing){
            GateElapsed+=Dt;
            if(GateElapsed>=GateDuration-.0001f)Arrive();
            return;
        }
        // Initial approach only. Leaving or initiating combat ends protection
        // for this visit, so retreating here cannot reset enemy awareness.
        if(introGuide!=null&&(p.x>introGuide.x+1.21f||Abs(p.y-introGuide.y)>1||
            k.claw||k.push||k.skill!=0||k.super))introGuide=null;
        visualTime+=Dt;
        if(L==5&&won&&CoreTicks<CoreOpenTicks){CoreTicks++;k.use=false;}
        if(won)AdvanceShard();
        while(cues.Count>0&&visualTime-cues[0].at>2.4f)cues.RemoveAt(0);
        float oldWindow=b==null?0:b.window;
        int energyBefore=r.energy;
        bool readyBefore=b==null&&Ready;
        if(trialTime>0){Practice(k);return;}
        if(won&&token&&!wormhole&&!tried&&L<=4&&k.skill==L){StartTrial();return;}
        if(ending>0){ending-=Dt;if(ending<=0)Finish(true);return;}
        time+=Dt;r.total+=Dt;sceneTime+=Dt;
        toast-=Dt;invul-=Dt;stun-=Dt;rollCD-=Dt;pushCD-=Dt;hitFlash-=Dt;boost-=Dt;attackGap-=Dt;
        if(invul<=0)damageGuard=false;
        for(int i=0;i<4;i++)r.cd[i]=Max(0,r.cd[i]-Dt);
        if(r.power>0){r.power=Max(0,r.power-Dt);if(r.power<=0)r.energy=0;}
        if((k.use||k.shop||k.gate)&&b==null&&transit==null){useBuffer=.18f;shopBuffer=k.shop;gateBuffer=k.gate;} else useBuffer-=Dt;
        if(stun>0)k=default;
        else if(useBuffer>0&&b==null){k.use=true;k.shop=shopBuffer;k.gate=gateBuffer;useBuffer=0;}
        if(L==3&&k.use&&b!=null&&!won)b.CaptureVentPress(p);
        if(transit!=null){
            warp-=Dt;
            if(warp<=0){
                var a=transit.a;
                if(Clear(tiles,a.tx,a.ty)&&Ground(tiles,a.tx,a.ty,.22f,.14f)!=null){
                    p.Place(a.tx,a.ty,Ground(tiles,a.tx,a.ty));invul=transit.key=="portal"?.3f:.25f;version++;
                    if(transit.key=="portal")CrossedAwardGate(transit);
                    if(!pipeTick)Fx(transit.key=="portal"?"arrive":"exit",p.x,p.y,p.face);
                    if(L==3&&transit.key=="pipe"&&a.name=="管道B"&&!BPipeCrossed){
                        BPipeCrossed=true;
                        Tell("B 管已通过，碎片已解锁");
                    }
                }else Tell("出口被挡，已退回入口");
                transit=null;
            }
        }else if(b==null||!b.transit)Player(k);
        if(L==3&&HasLesson&&WorksComplete)CheckWorksReturn();
        if(b!=null&&L==5){
            p.x=Max(left+.71f,Min(right-.71f,p.x));
            if(p.y>bottom+8.15f){p.y=bottom+8.15f;p.vy=Min(0,p.vy);}
        }
        if(b!=null&&L==3){
            // Closed factory walls keep knockback in the playable area.
            float minX=left+.38f, maxX=right-.38f;
            if(p.x<minX){p.x=minX;p.vx=Max(0,p.vx);}
            if(p.x>maxX){p.x=maxX;p.vx=Min(0,p.vx);}
        }
        if(OutsideRoom()||InvalidPosition()){
            if(won)RecoverAfterWin();
            else Hurt("坠落",true);
        }
        if(r.hp<=0)return;
        if(b!=null){
            if(!won){
                int oldRoom=room;
                b.OnGround=p.floor!=null;
                if(L==4)b.NeonFatal=r.hp<=1&&invul<=0;
                int cracks=b.WuBreaks+b.Breaks;
                BeforeBossAwards();
                b.Tick(Dt,p.x,p.y,k.use);if(b.window>0&&oldWindow<=0)Sfx("破绽开放");
                // Guard kills, ordinary recoveries and missed landings also
                // open windows. Only a confirmed shield break sheds fragments.
                if(b.WuBreaks+b.Breaks>cracks){
                    breakStamp=visualTime;breakVersion=version;
                    BreakX=b.x;BreakY=b.y;BreakSide=Sign(b.x-p.x);
                }
                if(room!=b.room||landed!=b.landed)Layout();
                if(L==5&&oldRoom!=room){
                    Crew();
                    if(room==0){
                        int healedBy=Min(9-r.hp,b.Crystals[oldRoom-1]==0?2:1);
                        r.hp+=healedBy;
                        Tell((b.Crystals[oldRoom-1]==0?Battle.Sectors[oldRoom-1]+"水晶已碎":"强制返航  ·  水晶剩余 3 / 6  ·  原门已开启")+(healedBy>0?"    +"+healedBy+" 生命":""),1.75f);
                    }else toast=0;
                }
                if(b.warp){
                    ActionAwardTransit();
                    if(L==5){nextClaw=comboTimer=stun=0;combo=0;}
                    if(L==5&&oldRoom==2&&room==2&&pipes.Count>0){
                        var path=pipes[0];
                        bool toLeft=Abs(b.warpX-path.left.x)<.01f&&Abs(b.warpY-path.left.y)<.01f;
                        var entry=toLeft?path.right:path.left;
                        if(BeginPipe(entry)){
                            act="";glide=0;Sfx("管道");
                            return;
                        }
                    }
                    p.Place(b.warpX,b.warpY,Ground(tiles,b.warpX,b.warpY));ax=p.x;ay=p.y;
                    invul=Max(invul,b.protection);act="";glide=0;
                    bool pipe=oldRoom==room&&!(L==5&&room==0);
                    Sfx(pipe?"管道":"传送门");Fx(pipe?"exit":"arrive",p.x,p.y,p.face);version++;
                }
                if(b.hurt)HurtFrom(L==3||L==4||L==5&&!landed?b.Source:"首领攻击",b.HarmX,b.HarmY);
                if(L==5&&room>0&&!b.warp&&r.hp>0){
                    Enemies();
                    if(r.hp>0&&devices.Count>0)Devices();
                }
                AfterBossAwards();
                if(r.hp<=0)return;
                if(b.energy>0)r.Gain(b.energy);
                if(energyBefore<100&&r.energy>=100)Fx("full",p.x,p.y);
                if(b.won){
                    Fx("peace",b.x,b.y,p.x<b.x?-1:1);won=true;Layout();act="";glide=0;
                    if(L<=2)r.coins+=L==1?20:24;
                    if(L<=4)ReleaseShard();
                    else {toast=0;Sfx("九命碎片");}
                    Sfx("首领败退");
                }
            }else Reward(k.use);
            return;
        }
        if(transit==null&&(k.use||k.shop||k.gate)&&glide<=0){
            Use(k.shop,k.gate);if(page!=Page.Play||b!=null||Crossing)return;
        }
        Enemies();if(r.hp<=0)return;
        Devices();
        if(energyBefore<100&&r.energy>=100)Fx("full",p.x,p.y);
        if(!readyBefore&&Ready)Fx("gate",p.x,p.y);
        if(r.hp<=0||transit!=null)return;
        if(p.floor!=null&&tiles.Contains(p.floor)&&p.floor.x2-p.floor.x>2.3f&&
            p.x>p.floor.x+1&&p.x<p.floor.x2-1&&Abs(p.y-p.floor.y)<.001f&&
            Clear(tiles,p.x,p.y)&&SafeCheckpoint(p.x,p.y)){
            ax=p.x;ay=p.y;
        }
        foreach(var d in drops) if(!d.taken&&d.shop==null&&Near(d.x,d.y,.78f)&&r.hp<9){r.hp++;d.taken=true;Sfx("回复");Fx("heal",d.x,d.y+.4f);}
    }
    bool SafeCheckpoint(float x,float y){
        // A moving gear may be at the other end of its track when we save.
        foreach(var d in devices){
            if(d.Period<=0||d.used)continue;
            if(d.Covers(x,y))return false;
            if(d.key=="gear"&&y<d.y+d.h&&y+.5f>d.y&&
                Abs(x-d.a.x)<d.HitHalfWidth+(d.a.travel>0?d.a.travel:3))return false;
        }
        return true;
    }
    Node Prize(string name)=>map.actors.FirstOrDefault(a=>a.name==name);
    public float RewardX=>L==2?5.5f:L==3?(Prize("出口")?.x??24.6f):0;
    public float HealX=>Prize("回复大束")?.x??RewardX-2;
    public float HealY=>Prize("回复大束")?.y??0;
    Node Relic=>L==5?null:Prize(L==3?"夜枭羽毛":L==4?"圆头猫信物":"同频信物");
    public float TokenX=>Relic?.x??RewardX+2;
    public float TokenY=>Relic?.y??0;
    public float ExitX=>wormhole?(Prize("虫洞")?.x??9.15f):RewardX;
    public bool Near(float x,float y,float range=1.25f)=>Abs(x-p.x)<=range&&Abs(y-p.y)<1.05f;
    public void Reward(bool key){
        if(r.hp<=0||!won||page!=Page.Play||trialTime>0||!ShowingRewards)return;
        CheckShard();
        float x=RewardX;
        if(!healed&&Near(HealX,HealY,.82f)){r.hp=9;healed=true;Fx("heal",HealX,HealY+.45f);Sfx("回复");Tell("猫薄荷 · 生命回满");}
        if(L==5){
            if(key&&CanWakeCore){ending=2;Sfx("同频呼噜");}
            return;
        }
        if(!token&&Near(TokenX,TokenY,.82f)){
            token=true;Fx("token",TokenX,TokenY);Sfx("信物授予");
            r.unlocked=L;
            if(r.power<=0)r.energy=Max(r.energy,new[]{20,30,25,35}[L-1]);
            Tell("获得信物  ·  已解锁按键 "+L);
            return;
        }
        if(!key||!token||NeedShard)return;
        if(wormhole&&Near(ExitX,0)){TakeGate();return;}
        if(!Near(x,0)||wormhole)return;
        if(r.Count==L*2){
            if(L==4)page=Page.Branch;
            else TakeGate();
        }
    }
    void Record(){
        r.stars[L-1]=Stars;
        if(hurts==0&&!IsPractice){ReportBest(3,1<<(L-1));Unlock(3);}
    }
    public void Next(){
        if(page!=Page.Result||!won||!token||L>=5||r.Count!=2*L||r.hp<=0)return;
        Record();r.coins+=2*(Stars-1);r.level++;Load(false);save?.Invoke();
    }
    public void Finish(bool share){
        if(r.hp<=0||!won||r.Count!=8)return;
        if(share&&CoreReady&&HasMap&&page==Page.Play){r.mask|=256;page=Page.Share;Unlock(5);}
        else if(!share&&L==4&&token&&page==Page.Confirm){r.mask=0;page=Page.Gift;Unlock(4);}
        else return;
        Record();retire?.Invoke();
    }
}
}
