using System;
using System.Collections.Generic;
using UnityEngine;

namespace Paws {
// Only the permanent book survives an entry reload. No run or encounter
// snapshot is serialized into the achievement keys.
internal interface IAwardPreferences {
    int Get(string key);
    void Put(string key,int value);
    void Save();
}
internal sealed class AwardPreferences:IAwardPreferences {
    public int Get(string key)=>PlayerPrefs.GetInt(key,0);
    public void Put(string key,int value)=>PlayerPrefs.SetInt(key,value);
    public void Save()=>PlayerPrefs.Save();
}

internal sealed class AwardBook {
    const string Prefix="FivePaws.A1.";
    static readonly string[] Legacy={"夜市初遇","两猫一桶","毫发无伤","交托","共享"};
    readonly int[] best=new int[25];
    int earned,known;
    IAwardPreferences disk;
    internal Action<int> granted;
    static int Flag(int id)=>1<<(id-1);
    internal bool Has(int id)=>(earned&Flag(id))!=0;
    internal bool Known(int id)=>id==1||id==3||id==7||id==16||id==17||Has(id)||(known&Flag(id))!=0;
    internal int Progress(int id)=>id==7?Math.Min(3,CountBits(best[7])):best[id];
    static int CountBits(int bits){
        int n=0;
        for(int x=bits&31;x!=0;x&=x-1)n++;
        return n;
    }
    internal static bool Dressed(Run run){
        if(run.Suit<1||run.Suit>5)return false;
        foreach(int q in run.quality)if(q<0||q>3)return false;
        return true;
    }
    internal void Restore(IAwardPreferences storage,Run entry){
        disk=storage;
        earned=disk.Get(Prefix+"unlocked")&0xffffff;
        known=disk.Get(Prefix+"seen")&0xffffff;
        for(int i=1;i<best.Length;i++)best[i]=Math.Max(0,disk.Get(Prefix+"best."+i));
        int old=earned,seen=known;
        // Repeatable union also covers an older client restoring a legacy key.
        for(int i=0;i<Legacy.Length;i++)
            if(disk.Get("award-"+Legacy[i])==1)earned|=Flag(i+1);
        if(entry!=null&&entry.Valid){
            earned|=Flag(1);
            if(entry.level>=2&&(entry.mask&1)!=0)earned|=Flag(6);
            if(Dressed(entry))earned|=Flag(17);
            known|=RouteHints(entry.level);
        }
        if(Has(4)||Has(5))earned|=Flag(1)|Flag(6);
        if(Has(1))known|=RouteHints(1);
        if(Has(4)||Has(5))known|=RouteHints(Has(5)?5:4);
        bool migrate=disk.Get(Prefix+"migrated")!=1;
        if(migrate||old!=earned||seen!=known){
            disk.Put(Prefix+"unlocked",earned);
            disk.Put(Prefix+"seen",known);
            disk.Save();
            if(migrate){disk.Put(Prefix+"migrated",1);disk.Save();}
        }
    }
    void Store(string field,int value){
        if(disk==null)return;
        disk.Put(Prefix+field,value);
        disk.Save();
    }
    internal void Grant(int id){
        if(Has(id))return;
        earned|=Flag(id);
        Store("unlocked",earned);
        granted?.Invoke(id);
    }
    static int RouteHints(int level){
        int bits=Flag(1)|Flag(3)|Flag(6)|Flag(7)|Flag(10)|Flag(11)|Flag(14)|Flag(16)|Flag(17);
        if(level>=2)bits|=Flag(8);
        if(level>=3)bits|=Flag(9);
        if(level>=4)bits|=Flag(2)|Flag(13)|Flag(15);
        if(level>=5)bits|=Flag(12);
        return bits;
    }
    void See(int bits){
        if((known&bits)==bits)return;
        known|=bits;
        Store("seen",known);
    }
    internal void Visit(int level)=>See(RouteHints(level));
    internal void Reveal(int id)=>See(Flag(id));
    internal void Record(int id,int value){
        int was=best[id];
        // For the two plates only compare a single fight's best result.
        // Unrelated attempts on opposite sides must never complete the pair.
        int next=id==3||id==7||id==22?was|value:
            id==21?(CountBits(value)>CountBits(was)?value:was):Math.Max(was,value);
        if(next==was)return;
        best[id]=next;
        Store("best."+id,next);
    }
}

public sealed partial class Game {
    AwardBook awards;
    internal bool AwardPlay=>!IsPractice&&trialTime<=0&&!won&&r.hp>0;
    internal void AttachAwards(AwardBook book,bool fresh=false){
        awards=book;
        awards.Visit(L);
        if(fresh&&L==1&&b==null)Unlock(1);
    }
    internal void Unlock(int id)=>awards?.Grant(id);
    internal void Reveal(int id)=>awards?.Reveal(id);
    internal void ReportBest(int id,int value)=>awards?.Record(id,value);

    void GuideVisited(){
        if(awards==null||b!=null||won||r.hp<=0)return;
        ReportBest(7,1<<(L-1));
        if(awards.Progress(7)==3)Unlock(7);
    }
    internal bool Purchase(int item,int target){
        int before=r.coins;
        if(store==null||!store.Buy(item,target))return false;
        if(item>=3&&AwardPlay){
            if(!store.free&&r.coins<before)Unlock(16);
            if(AwardBook.Dressed(r))Unlock(17);
        }
        return true;
    }

    // Intersect qualifying listeners across all 15 held ticks of this pad.
    // The existing fallback and the actual pad timer remain independent.
    readonly Dictionary<Device,HashSet<Foe>> padListeners=new Dictionary<Device,HashSet<Foe>>();
    bool StandingListener(Device pad,Foe f){
        var bell=f.heardBell;
        return !f.Dead&&!f.Elite&&f.data.official&&!f.data.tutorial&&!f.moving&&
            Math.Abs(f.x-pad.x)<.44f&&Math.Abs(f.y-pad.y)<.3f&&
            bell!=null&&f.lure>0&&bell.cd>0&&
            (pad.a.name=="踏钮A"&&bell.a.name=="铃铛1"||pad.a.name=="踏钮B"&&bell.a.name=="铃铛4")&&
            Math.Abs(bell.a.tx-pad.x)<.08f&&Math.Abs(bell.a.ty-pad.y)<.08f&&
            Motor.Ground(tiles,f.x,f.y)!=null;
    }
    void ObservePad(Device pad){
        if(awards==null||L!=3||!AwardPlay||b!=null||pad.t<=0||awards.Has(9))return;
        if(!padListeners.TryGetValue(pad,out var group))padListeners[pad]=group=new HashSet<Foe>();
        if(pad.t<=Motor.Dt){
            group.Clear();
            foreach(var f in foes)if(StandingListener(pad,f))group.Add(f);
        }else if(group.Count>0)group.RemoveWhere(f=>!StandingListener(pad,f));
        if(pad.t>=.2999f&&group.Count>0)Unlock(9);
    }

    Device viewedFrom,viewedTo;
    bool crossedViewedPair;
    void ResetRouteAwards(){
        viewedFrom=viewedTo=null;
        crossedViewedPair=false;
        padListeners.Clear();
        if(b==null)awards?.Visit(L);
    }
    internal void ObservedGate(Device from,Device to){
        if(L!=5||!AwardPlay||b!=null||from==null||to==null||from==to||
            LessonGate(from)||LessonGate(to)||from.key!="portal"||to.key!="portal"||
            from.a.link!=to.a.id||to.a.link!=from.a.id)return;
        if(crossedViewedPair&&from==viewedTo&&to==viewedFrom)Unlock(24);
        viewedFrom=from;viewedTo=to;crossedViewedPair=false;
    }
    void CrossedAwardGate(Device from){
        if(from==viewedFrom&&AwardPlay&&viewedTo!=null&&from.a.link==viewedTo.a.id)
            crossedViewedPair=true;
        else {viewedFrom=viewedTo=null;crossedViewedPair=false;}
    }
}

public sealed partial class Adventure {
    AwardBook awardBook=new AwardBook();
    bool AwardEarned(int id)=>awardBook.Has(id);
    bool AwardKnown(int id)=>awardBook.Known(id);
    int AwardProgress(int id)=>awardBook.Progress(id);
    int awardPending,awardQueueCount,showAward,showExtra;
    float awardAge;
    void QueueAward(int id){
        if(awardPending==0)awardPending=id;
        awardQueueCount++;
    }
    void DrawEarned(){
        if((showAward==0&&awardPending==0)||mode!="game"||ComicActive)return;
        if(g.page==Page.Play){
            if(scopeSource!=null||g.Introducing||g.Crossing||g.RidingPipe||g.transit!=null||
                g.ending>0||g.trialTime>0||g.stun>0||g.act!=""||g.b!=null&&!g.won&&g.b.window>0||
                g.Danger(g.p.x,g.p.y,.25f))return;
        }else if(g.page!=Page.Gift&&g.page!=Page.Share)return;
        if(showAward==0){
            showAward=awardPending;showExtra=awardQueueCount-1;
            awardPending=awardQueueCount=0;awardAge=0;
        }
        awardAge+=Mathf.Min(.08f,Time.unscaledDeltaTime);
        DrawAwardToast(showAward,showExtra,awardAge);
        if(awardAge>=2.6f)showAward=0;
    }
}
}
