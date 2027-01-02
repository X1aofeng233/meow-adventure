using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class Adventure {
    static readonly string[] shopSets={"","Night Market","Forest Whisper","Patchwork","Neon Prowler","Space Traveller"};
    static readonly string[] shopRanks={"Common","Rare","Epic","Legendary"};
    static readonly string[] shopSlots={"Head","Neck","Tail"};
    static readonly int[] rankInk={0xCFDEEE,Aqua,0xE5AEFF,Gold};
    static readonly string[] catnipArt={"mintSmall","mintBundle","can"};
    static readonly string[] shopNames={
        "纸包猫薄荷","扎束猫薄荷","罐装猫薄荷","折边布帽","鱼骨纹短围巾","红绳鱼牌",
        "双叶冠","木珠叶坠","编藤尾环","额上护目镜","螺帽领巾","补丁尾套",
        "霓虹耳夹","方灯项圈","双色尾环","透明半罩","星环项圈","彗星尾环"
    };
    static readonly string[] shopNamesEn={
        "Catnip Wrap","Catnip Bundle","Catnip Tin","Cuffed Cap","Fishbone Scarf","Fish Tag",
        "Leaf Crown","Beaded Charm","Vine Ring","Goggles","Bolt Scarf","Tail Patch",
        "Neon Studs","Lamp Collar","Twin Rings","Space Visor","Orbit Collar","Comet Ring"
    };
    static readonly string[,] shopEffects={
        {"","",""},{"Claw reach +12%","Windup −10%","Claw recovery −10%"},
        {"Ground acceleration +20%","Air control +20%","Landing time −25%"},
        {"Push range +20%","Push recovery −20%","Trap energy +25%"},
        {"Dodge cooldown −12%","Dodge range +10%","Dodge damage 0.5"},
        {"Skill cost −10%","Skill cooldown −10%","Energy gain +10%"}
    };

    string SetEffect(int set)=>set switch{
        1=>Tr("第三段连击追加一次爪击","Extra hit on the third combo strike"),
        2=>Tr("二段跳落地后加速 1.5 秒","Speed boost after double jump: 1.5s"),
        3=>Tr("地形击败普通敌人多得 1 枚币","+1 coin per non-elite terrain kill"),
        4=>Tr("闪避擦击伤害提升至 1","Dodge damage increases to 1"),
        5=>Tr("超级变身延长到 20 秒","Super mode lasts 20s"),
        _=>""
    };
    string ShopSet(int set)=>Tr(Store.Sets[set],shopSets[set]);
    string ShopSlot(int slot)=>Tr(Store.Slots[slot]+"饰",shopSlots[slot]);
    string ShopRank(int rank)=>Tr(Store.Ranks[rank],shopRanks[rank]);
    string ShopName(int item,int set)=>(english?shopNamesEn:shopNames)[set*3+item%3];
    string ShopArt(int item,int set)=>item<3?catnipArt[item]:"Q0"+set+"-"+"HNT"[item-3];
    string Equipment(int i)=>ShopSlot(i)+"    "+(g.r.set[i]==0?"—":ShopRank(g.r.quality[i])+" "+ShopSet(g.r.set[i]));

    (int set,int rank) Offer(int item)=>g.store.Offer(item,goal);
    string ShopReason(Store.Refusal reason)=>reason switch {
        Store.Refusal.None=>"",
        Store.Refusal.Full=>Tr("生命已满","Full health"),
        Store.Refusal.Sold=>Tr("已售罄","Sold out"),
        Store.Refusal.Equipped=>Tr("已装备同款","Already equipped"),
        Store.Refusal.Poor=>Tr("余额不足","Not enough coins"),
        Store.Refusal.Used=>Tr("定向次数已用完","Set pick used"),
        _=>Tr("商品或套装无效","Invalid item or set")
    };
    // Match Combat.Player: the two recovery reductions are fixed times.
    // Positive magnitudes are beneficial, including reductions in cost or time.
    static readonly float[,] gearBase={
        {0,0,0},{12,10,18},{20,20,25},{20,50,25},{12,10,20},{10,10,10}
    };
    static bool TimedGear(int set,int slot)=>set==1&&slot==2||set==3&&slot==1;
    static float GearValue(int set,int slot,int rank)=>gearBase[set,slot]*(1+.25f*rank);
    string GearEffect(int set,int slot,int rank){
        string stat=Tr(Store.Effect[set,slot],shopEffects[set,slot]);
        if(set==0)return stat;
        string value=GearValue(set,slot,rank).ToString("0.##");
        if(set==4&&slot==2){
            string damage=g.r.set[0]==4&&g.r.set[1]==4?"1":"0.5";
            return Tr("擦击 ","Hit ")+damage+Tr(" · 后摇 −"," · Recovery −")+value+"%";
        }
        int sign=stat.LastIndexOf(' ');
        return stat.Substring(0,sign+2)+value+(TimedGear(set,slot)?Tr(" 毫秒"," ms"):"%");
    }
    string GearChange(int set,int slot,int before,int after){
        float difference=GearValue(set,slot,after)-GearValue(set,slot,before);
        if(difference==0)return Tr("相同","Same");
        return (difference>0?Tr("提升 ","Better "):Tr("降低 ","Worse "))+Abs(difference).ToString("0.##")+
            (TimedGear(set,slot)?Tr(" 毫秒"," ms"):Tr(" 个百分点"," pp"));
    }
    void ShopCard(int item,float x,float y){
        var (set,rank)=Offer(item);
        string id="goods"+item;
        bool chosen=item==selection,sold=g.store.sold[item];
        Hit(id,x,y,282,82,KeyCode.None,item);
        Ui("card_"+State(id,chosen,sold&&hoverId!=id),x,y,282,82);
        if(chosen)Ui("notch",x-9,y+29,22,21);
        MoonHalo(x+44,y+41,40,35,chosen?0xffbe64:0x8bd4ff,chosen?.23f:.08f);
        Picture(ShopArt(item,set),x+17,y+13,54,54,sold?.4f:1);
        Text((item<3?"":ShopSlot(item-3)+" · ")+ShopName(item,set),x+80,y+8,195,31,item<3?21:17,sold?Grey:chosen?Gold:Paper,0,true);
        if(sold)Text(Tr("已售出","Sold"),x+84,y+39,82,27,18,Grey);
        else{
            Picture("fish",x+85,y+42,21,21);
            Text(""+g.store.Price(item,item<3?0:goal),x+114,y+38,49,29,20,Gold,0,true);
        }
        Text(item<3?"+"+Store.Heal[item]+" HP":ShopRank(rank),x+161,y+38,102,29,18,
            sold?Grey:item<3?Aqua:rankInk[rank],1,true);
    }
    void ShopAction(string id,string caption,float x,float y,float w,KeyCode key,bool enabled,bool primary=false){
        if(enabled)Hit(id,x,y,w,60,key);
        string state=State(id,primary,!enabled);
        Ui("action_"+state,x,y,w,60);
        Text(caption,x+13,y+(state=="down"?1:-2),w-26,60,20,
            !enabled?Grey:state=="idle"?Paper:BrassInk,-1,true);
    }
    void ShopDetails(float x,float y){
        var s=g.store;var r=g.r;
        int i=selection,slot=i-3,cost=s.Price(i,goal);
        var (set,rank)=Offer(i);
        Ui("slot_blue",x,y,468,388);
        Ui("slot_gold",x+29,y+23,94,94);
        MoonHalo(x+76,y+70,58,53,0xffbc63,.27f);
        if(i>=3)Wardrobe.Preview(layer,r,x+36,y+31,80,77,slot,set);
        else Picture(ShopArt(i,set),x+43,y+37,66,66);
        string badge=dealFlash>0?"deal":s.sold[i]?"":i<3&&r.hp>=9?"maxHp":!s.free&&cost>r.coins?"poor":i<3?"buyHeal":"buyGear";
        if(badge!="")Picture("fx/"+badge,x+89,y+82,49,49,1,dealFlash>0?Min(.377f,.7f-dealFlash):Time.unscaledTime);
        Text(ShopName(i,set),x+148,y+28,286,41,26,Aqua,0,true);
        Text(i<3?Tr("回复生命","Restore health")+"   +"+Store.Heal[i]:ShopSlot(slot)+"   /   "+ShopRank(rank),
            x+148,y+72,286,32,20,i<3?Grey:rankInk[rank]);
        Rule(x+33,y+135,402);
        if(i<3){
            int hp=Min(9,r.hp+Store.Heal[i]);
            Text(Tr("生命","Health")+"    "+r.hp+" / 9    →    "+hp+" / 9",x+36,y+154,396,40,23,Paper,0,true);
            for(int n=0;n<9;n++)Ui(n<hp?"life":"life_empty",x+37+n*44,y+207,38,36,n>=r.hp&&n<hp?.55f:1);
            Text(Tr("实际回复  +","Heal  +")+(hp-r.hp)+Tr("       溢出  ","       Excess  ")+(r.hp+Store.Heal[i]-hp),
                x+36,y+259,396,36,20,Aqua);
        }else{
            int old=r.set[slot],count=1;
            for(int n=0;n<3;n++)if(n!=slot&&r.set[n]==set)count++;
            Text(Tr("现用   ","Equipped   ")+(old==0?Tr("未穿戴","None"):ShopName(i,old)+"  /  "+ShopRank(r.quality[slot])),
                x+36,y+145,396,31,18,Grey);
            if(old>0)Text(GearEffect(old,slot,r.quality[slot]),x+36,y+176,396,26,17,Grey);
            if(old==set&&!s.sold[i]){
                Text(GearEffect(set,slot,rank),x+36,y+206,242,37,17,Aqua,0,true);
                Text(GearChange(set,slot,r.quality[slot],rank),x+278,y+206,154,37,15,
                    rank<r.quality[slot]?Red:rank>r.quality[slot]?Gold:Grey,1,true);
            }else Text(GearEffect(set,slot,rank),x+36,y+206,396,37,22,Aqua,0,true);
            int worn=count-(old==set?0:1);
            string pieces=worn==count?count+" / 3":worn+" → "+count+" / 3";
            Text(ShopSet(set)+Tr("套装"," set")+"    "+pieces,x+36,y+247,396,31,19,Gold,0,true);
            bool loses=r.Suit!=0&&r.Suit!=set;
            string effect=loses?Tr("将失去 · ","Lose · ")+SetEffect(r.Suit):
                (worn==3?Tr("已生效 · ","Active · "):count==3?Tr("将激活 · ","Gain · "):Tr("三件套 · ","3 pcs · "))+SetEffect(set);
            Text(effect,x+36,y+279,396,29,16,loses?Red:count==3?Aqua:Grey);
        }
        Rule(x+33,y+315,402);
        string total=s.free?Tr("免费换装","Free to equip"):r.coins<cost?Tr("价格 ","Price ")+cost+Tr("  ·  还差 ","  ·  Short ")+(cost-r.coins):
            Tr("购买后   ","Balance   ")+r.coins+"  −  "+cost+"  =  "+(r.coins-cost);
        Text(s.sold[i]?Tr("已售出","Sold"):total,x+34,y+323,400,50,23,r.coins<cost&&!s.sold[i]?Red:Gold,-1,true);
    }
    void Shop(){
        var s=g.store;var r=g.r;
        string reason=ShopReason(s.Check(selection,goal));
        // The modal owns the hit targets, so the item cannot change during confirmation.
        if(purchase||s.free){
            string title=!purchase?Tr("发现饰品","Gear found"):s.free?Tr("确认换装","Equip gear?"):Tr("确认购买","Confirm purchase");
            Frame(title,356,94,568,530);
            ShopDetails(406,142);
            ShopAction("shopCancel",purchase?Tr("Esc  取消","Esc  Cancel"):Tr("Esc  离开","Esc  Leave"),406,543,217,KeyCode.Escape,true);
            string action=purchase?Tr("E  确认","E  Confirm"):Tr("E  换装","E  Equip");
            ShopAction("shopConfirm",reason==""?action:reason,639,543,235,KeyCode.E,reason=="",true);
            return;
        }
        Frame(Tr("补给商店","Supply Shop"),62,67,1156,574);
        MoonHalo(174,129,78,50,0xffad54,.16f);
        Picture(g.Closest(true)?.a.merchantId??"badge",119,84,106,78,1,Time.unscaledTime);
        Text(Tr(g.map.name,HudAreas[g.L]),250,103,360,47,25,Gold,0,true);
        for(int n=0;n<9;n++)Ui(n<r.hp?"life":"life_empty",700+26*n,114,24,23);
        Picture("fish",967,107,36,36);
        Text(""+r.coins,1018,101,102,48,27,Gold,0,true);
        Tool("shopClose","mini_close",1137,98,KeyCode.Escape);
        Rule(114,168,1052);
        Text(Tr("猫薄荷","Catnip"),108,179,282,41,24,Paper,-1,true);
        Text(Tr("装备","Gear"),404,179,282,41,24,Paper,-1,true);
        for(int i=0;i<6;i++)ShopCard(i,i<3?108:404,225+i%3*90);
        ShopDetails(702,185);
        int refresh=4*(1+s.rolls);
        ShopAction("restock",s.rolls>=2?Tr("刷新已用完","No restocks"):Tr("R  刷新 ","R  Restock ")+refresh,
            108,507,158,KeyCode.R,s.rolls<2&&r.coins>=refresh);
        ShopAction("target",s.special?Tr("定向已用","Pick used"):"Tab  "+(goal==0?Tr("定向选购","Pick a set"):ShopSet(goal)),
            274,507,194,KeyCode.Tab,!s.special);
        ShopAction("buy",reason==""?Tr("E  购买","E  Buy"):reason,476,507,210,KeyCode.E,reason=="",true);
        Text(s.special?Tr("本店定向购买次数已用完","Set pick used at this shop"):Tr("每店可定向购买一件装备","One set pick per shop"),108,577,490,33,18,Grey,-1);
        Text(Tr("WASD / 方向键  选择商品     E  购买     R  刷新     Esc  返回",
            "WASD / Arrows: Select    E: Buy    R: Restock    Esc: Back"),605,573,468,20,16,Grey,-1);
        Text(Tr("Tab  切换套装     Shift + Tab  反向切换",
            "Tab: Change Set    Shift + Tab: Previous Set"),605,594,468,20,16,Grey,-1);
    }
}
}
