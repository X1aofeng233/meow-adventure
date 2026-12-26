using UnityEngine;

namespace Paws {
public sealed partial class Adventure {
    void Overlay(){
        switch(g.page){
            case Page.Store: Veil();Shop();break;
            case Page.Gift: case Page.Share: Ending(g.page==Page.Share);break;
            case Page.Branch: StoryChoice();break;
            case Page.Confirm:
                Backdrop("Entrust");Veil();
                ConfirmBox(Tr("交托八片？","Entrust all eight?"),
                    Tr("交出八枚碎片后，本局冒险就会结束。","Giving up all eight shards will end this run."));
                break;
            default: StageReport(g.page==Page.Lost);break;
        }
    }
    void StageReport(bool lost){
        Veil();
        Frame(lost?Tr("九命用尽","Run ended"):Tr("守护者试炼完成","Guardian cleared"),252,104,776,498);
        Text("0"+g.L+"    "+Tr(g.map.name,HudAreas[g.L]),309,153,662,48,28,Paper,-1,true);
        if(lost){
            Ui("hajimi",602,214,76,72);
            Text(PlayText(g.lastCause),340,288,600,39,22,Red,-1,true);
        }else{
            Ui("cloud",348,245,134,38);Ui("cloud",798,245,134,38);
            for(int i=0;i<3;i++){
                int size=i==1?90:72;
                Ui("mini_star",540+100*i-size/2,i==1?208:231,size,size,i<g.Stars?1:.25f);
            }
        }
        Stat(318,Tr("击败","Enemies"),g.kills);
        Stat(532,Tr("地形击败","Trap KOs"),g.terrain);
        Stat(746,Tr("受伤","Hits"),g.hurts);
        string info=lost?Tr("重新开始将回到夜市","Retry from the night market"):
            Tr("星级奖励   +","Star bonus   +")+2*(g.Stars-1)+Tr("   鱼干币","   coins");
        Text(Clock(g.time)+"       "+info,303,430,674,38,21,Aqua,-1);
        if(lost){
            Option(0,Tr("重新开始","Retry"),336,491,285,64,"mini_repeat");
            Option(1,Tr("回到主菜单","Main Menu"),659,491,285,64,"badge_home");
        }else Option(0,Tr("下一关","Next stage"),467,491,346,64,"mini_flag");
    }
    void Stat(float x,string label,int value){
        Ui("slot_blue",x,335,202,86);
        Text(label,x+12,341,178,34,20,Grey,-1);
        Text(value.ToString(),x+12,373,178,39,26,Gold,-1,true);
    }
    void StoryChoice(){
        Backdrop("Entrust");
        Ui("frame_gold",142,458,996,143);
        Ui("slot_blue",158,474,964,109);
        Ui("ribbon",187,435,292,63);
        Text(Tr("圆头猫","Roundhead Cat"),220,437,226,52,24,Paper,-1,true);
        Text(Tr("我守了这么久，现在可以交给我了吗？","I've kept watch for so long. Will you leave the shards with me?"),
            206,497,861,38,24,Paper,0,true);
        Text(Tr("九命碎片    ","Shards    ")+g.r.Count+" / 9      ·      "+Clock(g.time),207,538,854,35,19,Aqua);
        Ui("ripple",833,536,208,35,.65f);
        Option(0,Tr("带着八片去找核心","Find the core"),282,620,338,66,"mini_flag");
        Option(1,Tr("交托八片","Entrust all eight"),660,620,338,66,"mini_gem");
    }
    void Ending(bool share){
        Backdrop(share?"Shared":"Entrust");
        // A soft dark ramp keeps the illustration visible behind live ending totals.
        for(int i=0;i<40;i++)RectFill(640-layer.Width/2,368+i*8,layer.Width,8,0x05081C,.96f*i/40);
        RectFill(640-layer.Width/2,688,layer.Width,layer.Height/2-328,0x05081C,.96f);
        Ui("ripple",349,483,144,27);Ui("ripple",787,483,144,27);
        Text(share?Tr("共享","Share"):Tr("交托","Entrust"),508,460,264,65,46,Gold,-1,true);
        string line=share?Tr("两声呼噜，点亮了两个世界。","Two purrs light up two worlds."):
            Tr("八枚碎片留在这里，夜市的灯又亮了起来。","Eight shards rest here. One by one, the lanterns glow again.");
        Text(line,147,523,986,40,23,Paper,-1,true);
        Ui("mini_gem",369,572,30,30);
        Text(Tr("累计收集   ","Collected   ")+(share?9:8)+" / 9",412,565,187,44,21,Aqua,0,true);
        Text(Tr("当前持有   ","Held   ")+g.r.Count,615,565,173,44,21,Paper,-1,true);
        Text(Clock(g.r.total),808,565,110,44,21,Paper,-1,true);
        Option(0,Tr("主菜单","Main Menu"),498,624,284,64,"badge_home");
    }
}
}
