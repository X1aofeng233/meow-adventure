using System;
using System.Linq;
using static System.Math;
using static Paws.Motor;
namespace Paws {
public sealed partial class Game {
    public Device Closest(bool shop=false,bool gate=false){
        Device best=null,guide=null;float min=1.21f;
        foreach(var d in devices){
            if(!d.Usable||d.used||shop&&d.key!="shop"||gate&&d.key!="door")continue;
            float dx=p.x-d.x,dy=p.y-d.y;
            // Let the player talk from the spawn point. A nearby portal, lever
            // or shop always takes priority, particularly TP1 on the last planet.
            if(d.key=="guide"){
                if(dx>=-2.8f&&dx<1.21f&&Abs(dy)<.95f&&Sight(p.x,p.y+.26f,d.x,d.y+.27f))guide=d;
                continue;
            }
            float dist=(float)Sqrt(dx*dx+dy*dy);
            if(dist<min&&Sight(p.x,p.y+.26f,d.x,d.y+.27f)){
                min=dist;best=d;
            }
        }
        return best??guide;
    }
    public bool Danger(float x,float y,float lead){
        foreach(var d in devices)if(d.Period>0&&d.Covers(x,y)&&
            (d.pressBlock!=null ? d.t<d.safe+d.warn&&d.t+lead>=d.safe+d.warn :
             d.phase==2||d.t+lead>=d.safe+d.warn&&d.t<d.safe+d.warn+d.active))return true;
        return false;
    }
    public bool Powered(Device d){
        // Both pipe sets can be visible at the join. The lesson's A pipe uses its own pad.
        if(d==lessonInlet||d==lessonOutlet)return lessonPad!=null&&lessonPad.on;
        if(d.a.requires=="B-pipe-transit")return BPipeCrossed;
        if(d.a.requires=="shard")return HasMap;
        if(L!=3||d.key!="pipe")return true;
        foreach(var pad in MapDevices)if(pad!=lessonPad&&pad.key=="button"&&pad.a.name[2]==d.a.name[2])return pad.on;
        return true;
    }
    public void Use(bool shop=false,bool gate=false){
        if(RidingPipe)return;
        var d=Closest(shop,gate);
        browsing=null;
        if(!gate&&!shop){
            foreach(var item in drops)if(!item.taken&&item.shop!=null&&Near(item.x,item.y,1)&&
                (d==null||Abs(item.x-p.x)<Abs(d.x-p.x))){
                browsing=item;store=item.shop;page=Page.Store;return;
            }
        }
        if(d==null)return;
        var a=d.a;
        if(d.cd>0){Tell("冷却中",.55f);return;}
        switch(d.key){
            case "guide":
                guideLine=0;
                page=Page.Guide;
                GuideVisited();
                Sfx("对话");
                break;
            case "door":
                if(!Ready)Tell(!HasMap?(L==5?"缺少八片，请恢复上一入口":"先找齐地图碎片，再回到这里"):"还差 "+RemainingTotal+" 只正式敌人",3);
                else {Sfx("传送门");TakeGate();}break;
            case "shop":store=stores[a.id];page=Page.Store;break;
            case "pipe":case "portal":
                if(!Powered(d)){
                    Tell(a.requires=="shard"?"先取双塔下层的碎片，再用 C 管":"先在同层按 E 拉铃，让工帽猫踩稳踏钮");
                    return;
                }
                bool tp=d.key=="portal";
                if(!Clear(tiles,a.tx,a.ty)||tp&&(Danger(a.tx,a.ty,.5f)||foes.Any(f=>!f.Dead&&Abs(f.x-a.tx)<.58f&&Abs(f.y-a.ty)<.65f))){
                    Tell("出口有危险，稍后重试");return;
                }
                ActionAwardTransit();
                transit=d;warp=tp?.15f:.85f;act="";p.vine=null;
                foreach(var other in devices)if(other.a.id==a.link||other==d)other.cd=tp?1.5f:.88f;
                if(tp||!BeginPipe(a))Fx(tp?"depart":"enter",p.x,p.y,p.face);
                Sfx(tp?"传送门":"管道");break;
            case "bell":Ring(d);break;
            case "rope":
                var bucket=devices.Find(v=>v.key=="barrel"&&v.a.id==a.link);
                if(bucket==null||bucket.used||bucket.on){Tell("这只桶已落下");return;}
                bucket.on=d.on=d.used=true;bucket.fall=1;Fx("pull",p.x,p.y);Tell("落桶！离开标记区",1);break;
        }
    }
    // Sound reaches both the pull switch and the landing point. Never guide
    // a grounded enemy over a gap, even if the target is visible.
    bool BellPath(Foe f,Device d){
        var a=d.a;
        if(Abs(f.y-a.ty)>.44f||Abs(f.x-a.tx)>Max(9,Abs(d.x-a.tx)+1.21f)
            ||Ground(tiles,f.x,f.y,.03f,.008f)==null||!Sight(f.x,f.y+.32f,a.tx,a.ty+.32f))return false;
        int steps=(int)Ceiling(Abs(a.tx-f.x)/.1f);
        for(int i=1;i<=steps;i++){
            float x=f.x+(a.tx-f.x)*i/steps;
            if(Ground(tiles,x,f.y,.03f)==null||!Clear(tiles,x,f.y,.29f,.72f)||ShopBlocks(f,x))return false;
        }
        return true;
    }
    void RememberBellOrigin(Foe f){
        if(f.hasBellOrigin)return;
        f.bellOriginX=f.x;f.bellOriginY=f.y;f.hasBellOrigin=true;
    }
    bool Listen(Device d){
        bool found=false,changed=false;
        foreach(var f in foes){
            bool same=f.heardBell==d;
            if(d.cd<=0||f.Dead||f.escaping){
                if(same){f.heardBell=null;f.lure=0;}
                continue;
            }
            if(f.Elite||f.data.tutorial||(!same&&f.lureCooldown>0))continue;
            if(same&&f.lure>0){found=true;continue;}
            if(Abs(f.push)>.001f||!BellPath(f,d))continue;
            // A push can interrupt a listener. Resume only the remaining
            // portion of this sound, without renewing the personal cooldown.
            if(!same){RememberBellOrigin(f);f.heardBell=d;f.lureCooldown=BellSeconds+1;}
            f.wind=f.charge=0;f.wait=d.a.tx;f.lure=d.cd;
            changed=found=true;
        }
        if(changed)SpreadAtBucket(d);
        return found;
    }
    void SpreadAtBucket(Device d){
        var a=d.a;
        // Split the crowd only inside a bucket footprint. Keep the trigger, radius and damage identical.
        if(devices.Exists(o=>o.key=="barrel"&&!o.used&&Abs(o.x-a.tx)<.1f&&Abs(o.y-a.ty)<.1f)){
            var group=foes.Where(v=>!v.Dead&&v.lure>0&&v.heardBell==d&&Abs(v.y-a.ty)<.44f).OrderBy(v=>v.x).ToArray();
            for(int n=0;n<group.Length;n++){
                float offset=group.Length<2?0:(n/(group.Length-1f)-.5f)*1.04f;
                var v=group[n];float goal=a.tx+offset;
                if(Ground(tiles,goal,a.ty)!=null&&Clear(tiles,goal,a.ty)){
                    v.wait=goal;
                }
            }
        }
    }
    public const float BellSeconds=5;
    public void Ring(Device d){
        if(d.cd>0)return;
        d.cd=BellSeconds;var a=d.a;Fx("pull",p.x,p.y);Fx("bell",a.bx,a.by);
        bool found=Listen(d);
        bool backup=false;
        foreach(var o in devices){
            if(Abs(o.y-a.ty)>.25f)continue;
            if(o.key=="button"&&Abs(o.x-a.tx)<.08f&&!found){o.on=true;backup=true;Fx("button",o.x,o.y);Sfx("踏钮触发");}
            if((o.key=="press"||o.key=="steam")&&Abs(o.x-a.tx)<3.2f&&!o.on){
                o.t=o.safe-(o.key=="press"?1:0);o.awake=o.on=true;o.iteration++;o.hits.Clear();
            }
        }
        Sfx("铃铛引诱");Tell(found?"铃声结束后目标返回原位":backup?"备用线路已接通":"铃响 5 秒 · 可推入敌人",1.6f);
    }
    void ResolvePressImpact(Device d){
        // Separate the player at the nearest free edge without crossing a wall or a gap.
        int side=p.x<d.x?-1:1;
        float x=d.x+side*(d.w*.5f+Radius+.01f);
        var floor=Ground(tiles,x,d.y);
        if(floor!=null&&Clear(tiles,x,d.y)&&Sight(p.x,p.y+.25f,x,d.y+.25f)){
            p.Place(x,d.y,floor);
        }else if(Clear(tiles,p.x,d.pressBlock.y)){
            p.Place(p.x,d.pressBlock.y,d.pressBlock);
        }
    }
    public void Devices(){
        foreach(var d in devices){
            if(d.used)continue;
            if(d.key=="bell"){
                if(d.cd>0){
                    d.cd-=Dt;
                    if(d.cd<.0001f)d.cd=0;
                    Listen(d);
                }
                continue;
            }
            d.cd-=Dt;
            if(d.Period>0){
                if(Abs(p.x-d.x)<10&&Abs(p.y-d.y)<7)d.awake=true;
                if(!d.awake)continue;
                d.t+=Dt;
                if(d.t>=d.Period){d.t-=d.Period;d.iteration++;d.hits.Clear();}
                float t=d.t-d.safe;
                int lastPhase=d.phase;
                d.phase=t<0?0:t<d.warn?1:t<d.warn+d.active?2:3;
                if(d.pressBlock!=null&&d.phase!=2&&p.floor==d.pressBlock)p.floor=null;
                if(d.phase==2&&lastPhase!=2&&d.key=="press")Fx("impact",d.x,d.y,1,d.w);
                if(d.key=="gear")d.x=d.a.x+(d.iteration%2==0?1:-1)*(Motor.Clamp((t-d.warn)/d.active,0,1)*2-1)*(d.a.travel>0?d.a.travel:3);
                // Damage once on impact, never on contact with a resting head.
                if(d.phase!=2||d.pressBlock!=null&&lastPhase==2)continue;
                if((d.Covers(p.x,p.y)||d.pressBlock!=null&&Abs(p.x-d.x)<d.w*.5f+Radius&&
                    p.y<d.y+d.h&&p.y+Height>d.y)&&d.playerHit!=d.iteration){
                    d.playerHit=d.iteration;
                    if(d.Covers(p.x,p.y))HurtByDevice(d);
                    if(r.hp<=0)return;
                    if(d.pressBlock!=null)ResolvePressImpact(d);
                }
                foreach(var f in foes)if(!f.Dead&&!f.Elite&&f.danger<=0&&d.Covers(f.x,f.y)&&d.hits.Add(f)){
                    f.hp-=f.max*.5f;f.flash=.15f;f.hurtAt=sceneTime;f.danger=.50f;
                    Fx("half",f.x,f.y+1.08f);
                    if(f.hp<=0)Defeat(f,d.key,f.pushed&&f.fromSuper);
                    else if(!f.data.tutorial)Retreat(f);
                }
                continue;
            }
            switch(d.key){
                case "shard":
                    if(!Near(d.x,d.y,.74f)){d.on=false;break;}
                    if(!Powered(d)){
                        if(!d.on)Tell("先经过 B 管，再回来取碎片");
                        d.on=true;break;
                    }
                    bool firstRoof=L==1&&(r.mask&1)==0;
                    d.used=true;r.mask|=1<<(2*L-2);r.Gain(12);
                    if(firstRoof&&AwardPlay)Unlock(6);
                    Tell(L==4?"已取碎片，C 管已接通":"地图碎片  +1");
                    Fx("shard",d.x,d.y);Sfx("九命碎片");break;
                case "mint":if(Near(d.x,d.y,.65f)&&r.hp<9){r.hp++;d.used=true;Fx("heal",d.x,d.y+.4f);Sfx("回复");}break;
                case "button":
                    if(d.on)break;
                    bool held=false;
                    foreach(var f in foes)if(!f.Dead&&!f.Elite&&Abs(f.x-d.x)<.44f&&Abs(f.y-d.y)<.3f&&!f.moving)held=true;
                    d.t=held?d.t+Dt:0;
                    ObservePad(d);
                    if(d.t>=.2999f){d.on=true;Fx("button",d.x,d.y);Tell("踏钮已点亮，管道双向接通");Sfx("踏钮触发");}break;
                case "box":
                    if(!d.on)break;
                    d.fall-=Dt;float u=1-Max(0,d.fall)/.6f;
                    d.x=d.a.x+(d.a.tx-d.a.x)*Min(1,u*2);
                    // Slide to the lip before falling, including the short ledge above the forest shield.
                    float descent=Max(0,(u-d.slideEnd)/(1-d.slideEnd));
                    d.y=d.a.y+(d.a.ty-d.a.y)*descent*descent;
                    if(d.fall<=0){
                        d.used=true;Fx("box",d.x,d.y);foreach(var f in foes)if(!f.Dead&&!f.Elite&&Abs(d.x-f.x)<1&&Abs(d.y-f.y)<.78f)Defeat(f,"box");
                    }break;
                case "barrel":
                    d.inside=0;
                    foreach(var f in foes)if(!f.Dead&&(!f.Elite||L==5)&&d.Covers(f.x,f.y))d.inside++;
                    if(!d.on)break;
                    d.fall-=Dt;d.phase=d.fall>.35f?1:2;
                    if(d.fall>.0001f)break;
                    bool soften=L==5&&d.inside>0&&!foes.Exists(f=>!f.Dead&&!f.Elite&&d.Covers(f.x,f.y));
                    d.used=true;Fx("bucket",d.x,d.y,soften?-1:1,d.w);Sfx("吊桶落下");
                    if(d.Covers(p.x,p.y))HurtFrom("吊桶",0,1);
                    if(r.hp<=0)return;
                    int count=0;string firstId=null;
                    if(L==5)foreach(var f in foes)if(f.Elite&&!f.Dead&&d.Covers(f.x,f.y)){
                        float previousHP=f.hp;
                        f.hp=Max(1,f.hp-f.max*.5f);f.flash=.15f;f.hurtAt=sceneTime;
                        if(d.a.name=="吊桶3"&&f.hp<previousHP)ActionAwardBucket(f);
                        Fx("half",f.x,f.y+1.08f);Tell("精英已削弱，继续攻击！",2);
                    }
                    foreach(var f in foes)if(!f.Dead&&!f.Elite&&d.Covers(f.x,f.y)){
                        bool fresh=!f.tagged&&f.data.official&&!f.data.tutorial;
                        Defeat(f,"bucket");
                        if(fresh&&f.tagged&&(count==0||f.data.id!=firstId)){
                            if(count==0)firstId=f.data.id;
                            count++;
                        }
                    }
                    if(count>=2){pair=true;if(AwardPlay)Unlock(2);Tell("同桶双杀！");}
                    break;
            }
        }
    }
}
}
