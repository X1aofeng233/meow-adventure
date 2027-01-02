using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class Adventure {
    void BeginPractice(){
        if(replaying||!g.StartLesson())return;
        held=default;accumulator=0;levelVersion=-1;
        ResetSound();
    }
    void EndPractice(){
        if(!g.IsPractice)return;
        CancelScope();
        g.FinishLesson();
        held=default;waitForClawRelease=true;
        pointerKey=KeyCode.None;pressedId=hoverId=null;
        details=false;hudPin=null;meterTarget=null;meterVisible=false;
        ResetSound();
    }
    string PracticeTip(){
        switch(g.L){
            case 2:return Tr("桥洞低，贴着爪印冲过去！","Stay low. Dash along the paw prints!");
            case 3:return Tr("先震晕挡路的，再让工帽猫帮忙。","Stun the guard. Let the worker help!");
            case 4:return Tr("看准对岸，展开翅膀往右上飞！","Spread your wings. Fly up and right!");
            case 5:return Tr("穿蓝门，落地就哈气！","Go through the blue gate, then hiss!");
            default:return Tr("顺着小爪印，跳上条纹棚吧！","Follow the paws up to the awning!");
        }
    }
    void PracticeHeader(){
        meterVisible=false;hudFoe=null;meterTarget=null;
        const float x=490,y=16;
        Ui("slot_blue",x,y,300,56,.96f);
        Ui("badge_paw",x+13,y+12,32,32);
        string energy=g.r.energy+" / "+g.PracticeEnergy;
        string state=g.PracticeReset>0?Tr("回到脚印","Returning"):
            g.PracticeRefill>0?Tr("能量已补足","Refilled"):Tr("仅本区","Practice only");
        HudLabel(Tr("练习能量","Training")+"   "+energy,x+55,y+4,210,26,18,HudMint);
        HudLabel(state+"  ·  "+Tr("不计时","Timer paused"),x+55,y+29,227,21,14,HudWhite);
        bool welcome=g.PracticeHint>.5f;
        float a=.35f+.65f*Abs(2*g.PracticeHint-1);
        if(!g.RidingPipe){
            string msg=welcome?PracticeTip():g.CourseTip(english);
            Ui("slot_blue",394,78,472,43,a*.92f);
            if(welcome)Picture("guide",406,80,37,37,a);
            else Ui("badge_paw",411,86,26,26,a);
            HudLabel(msg,447,77,404,43,17,g.PracticeReset>0?HudMint:HudGold,-1,a);
        }
    }
    void PracticeMarkers(){
        if(g.RidingPipe||g.transit!=null)return;
        var v=world.Cam.WorldToViewportPoint(new Vector3(g.PracticeX,g.PracticeY,0));
        if(v.x>0&&v.x<1&&v.y>0&&v.y<1)
            Ui("badge_paw",Round(640+(v.x-.5f)*layer.Width)-12,Round(360+(.5f-v.y)*layer.Height)+1,24,24,.72f);
        if(g.PracticeReset>0)return;
        if(g.L==5&&NearbyScope() is Device lens){ScopePrompt(lens);return;}
        var d=g.PlanetPortal()??g.Closest();
        if(d==null)return;
        if(d.key=="guide")PlayPrompt("use",KeyCode.E,Tr("哈基米德 · 教学","Hajimide · Tutorial"),d);
        else if(d.key=="bell")PlayPrompt("use",KeyCode.E,Tr("拉铃","Ring bell"));
        else if(d.key=="pipe")PlayPrompt("use",KeyCode.E,g.Powered(d)?Tr("穿管","Enter pipe"):Tr("先点亮踏钮","Power the pad"));
        else if(d.key=="portal"&&d.cd<=0&&!g.AwaitingHiss)
            PlayPrompt("use",KeyCode.E,Tr("穿门 ","Travel ")+d.a.name,d);
    }
}
}
