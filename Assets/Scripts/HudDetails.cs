using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class Adventure {
    string hudPin,hudHover,hudInfo;
    float hudSince;
    Game hudGame;
    int hudLevel, hudScene;
    bool lastTips;
    static readonly string[] HudTypes={"近战怪","远程怪","混合怪","盾兵","精英怪"};
    static readonly string[] HudTypesEn={"Melee","Ranged","Hybrid","Shield","Elite"};

    // Pins are presentation state only. Real actions still use the game's
    // press/release resolver, including cancel-on-drag and keyboard shortcuts.
    void HudPointer(string id,bool down,bool activate){
        if(down&&id!=hudPin)hudPin=null;
        if(down&&id!="tips")details=false;
        if(!activate)return;
        if(id=="hudHero"||id=="hudProgress"||id=="hudEnemy"||
                id==GearButtons[0]||id==GearButtons[1]||id==GearButtons[2]){
            hudPin=hudPin==id?null:id;
            if(hudPin==null)hudSince=float.PositiveInfinity;
        }
    }
    void UpdateHudFocus(){
        if(hudGame!=g||hudLevel!=g.L||hudScene!=g.version){
            if(hudGame==g&&hudLevel==g.L&&hudScene!=g.version)details=false;
            hudGame=g;hudLevel=g.L;hudScene=g.version;hudPin=hudHover=null;
        }
        if(hudHover!=hoverId){
            hudHover=hoverId;hudSince=Time.unscaledTime;
        }
        if(details!=lastTips){hudPin=null;lastTips=details;if(hudHover=="tips")hudSince=float.PositiveInfinity;}
        hudInfo=hudHover!=null&&Time.unscaledTime-hudSince>=.22f?hudHover:hudPin??(details?"tips":null);
    }
    bool HudShow(string id)=>hudInfo==id;
    void HudDetails(){
        if(hudInfo==null)return;
        if(HudShow("hudHero")){
            MoonInfo(MoonBit.InfoHp,18,95);
            FloatingLabel(Tr("哈基米","Hajimi"),33,105,160,25,16,Gold);
            InfoValue(33,136,164,Tr("生命","Health"),g.r.hp+" / 9");
            InfoValue(33,163,164,Tr("能量","Energy"),g.r.energy+" / 100");
        }else if(HudShow("hudProgress")){
            HudProgressInfo();
        }else if(HudShow("tips")){
            float y=g.b==null?123:118;
            const float x=797,w=412;
            MoonInfo(g.b==null?MoonBit.InfoTips:MoonBit.InfoHint,x,y);
            FloatingLabel("0"+g.L+"  "+Tr(g.map.name,g.b==null?HudAreas[g.L]:HudGuardians[g.L]),x+14,y+9,w-28,25,16,Gold);
            FloatingLabel(Goal(),x+14,y+38,w-28,25,16,Paper);
            if(g.b==null)Hints(x+14,y+66,w-28);
        }else if(HudShow("pause")||HudShow("map")&&g.b==null){
            bool map=HudShow("map");
            float y=map?91:85;
            MoonInfo(MoonBit.InfoTool,1023,y);
            FloatingLabel(map?Tr("冒险地图  ·  M","Map  ·  M"):Tr("暂停游戏  ·  Esc","Pause  ·  Esc"),1023,y,176,39,16,Gold,-1);
        }
        layer.OffsetY=hudInset;
        for(int i=0;i<3;i++)if(HudShow(GearButtons[i]))HudGearInfo(i);
        for(int i=0;i<4;i++)if(HudShow(PawIds[i]))HudSkillInfo(i);
        if(HudShow("hudPower")){
            MoonInfo(MoonBit.InfoPower,742,579);
            var r=g.r;
            int duration=r.Suit==5?20:15;
            FloatingLabel(Tr("超级猫咪","Super cat"),756,587,315,25,16,Gold);
            InfoValue(756,613,315,r.power>0?Tr("剩余时间","Remaining"):Tr("能量","Energy"),
                r.power>0?r.power.ToString("0.0")+" s":r.energy+" / 100");
            FloatingLabel(Tr($"满能量按 F 变身 {duration} 秒",$"At full charge, press F for {duration}s."),756,640,315,25,15,Paper);
            FloatingLabel(Tr("清空冷却，技能免费，冷却减半。","Resets cooldowns. Free skills, half cooldown."),756,665,315,25,15,Grey);
        }
    }
    void InfoValue(float x,float y,float w,string label,string value){
        FloatingLabel(label,x,y,w*.61f,24,15,HudWhite);
        FloatingLabel(value,x+w*.62f,y,w*.38f,24,15,HudMint,1);
    }
    void HudProgressInfo(){
        const float x=925,w=284;
        MoonInfo(MoonBit.InfoRun,x,94);
        string area=Tr(g.map.name,g.b==null?HudAreas[g.L]:HudGuardians[g.L]);
        FloatingLabel("0"+g.L+"  "+area,x+14,103,w-28,25,16,Gold);
        InfoValue(x+14,132,w-28,Tr("鱼干币","Fish coins"),g.r.coins.ToString());
        InfoValue(x+14,157,w-28,Tr("九命碎片","Shards"),VisibleShards+" / 9");
        for(int i=0;i<5;i++)
            InfoValue(x+14,194+i*25,w-28,(english?HudTypesEn:HudTypes)[i],(g.Quota(i)-g.Remaining(i))+" / "+g.Quota(i));
        InfoValue(x+14,333,w-28,Tr("地形星目标","Trap star"),g.terrain+" / "+TerrainGoal);
        string note=g.b!=null?Tr("已进入首领房","Inside the boss arena"):g.Ready?Tr("首领门已开启","Boss gate open"):
            g.HasMap?Tr("还需击败 "+g.RemainingTotal+" 只敌人",RemainingHint()):Tr("找到碎片并完成各类击败目标","Collect the shard and meet all quotas.");
        FloatingLabel(note,x+14,366,w-28,30,15,Grey);
    }
    void HudGearInfo(int i){
        int set=g.r.set[i],q=g.r.quality[i];
        float x=Max(18,46+59*i-130);
        MoonInfo(set==0?MoonBit.InfoGear:MoonBit.InfoWorn,x,set==0?591:533);
        if(set==0){FloatingLabel(ShopSlot(i)+Tr("  ·  未装备","  ·  Empty"),x+15,591,230,45,16,Gold);return;}
        FloatingLabel(ShopName(i+3,set),x+15,541,230,25,16,Gold);
        FloatingLabel(ShopSlot(i)+"  ·  "+ShopSet(set)+"  ·  "+ShopRank(q),x+15,569,230,24,15,rankInk[q]);
        FloatingLabel(GearEffect(set,i,q),x+15,597,230,25,15,Aqua);
    }
    void HudSkillInfo(int i){
        var r=g.r;
        bool locked=i>=r.unlocked;
        bool practice=g.won&&g.token&&!g.tried&&!g.wormhole&&g.L==i+1;
        float y=locked?625:577;
        MoonInfo(locked?MoonBit.InfoKey:MoonBit.InfoSkill,742,y);
        FloatingLabel((i+1)+"  "+(english?HudSkillsEn:HudSkills)[i],756,y+8,300,25,16,Gold);
        if(locked){
            FloatingLabel(Tr($"击败第 {i+1} 关首领后拾取信物",$"Collect the token after boss {i+1}."),756,y+36,300,25,15,Grey);
            return;
        }
        InfoValue(756,y+34,300,Tr("耗能","Energy"),practice?"0":r.Cost(i).ToString());
        InfoValue(756,y+59,300,Tr("冷却","Cooldown"),r.Cool(i).ToString("0.##")+" s");
        string tip=practice?Tr("免费试招，结束后恢复状态","Free trial. Stats restored afterward."):i switch {
            0=>Tr("向前冲刺，短暂无敌","Dash forward with brief invulnerability."),
            1=>Tr("在地面蓄力，震击附近敌人","Strike nearby enemies from the ground."),
            2=>Tr("在空中滑翔 3 秒，再按一次收起","Glide for 3s in the air. Press again to stop."),
            _=>Tr("向前方哈气，击退敌人","Hiss to push enemies back.")
        };
        FloatingLabel(tip,756,y+86,300,25,15,Grey);
    }
}
}
