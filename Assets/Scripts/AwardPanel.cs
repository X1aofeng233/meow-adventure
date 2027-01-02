using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class Adventure {
    // Indexed by save ID. Sorting and filters never change the identity of a medal.
    sealed class Medal {
        public readonly int group,tier,halo;
        public readonly string cn,en,quote,quoteEn;
        public readonly string[] goal,goalEn;
        public Medal(int group,int tier,int halo,string cn,string en,string quote,string quoteEn,string goal,string goalEn){
            this.group=group;this.tier=tier;this.halo=halo;
            this.cn=cn;this.en=en;this.quote=quote;this.quoteEn=quoteEn;
            this.goal=goal.Split('\n');this.goalEn=goalEn.Split('\n');
        }
    }
    static readonly Medal[] medalBook={
        null,
        new Medal(1,1,0x834326,"夜市初遇","First steps",
            "夜市刚开张，地上就多了一串梅花印。","The market just opened. Paw prints already!",
            "从罐头夜市开始一局新的冒险。\n跳过开场漫画也可以。",
            "Begin a new adventure at Tin Can Night Market.\nSkipping the opening comic is fine."),
        new Medal(2,3,0x6d3c95,"两猫一桶","Two in one",
            "咣！这桶比看起来能装。","Clang! Roomier than it looks.",
            "让同一个吊桶一次落地击败至少两只普通敌人。\n抬头看看霓虹城的雨棚，试着把猫引到一起。",
            "Defeat two or more regular enemies with one\nbucket drop. Check the awnings in Neon Cat City\nand try luring them together."),
        new Medal(2,3,0x954367,"毫发无伤","Untouched",
            "出门前理好的毛，回来一根没乱。","Home again, without a whisker out of place.",
            "任选一关，从入口到结算全程不掉血。\n探索和首领战都算，掉坑后补血也算受伤。",
            "Clear any stage without losing health, from the\nentrance through the boss fight. Falling into a pit\nand healing up still counts as taking a hit."),
        new Medal(5,2,0x91624c,"交托","Entrust",
            "爪子松开的那一刻，心里也轻了。","I opened my paws, and my heart felt lighter.",
            "第四关战后，集齐八枚碎片并取得信物。\n选择交托，再次确认，完成这段旅程。",
            "After the fourth battle, collect eight shards\nand the keepsake. Choose Entrust and confirm\nto finish this journey."),
        new Medal(5,2,0x613da0,"共享","Share",
            "一声呼噜，听见了另一声回应。","One little purr, and another purrs back.",
            "带齐前八枚碎片，赢下第五关的终战。\n唤醒核心，与外星小猫共享九命之力。",
            "Bring all eight shards to the final battle in stage 5.\nWin, awaken the core and share the power\nof nine lives with the Alien Kitten."),
        new Medal(1,1,0x137292,"屋顶摘星","Rooftop star",
            "夜市最亮的那颗，原来藏在烟囱边。","The brightest star was hiding by the chimney.",
            "登上罐头夜市的屋顶，\n拾取那枚地图碎片。",
            "Climb onto the roof in Tin Can Night Market\nand pick up the map fragment."),
        new Medal(1,1,0x5b406f,"你也在这儿？","You again?",
            "哈基米德，你是不是知道近路？","Hajimide, do you know a shortcut?",
            "在三个不同的关卡主动与哈基米德交谈。\n每关只记一次，可以跨局完成。",
            "Start a conversation with Hajimide in three\ndifferent stages. Each stage counts once,\neven across multiple runs."),
        new Medal(1,2,0x285955,"藤上换乘","Vine express",
            "这趟车不靠站，靠爪。","All aboard! Mind the gap between vines.",
            "在曼波森林从一根藤上蹬跳，落地前\n抓住另一根藤。可以二段跳或空中冲刺。",
            "Jump off a vine in Mambo Forest and catch\nanother before touching down. Double jumps\nand midair dashes are allowed."),
        new Medal(1,1,0x8c542e,"替我打个卡","Clock in for me",
            "铃是我摇的，班是它上的。","I rang the bell. That cat did the shift.",
            "在工坊拉响 1 号铃或 4 号铃，把敌人引到\n对应的 A 或 B 踏钮上。让它站稳 0.3 秒，\n直到踏钮亮起。",
            "Ring bell 1 or 4 in the workshop. Lure an enemy\nto the matching switch, A or B, and keep it there\nfor 0.3 seconds until the switch lights up."),
        new Medal(2,2,0x5b3843,"盾落爪到","Guard down",
            "举盾挺累的吧？换我来。","Heavy shield? Let me take that off your paws.",
            "无伤躲过盾兵的一次冲锋，等它自然垂盾。\n趁这次垂盾用普通爪击打伤它。",
            "Dodge a shield guard’s charge without taking\ndamage. Wait for the guard to lower its shield,\nthen hurt it with a basic claw strike."),
        new Medal(2,1,0x35633c,"顺爪一推","Just a nudge",
            "借点力，剩下的交给地心引力。","One little push. Gravity does the rest.",
            "在地面用推击把普通敌人推出平台，使它坠亡。\n也可以推落箱子，砸倒一名敌人。",
            "Use a ground push to send a regular enemy\noff a ledge to its doom, or push a crate off\na platform to crush an enemy below."),
        new Medal(2,2,0x833e47,"先咣后哈","Clang, then hiss",
            "桶打了个头阵，我来哈一声。","The bucket goes first. I get the last hiss.",
            "在失落喵星用 3 号吊桶削弱精英，\n再用圆头哈气伤到它，最后亲自击败它。\n哈气打出最后一击也算。",
            "Use bucket 3 on Lost Cat Planet to weaken an\nelite enemy. Damage it with Hiss and defeat it\nyourself. Hiss can land the finishing blow."),
        new Medal(3,2,0x286f8d,"天降肉垫","Paws from above",
            "翅膀收好，肉垫朝下！","Wings in, paws down!",
            "探索时主动收起滑翔，首次落地后 1.5 秒内\n使出撼地掌并打伤敌人。从收翅到命中都不能\n受伤、传送、再次起跳或插入其他攻击。",
            "End a Glide manually. Within 1.5 s of landing,\nstart a Slam that damages an enemy. Until it hits,\ndon’t take damage, teleport, jump or attack again."),
        new Medal(3,1,0x8b512b,"炸毛时间","Fluff it up",
            "毛蓬了一圈，胆子大了三圈。","Twice the fluff, four times the courage.",
            "在探索或首领战中攒满 100 点能量，\n主动变身为超级猫咪。",
            "Build up 100 energy while exploring or fighting\na boss, then transform into Super Cat."),
        new Medal(3,3,0x995739,"一变三招","Triple trick",
            "趁毛还没顺下来，再来一招！","Quick, one more before my fur settles!",
            "在一次超级猫咪变身中让三种不同技能生效。\n冲刺、撼地掌或哈气须打伤敌人或首领本体。\n滑翔须无伤飞到另一平台，中途不抓藤或传送。",
            "Use three skills in one Super Cat transformation.\nDash, Slam and Hiss must hurt an enemy or boss.\nGlide to a different platform without getting hit,\ngrabbing a vine or teleporting."),
        new Medal(3,1,0x955622,"鱼干穿上身","Fish for fashion",
            "这笔零花钱，尾巴也有份。","Even my tail gets an allowance.",
            "首次在商店用鱼干币购买并穿上装备。\n头、颈、尾任一部位均可，定向换套也算。",
            "Buy and equip a head, neck or tail piece with\nFish Coins at a shop for the first time.\nChoosing a specific set also counts."),
        new Medal(3,2,0x654156,"从头配到尾","Head to tail",
            "连尾巴都有自己的搭配意见。","My tail has opinions about this outfit.",
            "头、颈、尾同时穿戴同一套系的装备，\n激活套装效果。装备品质可以不同。",
            "Equip a matching head, neck and tail piece\nto activate a set bonus. The pieces can be\nof different qualities."),
        new Medal(4,2,0x765038,"扑完了吧？","Done pouncing?",
            "一扑，二扑。现在该我了。","One pounce, two pounces. My turn.",
            "长颈猫第二阶段，无伤躲过同一轮的两扑。\n趁第二扑后的破绽，用普通爪击打伤本体。\n从第一扑瞄准到反击命中都不能受伤。",
            "In phase two, dodge both of Longneck Cat’s\npounces in one round and hit back with a basic\nclaw strike. Take no damage from the first aim\nuntil your counter lands."),
        new Medal(4,3,0x386285,"一弹两爪","One dud, two claws",
            "哑弹已送达，请按两枚爪印。","Dud delivered. Two paw prints, please.",
            "老吴猫第二阶段，推回哑弹破盾。\n趁这一次破盾，用普通爪击或探爪冲刺\n分两次出招，各打掉本体 1 点生命。",
            "In phase two, push a dud back at Old Wu to\nbreak his shield. During that opening, take off\n1 HP twice using two separate claw strikes\nor Dashes, or one of each."),
        new Medal(4,2,0x604e7c,"假动作，真蒸汽","Real steam",
            "虚线吓不到猫，实心的才开锅。","Dotted lines? I wait for the real thing.",
            "Meowl 第二阶段，遇到假准星时，\n等真准星锁定后再开阀，截住这一轮的第一扑。\n从假准星出现到它落地全程不能受伤。",
            "In phase two, wait out Meowl’s fake target.\nAfter the real target locks on, open the valve\nto stop the first dive. Take no damage from\nthe first decoy until Meowl lands."),
        new Medal(4,3,0x794847,"左右都来电","Both sides live",
            "左边坐一回，右边也得试试。","Tried the left seat. How about the right?",
            "圆头猫第二阶段，在同一场战斗中让它分别\n落在左、右两块正在放电的电板上，各破盾一次。\n顺序不限，也不用连续。",
            "In phase two, break Roundhead Cat’s shield by\nmaking it land on each electrified plate in one\nfight. Either order works, even with gaps."),
        new Medal(4,3,0x246e72,"只取水晶","Just the crystal",
            "守卫数了两遍，少的只有水晶。","The guards counted twice. Only the crystal was gone.",
            "外星小猫战中，任选青菱、琥珀或紫晶一舱。\n将同一水晶从 6 点打到 0。两次入舱都不掉血，\n并让这间舱里的全部守卫存活。",
            "In the Alien Kitten battle, choose the cyan,\namber or purple chamber. Take its crystal from\n6 HP to zero. Keep every guard alive and take\nno damage on either visit."),
        new Medal(5,1,0x76337c,"爪子自己动的","My paw slipped",
            "我保证，只拨这一下。","One little tap, I promise.",
            "在夜市起点面向粉色毛线球，\n用一次普通爪击拨中球心。",
            "Face the pink yarn ball at the start of the\nnight market and hit its center with a basic\nclaw strike."),
        new Medal(5,2,0x3765a5,"刚才谁在那儿？","Who was there?",
            "奇怪，刚才这边明明有只猫。","Odd. There was a cat here a second ago.",
            "在失落喵星，用猫眼望远镜看清配对门。\n穿过这扇门，在对端用望远镜\n完整看回原来的门。",
            "On Lost Cat Planet, use the scope to get a clear\nview of the paired portal. Go through it and use\nthe scope again to see the original portal.")
    };

    const int awardPageSize=5;
    static readonly int[] medalOrder={1,6,10,11,18,14,7,8,16,19,9,17,20,2,13,21,12,15,22,3,23,24,4,5};
    readonly int[] awardRows=new int[medalOrder.Length];
    int awardCursor,awardTab,awardTier,awardState,displayedMedals,publicCount,discoveredCount;

    string AwardTitle(int id)=>Tr(medalBook[id].cn,medalBook[id].en);
    string MedalGroup(int group)=>group switch{
        1=>Tr("冒险探索","Exploration"),2=>Tr("战斗技巧","Combat"),
        3=>Tr("技能装备","Skills & gear"),4=>Tr("首领挑战","Boss fights"),
        5=>Tr("隐藏发现","Discoveries"),_=>Tr("全部","All")
    };
    string MedalTier(int tier)=>tier switch{
        1=>Tr("入门","Easy"),2=>Tr("进阶","Medium"),3=>Tr("高难度","Hard"),_=>Tr("全部难度","Any difficulty")
    };
    static int MedalColor(int tier)=>tier==1?0x6CE5BC:tier==2?0x83BAFF:tier==3?0xFFA087:Grey;
    string MedalStatus(int state)=>state==1?Tr("已解锁","Unlocked"):state==2?Tr("未解锁","Locked"):Tr("全部状态","Any status");

    // Do not expose an undiscovered entry through a filter, page count or placeholder.
    void FilterAwards(){
        displayedMedals=publicCount=discoveredCount=0;
        foreach(int id in medalOrder){
            var m=medalBook[id];bool earned=AwardEarned(id);
            if(m.group==5){
                if(!earned)continue;
                discoveredCount++;
            }else if(earned)publicCount++;
            if(awardTab!=0&&awardTab!=m.group)continue;
            if(awardTier!=0&&awardTier!=m.tier)continue;
            if(awardState!=0&&earned!=(awardState==1))continue;
            awardRows[displayedMedals++]=id;
        }
        awardCursor=Clamp(awardCursor,0,Max(0,displayedMedals-1));
    }
    void ResetAwardPanel(){
        awardTab=awardTier=awardState=awardCursor=0;
        FilterAwards();
    }
    void SelectAward(int id){
        ResetAwardPanel();
        for(int i=0;i<displayedMedals;i++)if(awardRows[i]==id){awardCursor=i;return;}
    }
    void AwardInput(){
        if(Down(KeyCode.Escape)){Play("选中");Switch("menu");return;}
        int tabs=discoveredCount==0?5:6;
        if(Down(KeyCode.Tab))awardTab=(awardTab+1)%tabs;
        else if(Down(KeyCode.R))awardTier=(awardTier+1)%4;
        else if(Down(KeyCode.T))awardState=(awardState+1)%3;
        else if(Down(KeyCode.Backspace)||displayedMedals==0&&Click){ResetAwardPanel();Play("选中");return;}
        else if(pointerKey>=KeyCode.F1&&pointerKey<KeyCode.F1+tabs)awardTab=pointerKey-KeyCode.F1;
        else{
            if(displayedMedals==0)return;
            int page=awardCursor/awardPageSize,pages=(displayedMedals+awardPageSize-1)/awardPageSize;
            float wheel=Input.mouseScrollDelta.y;
            int dir=Horiz!=0?Horiz:wheel<0?1:wheel>0?-1:0;
            if(Vert!=0)awardCursor=(awardCursor+Vert+displayedMedals)%displayedMedals;
            else if(dir!=0&&pages>1)
                awardCursor=Min(displayedMedals-1,(page+dir+pages)%pages*awardPageSize+awardCursor%awardPageSize);
            else{
                int row=pointerKey-KeyCode.Alpha1;
                if(row<0||row>=awardPageSize||page*awardPageSize+row>=displayedMedals)return;
                awardCursor=page*awardPageSize+row;
            }
            Play("选中");return;
        }
        awardCursor=0;FilterAwards();Play("选中");
    }

    // Original preview art, top-left aligned in six columns of 192 px cells.
    static readonly int[] medalWidth={0,170,56,24,64,64,64,160,51,48,109,80,122,121,76,152,64,80,131,143,138,139,170,64,26,144,144,144,80,16,144};
    static readonly int[] medalHeight={0,161,64,22,64,64,64,120,73,56,87,72,69,74,57,75,64,80,98,100,130,120,119,64,34,144,144,144,80,16,144};
    static readonly Sprite[] medalSprites=new Sprite[medalWidth.Length];
    static Texture2D medalAtlas;
    void MedalIcon(int id,float x,float y,float w,float h,float alpha=1){
        int mw=medalWidth[id],mh=medalHeight[id];
        if(!medalSprites[id]){
            if(!medalAtlas)medalAtlas=Resources.Load<Texture2D>("MoonControls/JourneyMedals");
            if(!medalAtlas)return;
            int i=id-1;
            var rect=new Rect(i%6*192,medalAtlas.height-i/6*192-mh,mw,mh);
            medalSprites[id]=Sprite.Create(medalAtlas,rect,Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
        }
        float scale=Min(w/mw,h/mh);
        layer.Stamp(medalSprites[id],x,y,scale,scale,new Color(1,1,1,alpha));
    }
    void MedalButton(string id,string label,float x,float y,float w,KeyCode key,bool active=false,int color=Paper){
        Hit(id,x,y,w,43,key);
        string state=State(id,active);
        Ui("action_"+state,x,y,w,43);
        Text(label,x+9,y+(state=="down"?1:-2),w-18,43,18,active?Gold:color,-1,true);
    }
    void Awards(){
        FilterAwards();
        Frame(Tr("旅程成就","Achievements"),58,52,1164,586);
        MedalIcon(25,126,112,49,49);
        Text(Tr("公开成就","Public goals"),161,89,135,45,21,Paper,0,true);
        Text(publicCount+" / 20",302,89,100,45,24,Gold,-1,true);
        for(int j=0;j<20;j++){
            int x=424+j*19;
            RectFill(x,106,15,12,j<publicCount?0x38B7AD:0x53748C,j<publicCount?1:.5f);
            RectFill(x,106,15,4,j<publicCount?Aqua:0x6D91AD,j<publicCount?1:.5f);
        }
        Text((publicCount*5)+"%",812,89,75,45,21,Aqua,0,true);
        if(discoveredCount>0)Text(Tr("隐藏发现  ","Found  ")+discoveredCount,887,90,158,43,18,Gold,-1,true);
        Tool("awardLang","mini_globe",1060,87,KeyCode.L);
        Tool("back","mini_close",1120,87,KeyCode.Escape);
        int tabs=discoveredCount>0?6:5;
        float step=750f/tabs;
        for(int i=0;i<tabs;i++)MedalButton("group"+i,MedalGroup(i),99+step*i,145,step-5,KeyCode.F1+i,awardTab==i);
        MedalButton("tier","R   "+MedalTier(awardTier),863,145,157,KeyCode.R,false,MedalColor(awardTier));
        MedalButton("status","T   "+MedalStatus(awardState),1025,145,156,KeyCode.T,false,awardState==1?Aqua:Grey);
        if(displayedMedals==0){
            MedalIcon(30,640,316,78,78,.66f);
            Text(Tr("没有符合筛选条件的成就","No achievements match these filters"),310,365,660,44,24,Grey,-1,true);
            MedalButton("resetAwards",Tr("清除筛选","Clear filters"),533,429,214,KeyCode.Backspace,true);
        }else{
            int start=awardCursor/awardPageSize*awardPageSize;
            for(int i=start;i<Min(start+awardPageSize,displayedMedals);i++)MedalRow(i,i-start);
            int pages=(displayedMedals+awardPageSize-1)/awardPageSize;
            if(pages>1){
                MedalButton("prevAwards",Tr("上一页","Previous"),100,560,136,KeyCode.LeftArrow);
                MedalButton("nextAwards",Tr("下一页","Next"),514,560,136,KeyCode.RightArrow);
            }
            Text((start/awardPageSize+1)+"   /   "+pages,243,560,264,38,20,Grey,-1,true);
            MedalDetail(awardRows[awardCursor]);
        }
        if(noticeTime<=0)Text(Tr("↑ ↓  选择       ← →  翻页       Tab  分组       R  难度       T  状态       L  语言       Esc  返回",
            "↑ ↓  Select       ← →  Page       Tab  Category       R  Difficulty       T  Status       L  Language       Esc  Back"),74,645,1132,43,18,Grey,-1,true);
    }

    void MedalRow(int index,int row){
        int id=awardRows[index],y=201+row*71;
        bool earned=AwardEarned(id),known=earned||AwardKnown(id),selected=index==awardCursor;
        var m=medalBook[id];
        string hit="medal"+id;
        Hit(hit,99,y,552,65,KeyCode.Alpha1+row);
        bool hover=hoverId==hit;
        Ui(selected?"slot_gold":hover?"slot_jade":"slot_blue",99,y,552,65);
        if(selected||hover)MoonHalo(248,y+32,202,38,selected?0xf4a849:0x63caba,.17f);
        MedalIcon(known?id:26,144,y+32,55,47,earned?1:known?.72f:.46f);
        RectFill(181,y+14,1,37,selected?Gold:Grey,.43f);
        Text(known?AwardTitle(id):Tr("前方的挑战","Challenge ahead"),198,y+4,278,33,22,earned?Gold:known?Paper:Grey,0,true);
        Text(MedalGroup(m.group),199,y+34,245,24,16,Grey);
        Text(MedalTier(m.tier),483,y,91,64,17,MedalColor(m.tier),-1,true);
        if(earned)MedalIcon(27,610,y+32,32,32);
        else if(known)MedalIcon(26,610,y+32,26,26,.74f);
        else Text("?",592,y,36,63,22,Grey,-1,true);
    }

    void MedalDetail(int id){
        bool earned=AwardEarned(id),known=earned||AwardKnown(id);
        var m=medalBook[id];
        const int cx=925,left=690,width=470;
        Ui(earned?"slot_gold":"slot_blue",668,201,513,401);
        Text(MedalGroup(m.group),left+3,217,167,32,18,Grey,0,true);
        Text(MedalTier(m.tier),995,217,162,32,18,MedalColor(m.tier),1,true);
        MoonHalo(cx,294,174,111,known?m.halo:0x34618C,.62f);
        MoonHalo(cx,298,106,76,earned?Gold:Aqua,.17f);
        if(earned){
            float twinkle=lowFX?0:Sin(Time.unscaledTime*2.3f);
            MoonSpark(cx-103,278,9+twinkle*2,Gold,.88f);
            MoonSpark(cx+108,316,8-twinkle*2,Aqua,.83f);
            MoonSpark(cx+91,250,4+twinkle,Paper,.85f);
            MoonSpark(cx-92,333,5-twinkle,Paper,.77f);
        }
        MedalIcon(known?id:26,cx,290,156,116,earned?1:known?.88f:.58f);
        Text(known?AwardTitle(id):Tr("前方的挑战","Challenge ahead"),left,351,width,40,28,earned?Gold:Paper,-1,true);
        Text(known?Tr(m.quote,m.quoteEn):Tr("更远的地方，还有新的爪印。","A fresh trail of paw prints lies ahead."),
            left,391,width,31,18,known?Gold:Grey,-1);
        Rule(left+8,431,width-16);
        if(known){
            string[] lines=english?m.goalEn:m.goal;
            for(int i=0;i<lines.Length;i++)
                Text(lines[i],left,492-lines.Length*13+i*26,width,26,english?18:19,Paper,-1);
        }else{
            Text(Tr("继续冒险，遇见这项挑战后就能查看线索。","Keep exploring to reveal this challenge."),left,470,width,44,19,Grey,-1);
        }
        Rule(left+8,551,width-16);
        string record=known?MedalRecord(id):"";
        Text(MedalStatus(earned?1:2),left+2,556,record.Length>0?106:width-4,35,18,earned?Aqua:Grey,record.Length>0?0:-1,true);
        Text(record,left+115,556,width-117,35,17,Gold,1,true);
    }
    string MedalRecord(int id){
        int n=AwardProgress(id);
        switch(id){
            case 3:
                if(n==0)return "";
                string stages="";
                for(int i=0;i<5;i++)if((n&(1<<i))!=0)stages+=(stages==""?"":" · ")+(i+1);
                return Tr("无伤通关    ","Untouched in    ")+stages;
            case 7:return Tr("交谈关卡    ","Stages visited    ")+n+" / 3";
            case 15:return Tr("单次变身最多    ","Best in one form    ")+n+" / 3";
            case 19:return Tr("单次破盾最多    ","Best in one opening    ")+n+(n<=2?" / 2":Tr(" 招"," hits"));
            case 21:return Tr("单战最佳    ","Best fight    ")+
                ((n&1)!=0?Tr("左","Left"):"—")+"   /   "+((n&2)!=0?Tr("右","Right"):"—");
            case 22:
                if(n==0)return "";
                string gems="";
                if((n&1)!=0)gems=Tr("青菱","Cyan");
                if((n&2)!=0)gems+=(gems==""?"":" · ")+Tr("琥珀","Amber");
                if((n&8)!=0)gems+=(gems==""?"":" · ")+Tr("紫晶","Purple");
                return gems;
            default:return "";
        }
    }

    void DrawAwardToast(int id,int extra,float age){
        if(id<=0||id>=medalBook.Length||!AwardEarned(id))return;
        float alpha=Clamp01(Min(age/.18f,(2.6f-age)/.32f));
        if(alpha<=0)return;
        float x=32-(lowFX?0:32*(1-alpha)*(1-alpha));
        const float y=94;
        RectFill(x+5,y+4,327,70,0x07172E,.92f*alpha);
        Ui("slot_gold",x,y,337,78,alpha);
        MoonHalo(x+44,y+39,46,39,medalBook[id].halo,alpha*.6f);
        MedalIcon(id,x+44,y+39,56,53,alpha);
        if(!lowFX)MoonSpark(x+68,y+18,6,Gold,alpha);
        layer.Text(Tr("解锁成就","Achievement unlocked"),x+88,y+8,227,26,16,Col(Aqua,alpha),0,true);
        layer.Text(AwardTitle(id)+(extra>0?"   +"+extra:""),x+88,y+32,229,36,22,Col(Gold,alpha),0,true);
    }
}
}
