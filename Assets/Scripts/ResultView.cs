using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class Adventure {
    void Overlay(){
        switch(g.page){
            case Page.Store: Veil();Shop();break;
            case Page.Gift: case Page.Share: Ending(g.page==Page.Share);break;
            case Page.Branch: StoryChoice();break;
            case Page.Confirm:
                MoonArtBackdrop("Entrust");Veil();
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
            MoonHalo(640,253,138,57,0xe5776f,.16f);
            MoonHalo(640,286,53,6,0x080d23,.75f);
            Ui("hajimi",602,214,76,72);
            Text(PlayText(g.lastCause),340,288,600,39,22,Red,-1,true);
        }else{
            float t=lowFX?0:Time.unscaledTime;
            MoonHalo(640,259,277,78,0xe78b3e,.115f);
            for(int i=0;i<21;i++){
                float angle=i*PI/10;
                MoonSpark(640+Sin(angle)*(130+i%3*17),255+Cos(angle)*(46+i%2*11),
                    (1.8f+i%4)*.75f,0xffe8a4,.27f+.15f*Sin(1.8f*t+i));
            }
            Ui("cloud",348,245,134,38,.68f);Ui("cloud",798,245,134,38,.68f);
            for(int i=0;i<3;i++){
                int size=i==1?90:72,x=540+100*i,y=i==1?208:231;
                bool lit=i<g.Stars;
                if(lit)MoonHalo(x,y+size/2,size*.93f,size*.82f,0xffb44c,i==1?.31f:.2f);
                Ui("mini_star",x-size/2,y,size,size,lit?1:.25f);
                if(!lit)continue;
                float pulse=Pow(.5f+.5f*Cos(1.95f*t-i*1.42f),6);
                float u=x-size*.168f,v=y+size*.315f;
                MoonHalo(u,v,20,20,0xfffab8,.2f+.45f*pulse);
                MoonSpark(u,v,7+6*pulse,0xfffde7,.65f+.35f*pulse);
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
        MoonHalo(x+101,396,97,26,0xffb96e,.074f);
        MoonMark("thread",x+101,375,158,4,0xdca463,.4f);
        Text(label,x+12,341,178,34,20,Grey,-1);
        Text(value.ToString(),x+12,373,178,39,26,Gold,-1,true);
    }
    void StoryChoice(){
        MoonArtBackdrop("Entrust");
        Ui("nightfall",640-layer.Width/2,426,layer.Width,294);
        Ui("frame_gold",142,458,996,143);
        Ui("slot_blue",158,474,964,109);
        Ui("ribbon",187,435,292,63);
        Text(Tr("圆头猫","Roundhead Cat"),220,437,226,52,24,Paper,-1,true);
        Text(Tr("我守了这么久，现在可以交给我了吗？","I've kept watch for so long. Will you leave the shards with me?"),
            206,497,861,38,24,Paper,0,true);
        Text(Tr("九命碎片    ","Shards    ")+g.r.Count+" / 9      ·      "+Clock(g.time),207,538,854,35,19,Aqua);
        MoonHalo(937,554,120,24,0x44bed4,.11f);
        Ui("ripple",833,536,208,35,.85f);
        Option(0,Tr("带着八片去找核心","Find the core"),282,620,338,66,"mini_flag");
        Option(1,Tr("交托八片","Entrust all eight"),660,620,338,66,"mini_gem");
    }
}
}
