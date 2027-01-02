using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class Game {
    // Room-local time. The existing 0.72 s walk through the gate precedes this.
    static readonly float[] lengths={0,4.08f,4.24f,4.18f,4.12f,4.34f};
    public bool Introducing {get;private set;}
    public bool EnteringBoss=>Crossing&&b==null;
    public float IntroTime {get;private set;}
    public float IntroDuration=>lengths[L];
    internal void SkipEntryGate(){if(EnteringBoss)Arrive();}
    internal void AdvanceEntrance(float dt){IntroTime=Min(IntroTime+Max(0,dt),IntroDuration);}
    internal void FinishEntrance(){
        Introducing=false;
        IntroTime=0;
        ClearShopInput();
    }
}

public sealed partial class Adventure {
    static readonly string[] roomTitles={"","第一关  ·  罐头夜市","第二关  ·  曼波森林","第三关  ·  废弃罐头工坊","第四关  ·  霓虹喵喵城","第五关  ·  失落喵星"};
    static readonly string[] roomTitlesEn={"","CH. 01   /   TIN CAN NIGHT MARKET","CH. 02   /   MAMBO FOREST","CH. 03   /   ABANDONED CANNERY","CH. 04   /   NEON CAT CITY","CH. 05   /   LOST CAT PLANET"};
    static readonly string[] taunts={"","我扑完趴会儿，不许挠！","哑弹别往回推，盾刚修好！","拿蒸汽挡我的俯冲，犯规！","谁敢给我那俩射手静音！","嘘，敲碎地上那颗就开门！"};
    static readonly string[] tauntsEn={"","Don't claw me when I flop!","Don't push that dud at my shield!","Steam mid-dive is cheating!","Who dares mute my two shooters?","Psst, smash the floor gem to get in!"};

    bool HandleEntrance(){
        if(!g.Introducing&&!g.EnteringBoss)return false;
        bool skip=Down(KeyCode.Escape)||Down(KeyCode.Space)||Down(KeyCode.Return)||Down(KeyCode.KeypadEnter);
        if(g.EnteringBoss){
            if(!skip)return false;
            g.SkipEntryGate();SampleSound();SampleEntranceAudio();
        }
        UpdateEntrance(Min(.08f,Time.unscaledDeltaTime),skip);
        return true;
    }
    void UpdateEntrance(float dt,bool skip){
        held=default;accumulator=0;details=false;
        if(!skip){
            g.AdvanceEntrance(dt);SampleEntranceAudio();
            if(g.IntroTime<g.IntroDuration)return;
        }
        EndEntranceAudio(skip);
        g.FinishEntrance();
        pressedId=hoverId=null;pointerKey=KeyCode.None;waitForClawRelease=true;
        // Force an unzoomed room render before the next simulation tick.
        levelVersion=-1;
    }
    void EntranceSkipButton(){
        const string id="skipEntrance";
        float x=640+layer.Width/2-160, y=360-layer.Height/2+18;
        Hit(id,x,y,140,42,KeyCode.Escape);
        bool over=hoverId==id;
        Ui(over?"slot_gold":"slot_blue",x,y,140,42,over?1:.86f);
        Text(Tr("跳过  Esc","Skip  Esc"),x,y-1,140,42,17,over?Gold:Paper,-1);
    }
    void EntranceHud(){
        int id=g.L;
        float t=g.IntroTime,len=g.IntroDuration;
        float Fade(float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
        float head=Fade(.26f,.46f)*(1-Fade(len-2.01f,len-1.848f));
        float op=Fade(len-3.09f,len-2.97f)*(1-Fade(len-.38f,len-.11f));
        if(head>0){
            string title=Tr(roomTitles[id],roomTitlesEn[id]);
            layer.Text(title,212,15,856,42,english?21:24,Col(0x020915,head),-1,true);
            layer.Text(title,212,13,856,42,english?21:24,Col(0xfff0cc,head),-1,true);
        }
        if(op>0){
            float y=616+13*(1-op);
            string line=Tr(taunts[id],tauntsEn[id]);
            layer.Text(line,210,y+3,860,72,english?35:42,Col(0x010719,op),-1,true);
            layer.Text(line,210,y,860,72,english?35:42,Col(0xffefd4,op),-1,true);
        }
        EntranceSkipButton();
    }
}
}
