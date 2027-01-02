using UnityEngine;

namespace Paws {
public sealed partial class Adventure {
    // A pair of short rows per page keeps the same lesson on screen when L changes language.
    // The HUD uses TextMesh without wrapping, so break at a natural pause in each language.
    readonly struct Lesson {
        public readonly string cn,cn2,en,en2;
        public Lesson(string cn,string cn2,string en,string en2){
            this.cn=cn;this.cn2=cn2;this.en=en;this.en2=en2;
        }
    }
    static readonly Lesson[][] Lessons={
        new[]{
            new Lesson("哈基米，我是哈基米德！","想找回九命碎片，就跟我来吧！",
                "Hey, Hajimi! I'm Hajimide!","Follow me to find the Nine Lives Shards!"),
            new Lesson("按 [A]、[D] 左右移动，按 [空格] 跳跃。","在空中再按一次，就能二段跳！",
                "Move with [A] and [D]. Press [Space] to jump.","Press it again in midair to double jump!"),
            new Lesson("[J] 连抓，[K] 推敌，[Shift] 闪避。","试试把敌人推下平台！",
                "Hold [J] to slash. [K] pushes and [Shift] dodges.","Try pushing enemies off ledges!"),
            new Lesson("走近按 [E] 交谈、逛店或开门。","别忘了用鱼干币购买补给和装备！",
                "Press [E] nearby to talk, shop or open doors.","Spend Fish Coins on supplies and gear!"),
            new Lesson("按 [M] 打开地图，小猫标记就是你。","再按 [M] 收起地图，迷路了按 [T] 看提示。",
                "Press [M] to check the map. The little cat is you!","Press [M] again to close it. Need a hint? Press [T]."),
            new Lesson("先往右翻过高墙，去屋顶找碎片。","打够各类敌人，就能进门挑战守护者！",
                "Head right over the wall to find the rooftop shard.","Meet each enemy quota to challenge the Guardian!")
        },
        new[]{
            new Lesson("又见面啦，哈基米！","守护者的信物能让你学会新技能。",
                "Welcome back, Hajimi!","Guardian tokens unlock new skills."),
            new Lesson("按数字键 [1] 到 [4] 使用已解锁的技能。","先试试 [1] 探爪冲刺，空中也能冲一次！",
                "Use [1] to [4] for skills you've unlocked.","Try Dash with [1]. You can dash once in midair too!"),
            new Lesson("技能会消耗能量，用完要等冷却。","能量不够？用爪子攻击敌人就能恢复！",
                "Skills cost energy and need time to cool down.","Slash enemies to regain energy!"),
            new Lesson("能量满了按 [F] 变身超级猫咪！","变身期间，使用技能不耗能量。",
                "Press [F] at full energy to become Super Cat!","Skills cost no energy while transformed."),
            new Lesson("站在箱子左边按 [K]，把箱子推下去砸敌人。","抓藤时松开左右键，按住 [W] 爬。小心尖刺！",
                "Push crates from the left with [K] to crush enemies.","Release [A] and [D], then hold [W] to climb vines. Watch for spikes!"),
            new Lesson("数到第二根藤，往左看！","拿到碎片，再往右边的塔顶走。",
                "Look left at the second vine for the shard!","Then head right to the top of the tower.")
        },
        new[]{
            new Lesson("欢迎来到工坊！站稳了按 [2]，","使出撼地掌，震晕前面的敌人。",
                "Welcome to the cannery! Press [2] on the ground","to stun enemies in front of you with Slam."),
            new Lesson("按 [E] 拉铃，引敌人踩稳踏钮。","等踏钮亮了，就能在管口按 [E] 穿过去。",
                "Press [E] to ring a bell and lure enemies onto a switch.","When it lights up, press [E] at the pipe to travel."),
            new Lesson("蒸汽烫爪，压板夹尾巴。","把敌人引过去，自己先躲开！",
                "Steam burns paws and presses squash tails.","Lure enemies into them and get clear!"),
            new Lesson("先拉一号铃接通 A 管，再找四号铃。","也能从左侧跳进井里，碎片在右上方！",
                "Ring Bell 1 for Pipe A, then Bell 4 for Pipe B.","Or jump in from the left. The shard is on the upper right!")
        },
        new[]{
            new Lesson("哈基米，你也能飞啦！","空中按 [3] 滑翔，再按一次收翅。",
                "Hajimi, you can fly now! Press [3] in midair to glide.","Press it again to fold your wings."),
            new Lesson("拉响铃铛，把敌人引到吊桶下。","再到拉环旁按 [E] 放桶，自己站远点！",
                "Ring a bell to lure enemies under a bucket.","Press [E] at the handle to drop it. Stand clear!"),
            new Lesson("留神脚下的电板和来回滚动的齿轮。","等电光熄了、齿轮滑开再过去！",
                "Watch the electric platforms and moving gears.","Cross when the sparks stop and the gears roll away!"),
            new Lesson("到双塔连廊右端按 [S] 下穿。","拿到塔底的碎片后，从 C 管离开。",
                "Press [S] to drop through the right end of the skybridge.","Grab the shard below the Twin Towers and take Pipe C."),
            new Lesson("还想找最后一枚碎片？选「带着八片去找核心」。","再到右边的虫洞按 [E]，咱们去失落喵星！",
                "Want the last shard? Keep all eight and choose “Find the core”.","Press [E] at the wormhole on the right for the Lost Cat Planet!")
        },
        new[]{
            new Lesson("最后一站了，哈基米！","被围住就按 [4]，用圆头哈气震开敌人。",
                "Last stop, Hajimi! If you're surrounded,","press [4] to use Hiss and push enemies away."),
            new Lesson("按 [E] 穿过传送门，相同编号的门彼此相通。","遇到第一堵高墙，就往上找三号门。",
                "Press [E] to travel between matching numbered portals.","At the first wall, climb up to Portal 3."),
            new Lesson("在门旁的猫眼望远镜前长按 [E]，就能看到同色的门。","松开 [E] 回到哈基米身边，走到门前再按 [E] 传送。",
                "Hold [E] at the cat-eye scope to see the matching portal.","Release [E] to look back, then press [E] at the portal to travel."),
            new Lesson("等激光熄了再跑，脉冲圈一亮就跳出去！","别忘了用三号吊桶砸右岛的精英猫。",
                "Wait out the lasers and jump clear of pulse rings!","Drop Bucket 3 on the elite on the right island."),
            new Lesson("打碎中央水晶，只有同色的星门会亮起。","从亮起的星门进舱，逐个击碎供能水晶！",
                "Break the central crystal to open the gate of the same color.","Enter the lit gates to destroy the power crystals in each cabin!"),
            new Lesson("击败外星小猫后，等核心落下，靠近按 [E] 唤醒它。","相信自己的爪子，喵！",
                "Once the core lands, stand beside it and press [E] to wake it.","Believe in your paws, meow!")
        }
    };

    void GuideInput(){
        if(Down(KeyCode.Escape))g.page=Page.Play;
        else if(Down(KeyCode.M))Switch("route");
        else if(Click){
            if(g.guideLine+1<Lessons[g.L-1].Length)g.guideLine++;
            else g.page=Page.Play;
        }else return;
        Play("选中");
    }

    void GuideRow(string line,float y){
        var glyph=PawprintType.Find("guide",line);
        if(glyph){
            float width=Mathf.Min(879,glyph.bounds.size.x);
            PawprintType.Draw(layer,glyph,286+width*.5f,y+18,879,36);
        }else Text(line,286,y,879,36,24,Paper);
    }

    void GuidePanel(){
        var pages=Lessons[g.L-1];
        var line=pages[g.guideLine];
        bool last=g.guideLine==pages.Length-1;
        // Only dialogue controls receive hits while the simulation is stopped.
        Veil(.13f);
        Ui("frame_gold",65,484,1150,211);
        Ui("slot_blue",81,500,1118,178);
        Ui("cloud",92,619,157,43,.32f);
        Picture("guide",103,519,152,133);
        Ui("ribbon",267,460,252,62);
        Text(Tr("哈基米德","Hajimide"),292,460,202,53,23,Paper,-1,true);
        Text("0"+g.L+"    "+Tr(g.map.name,HudAreas[g.L]),540,503,520,34,18,Gold,0,true);
        Text((g.guideLine+1)+" / "+pages.Length,1052,503,116,34,18,Aqua,1,true);
        GuideRow(Tr(line.cn,line.en),539);
        GuideRow(Tr(line.cn2,line.en2),575);
        Rule(286,615,880);
        GuideButton("guideMap","M",Tr("地图","Map"),286,124,KeyCode.M);
        GuideButton("guideExit","Esc",Tr("退出","Exit"),426,145,KeyCode.Escape);
        GuideButton("guideNext","E",last?Tr("结束对话","Finish"):Tr("下一句","Next"),966,204,KeyCode.E,true);
    }
    void GuideButton(string id,string key,string label,float x,float width,KeyCode code,bool focus=false){
        Hit(id,x,623,width,44,code);
        string state=State(id,focus);
        bool lit=state!="idle";
        Ui("action_"+state,x,623,width,44);
        float w=key.Length>1?54:39;
        Ui("key_idle",x+11,629,w,32);
        Text(key,x+11,627,w,32,16,Paper,-1,true);
        Text(label,x+w+13,621,width-w-26,44,18,lit?BrassInk:Paper,-1,true);
    }
}
}
