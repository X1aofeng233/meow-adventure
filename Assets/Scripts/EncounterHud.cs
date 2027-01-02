using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class Adventure {
    // Indexed in the same order as Foe.ArtKey, E01 through E25.
    static readonly string[] EnemyTitles={
        "围裙狸花猫","竹签暹罗猫","纸袋三花猫","罐盖盾猫","夜市摊主猫",
        "苔背野猫","松果卷尾猫","藤帽斑点猫","树皮盾猫","古树鬃猫",
        "铆钉工帽猫","发条瘦猫","背罐灰猫","铁皮盾猫","重罐监工猫",
        "连帽街头猫","霓虹耳机猫","长衣巷影猫","招牌盾猫","霓虹巡夜猫",
        "月尘长腿猫","水滴透明猫","星环触须猫","陨壳盾猫","星核巨尾猫"
    };
    static readonly string[] EnemyTitlesEn={
        "Apron Tabby","Skewer Siamese","Bag Calico","Lid Guard","Market Chief",
        "Mossback Cat","Pinecone Cat","Vine Cap Cat","Bark Guard","Old Oak Cat",
        "Rivet Cat","Clockwork Cat","Tin Pack Cat","Tin Guard","Foreman Cat",
        "Hooded Cat","Neon DJ Cat","Alley Shade","Sign Guard","Night Watch",
        "Moondust Cat","Dewdrop Cat","Orbit Cat","Meteor Guard","Starcore Cat"
    };
    static readonly string[] GuardianFaces={"","face_B01","face_B02","face_B03","face_B04","face_B05"};
    Foe hudFoe;
    object meterTarget;
    int meterPart;
    float lastLife,heldLife,hitClock;
    bool meterVisible;

    Foe PickHudFoe(){
        // Only show engaged enemies in view. Favor recent hits over a distant
        // attacker, with a small bias against flicker between nearby targets.
        if(g.transit!=null)return null;
        Foe best=null;
        float score=float.PositiveInfinity;
        foreach(var f in g.foes){
            if(f.Dead)continue;
            float age=g.sceneTime-Max(f.hurtAt,f.blockedAt);
            bool recent=age>=0&&age<1.2f,attacking=f.wind>0||f.charge>0;
            if(!recent&&!attacking&&(!f.aware||f.forget>1.1f))continue;
            Vector3 pos=world.Cam.WorldToViewportPoint(new Vector3(f.x,f.y+.4f,0));
            if(pos.x<0||pos.x>1||pos.y<0||pos.y>1)continue;
            float value=Abs(f.x-g.p.x)+1.6f*Abs(f.y-g.p.y)-(f==hudFoe ? .45f : 0);
            if(recent)value-=16-5*age;
            else if(attacking)value-=1.4f;
            if(value<score){score=value;best=f;}
        }
        return best;
    }

    void EncounterHud(){
        Battle b=g.b;
        bool boss=b!=null;
        meterVisible=false;
        hudFoe=boss?null:PickHudFoe();
        if(!boss&&hudFoe==null){meterTarget=null;return;}

        // A high jump can cross the top band in a fixed-camera arena.
        Vector3 feet=world.Cam.WorldToViewportPoint(new Vector3(g.p.x,g.p.y,0));
        float top=(1-feet.y)*layer.Height;
        bool centered=Abs(feet.x-.5f)*layer.Width<267;
        bool high=centered&&top<137;
        if(g.won){
            meterTarget=null;
            EncounterCue(Goal(),"tick",Aqua,centered&&top<115?548:19);
            return;
        }
        bool crystal=boss&&g.L==5&&!b.landed;
        bool open=boss&&b.window>0;
        bool shield=boss?b.Shielded||b.WuShield:hudFoe.Shield;
        int part=crystal?(b.room>0?b.room:b.Unlocked?b.ActiveCabinIndex+1:-1):0;
        float life=crystal?b.Integrity:boss?b.hp:hudFoe.hp;
        float maxLife=crystal?6:boss?b.maxHp:hudFoe.max;
        int segments=crystal||!boss||g.L==2?RoundToInt(maxLife):g.L==4?7:RoundToInt(maxLife/3);
        object target=boss?(object)b:hudFoe;
        // Replay and pause share the simulation clock. A fresh target never
        // inherits the delayed gold damage strip of the preceding one.
        float trail=Lerp(heldLife,lastLife,(g.sceneTime-hitClock-.08f)/.44f);
        if(target!=meterTarget||meterPart!=part||life>lastLife||g.sceneTime<hitClock){
            heldLife=trail=life;
            hitClock=g.sceneTime;
        }else if(life<lastLife){
            heldLife=trail;
            hitClock=g.sceneTime;
        }
        lastLife=life;meterTarget=target;meterPart=part;
        if(!high){
            meterVisible=true;
            EncounterId(b,crystal,shield,life,maxLife);
            EncounterMeter(boss,segments,life/maxLife,trail/maxLife,open||crystal);
        }
        if(!boss)return;
        string symbol="warning";
        string cue=GuardianCue(b,ref symbol);
        EncounterCue(cue,symbol,open?Aqua:Gold,centered&&top<176?548:78);
    }

    void EncounterId(Battle b,bool crystal,bool shield,float life,float maxLife){
        bool boss=b!=null;
        int left=boss?446:497,w=boss?388:286;
        Hit("hudEnemy",left,14,w,60,KeyCode.None);
        bool lit=hoverId=="hudEnemy"||hudPin=="hudEnemy";
        if(boss)MoonStamp(lit?MoonBit.GuardianLit:MoonBit.Guardian,360,0);
        else MoonStamp(lit?MoonBit.EnemyLit:MoonBit.Enemy,430,0);
        string title,phase;
        if(boss){
            HudArt(GuardianFaces[g.L],left+9,14,34,34);
            title=Tr(g.map.name.Replace("首领房","").Trim(),HudGuardians[g.L]);
            phase=b.second?Tr("阶段 Ⅱ","Phase II"):Tr("阶段 Ⅰ","Phase I");
            if(crystal){
                title=CrystalTitle(b.ActiveCabinIndex);
                phase=b.room==0?Tr("已破 ","Broken ")+b.locks+"/4":Tr("命中 ","Hits ")+b.Visit+"/3";
            }
        }else{
            Picture(hudFoe.ArtKey(g.L),left+8,15,34,31);
            int index=(g.L-1)*5+hudFoe.data.type;
            title=(english?EnemyTitlesEn:EnemyTitles)[index];
            phase=hudFoe.Elite?Tr("精英","Elite"):"";
        }
        int x=left+(boss?55:50),end=left+w-8;
        int tag=crystal?90:boss?62:phase.Length>0?39:0;
        int space=end-x-(boss?84:67)-tag-(shield?22:0)-8;
        int textWidth=Min(space,title.Length*(english?11:20));
        HudLabel(title,x,14,textWidth,33,boss?19:18,crystal?StarCrystals.RGB(b.ActiveCabinIndex):Paper);
        x+=textWidth+8;
        if(tag>0)HudLabel(phase,x,14,tag,33,14,Gold);
        if(shield)HudArt("shield",x+tag,22,18,18);
        string count=life.ToString("0.#")+" / "+RoundToInt(maxLife);
        HudLabel(count,end-(boss?84:67),14,boss?84:67,33,17,Gold,1);
    }

    void EncounterMeter(bool boss,int segments,float fill,float trail,bool jade){
        int w=boss?378:276,x=640-w/2,y=boss?52:51,h=boss?18:14,pad=boss?4:3;
        MoonGlow(640,y+h*.5f,w*.62f,22,jade?0x30d6da:0xef5863,.20f);
        MoonLiquid(x,y+pad,w,h-2*pad,fill,trail,!jade,false,1);
        for(int i=1;i<segments;i++){
            float mark=x+Round(w*i/(float)segments);
            RectFill(mark-1,y+pad,1,h-2*pad,Ink,.72f);
            RectFill(mark,y+pad,1,h-2*pad,Gold,.29f);
        }
        var cap=boss?MoonBit.Wing:MoonBit.Stud;
        MoonStamp(cap,x-4-43,y+h*.5f-19,flip:true);
        MoonStamp(cap,x+w+4-43,y+h*.5f-19);
    }

    static string CueTime(float seconds)=>(CeilToInt(seconds*10-.001f)*.1f).ToString("0.0")+" s";
    string GuardianCue(Battle b,ref string symbol){
        if(b.window>0){
            symbol="fight";
            if(g.L==3)return Tr("靠近并面向 Meowl，按住 J 连抓","Face Meowl up close · Hold J")+"  "+CueTime(b.window);
            bool broken=(g.L==2||g.L==4)&&b.second;
            return (broken?Tr("破盾  ·  J 连抓","Shield down  ·  J to claw"):Tr("反击  ·  J 连抓","Counter  ·  J to claw"))+"  "+CueTime(b.window);
        }
        if(g.L==5&&!b.landed)return CrystalCue(b,ref symbol);
        if(g.L==1&&b.second&&b.step=="Pounce"){
            if(!b.FollowUp&&b.remaining<=.5f)return Tr("离开落点  ·  还有一扑","Move clear  ·  Another pounce coming");
            if(b.FollowUp&&b.remaining>.5f)return Tr("第二扑  ·  等待锁定","Second pounce  ·  Wait for lock");
        }
        if(g.L!=4||!b.second)return Goal();
        if(b.NeonState=="Breath")
            return b.NeonFanLive?Tr("哈气  ·  闪避","Hiss  ·  Dodge"):b.FanLocked?
                Tr("方向锁定  ·  离开扇形","Locked  ·  Leave the cone"):Tr("扇形追踪  ·  等待锁定","Tracking  ·  Wait for lock");
        if(b.NeonState=="Shift")return Tr("护盾生成  ·  等待跳压","Shield forming  ·  Wait for the slam");
        int plate=b.LitPlate;
        if(plate>=0&&b.Plate(plate)==3){
            symbol="bolt";
            return Tr("电板通电  ·  保持距离  ","Plate live  ·  Stay clear  ")+CueTime(b.PlateTime(plate));
        }
        if(b.NeonState=="Aim"||b.NeonState=="Leap"){
            if(!b.NeonLocked)return Tr("跳压瞄准  ·  引到电板","Incoming slam  ·  Lure onto the plate");
            if(plate>=0&&Abs(b.TargetX-b.NeonPlateX(plate))<=1.50001f)
                return Tr("跳压锁定，离开电板  ·  蓄电  ","Move off the plate  ·  Charging  ")+CueTime(b.PlateTime(plate));
            return Tr("跳压锁定  ·  离开落点","Slam locked  ·  Move clear");
        }
        return b.NeonState=="Ready"&&b.NeonMisses<2?"":Goal();
    }

    string CrystalCue(Battle b,ref string symbol){
        int beat=Max(0,b.Beat);
        bool tell=beat<Battle.FireAt;
        bool live=b.Fields.Exists(f=>f.live);
        if(!tell&&!live){
            symbol="gem";
            string next=b.Pattern==0?"格栅激光":b.Pattern==1?"区域爆炸":"全屏散弹";
            string task;
            if(b.Unlocked)task=Tr("E 进入","E  Enter ")+Sector(b.ActiveCabinIndex)+Tr("门"," gate");
            else if(b.room==0)task=Tr("J 击碎水晶，开启","J  Break crystal for ")+Sector(b.ActiveCabinIndex)+Tr("门"," gate");
            else if(b.room==2&&b.hint.StartsWith("按 E 返回"))task=Tr("E 返回高台","E  Return to upper pipe");
            else if(b.room==2&&b.hint.StartsWith("登上高台"))task=Tr("E 穿过高台管道","E  Use upper pipe");
            else task=Tr("J 攻击舱内水晶","J  Hit pod crystal");
            return task+"  ·  "+PlayText(next)+"  "+CueTime((Battle.Interval-beat)*Motor.Dt);
        }
        string move=b.Pattern==0?Tr("穿过弹隙","Weave through"):b.Pattern==1?Tr("移入空格","Find a gap"):Tr("远离圆圈","Move clear");
        return PlayText(b.AttackName)+"  ·  "+move+(tell?"  "+CueTime((Battle.FireAt-beat)*Motor.Dt):"");
    }

    void EncounterCue(string text,string symbol,int color,float y){
        if(string.IsNullOrEmpty(text))return;
        int w=0;
        foreach(char c in text)w+=c>127?17:c==' '?5:9;
        var glyph=PawprintType.Find("battle",text);
        w=glyph?Clamp((int)glyph.bounds.size.x+48,150,610):Clamp(w+52,150,470);
        float x=640-w*.5f;
        float ribbon=w*360f/260;
        MoonStamp(color==Aqua?MoonBit.CueOpen:MoonBit.CueWarn,640-ribbon*.5f,y-10,1,ribbon,54);
        MoonGlow(x+21,y+16,27,15,color==Aqua?0x26eed3:0xf9a565,.22f);
        HudArt(symbol,x+13,y+8,16,16);
        if(!PawprintType.Draw(layer,glyph,x+36+(w-48)*.5f,y+16.5f,w-48,31))
            FloatingLabel(text,x+36,y,w-48,33,16,color,-1);
    }

    void EncounterDetail(){
        if(!meterVisible||!HudShow("hudEnemy"))return;
        if(g.b==null){
            string kind=hudFoe.data.type switch {
                0=>Tr("近战怪","Melee"),1=>Tr("远程怪","Ranged"),2=>Tr("混合怪","Hybrid"),
                3=>Tr("盾兵","Shield guard"),_=>Tr("精英怪","Elite")
            };
            MoonInfo(MoonBit.InfoFoe,524,81);
            FloatingLabel(kind,538,81,98,39,16,Aqua);
            FloatingLabel(Tr("生命 ","HP ")+hudFoe.hp.ToString("0.#")+" / "+hudFoe.max,636,81,106,39,15,Paper,1);
            return;
        }
        var b=g.b;
        bool crystal=g.L==5&&!b.landed;
        string tip=g.L switch {
            1=>b.second?Tr("连续躲开两扑，落地后再反击。","Dodge both pounces, then counter after landing."):
                Tr("锁定落点后再侧移，回身按住 J。","Dodge after the lock, turn back and hold J."),
            2=>b.second?Tr("先击败携弹怪，再按 K 推哑弹破盾。","Defeat the carrier. Push the dud with K to break the shield."):
                Tr("跳过横斩，躲开竖劈，收招后按 J。","Jump the sweep, evade the slam, then hold J."),
            3=>Tr("准星变绿按 E，撤离后回身，等它落地按住 J。","Green lock: E, move clear, then face it and hold J."),
            4=>b.second?Tr("引导跳压击中通电的感应板，破盾后按 J。","Lure the slam onto a live plate, then hold J."):
                Tr("先击败两侧射手，再靠近圆头猫按 J。","Clear both shooters, then move close and hold J."),
            _=>crystal?Goal():Tr("躲避连招，等血条变成青色后按 J。","Dodge the combo. Hold J when the bar turns teal.")
        };
        MoonInfo(crystal?MoonBit.InfoCrystal:MoonBit.InfoBoss,407,120);
        FloatingLabel(tip,421,120,438,42,16,Paper,-1);
        if(crystal)for(int step=0;step<4;step++){
            int i=Battle.CabinAt(step);
            FloatingLabel(Sector(i)+" "+g.b.Crystals[i]+"/6",422+step*110,158,106,30,14,StarCrystals.RGB(i),-1);
        }
    }
}
}
