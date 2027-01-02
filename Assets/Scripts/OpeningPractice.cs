using System;
using System.Linq;
using System.Collections.Generic;
using static System.Math;
using static Paws.Motor;

namespace Paws {
// All actors share the room and its collision geometry. Only the active
// section advances. The training allowance never enters the saved run.
public sealed partial class Game {
    static readonly int[] PracticeAmounts={0,15,20,30,25,35};
    static readonly float[] LessonLengths={0,32.75f,24.5f,28,22.15f,23.55f};
    public int PracticeEnergy=>PracticeAmounts[L];
    public bool IsPractice=>practiceRun!=null;
    public bool HasLesson {get;private set;}
    public float LessonDX {get;private set;}
    public float LessonDY {get;private set;}
    public float LessonX(float x)=>x+LessonDX;
    public float LessonY(float y)=>y+LessonDY;
    public float LocalX=>p.x-LessonDX;
    public float LocalY=>p.y-LessonDY;
    public float PracticeExitX {get;private set;}
    public float PracticeExitY {get;private set;}
    public float PracticeReset {get;private set;}
    public float LessonElapsed {get;private set;}
    public float PracticeRefill {get;private set;}
    public float PracticeHint {get;private set;}=1;
    public float PracticeX {get;private set;}
    public float PracticeY {get;private set;}
    float responseTime;
    string responseCN,responseEN;
    Run practiceRun;
    public readonly List<Tile> LessonTiles=new List<Tile>();
    internal List<Foe> inactiveFoes=new List<Foe>();
    internal List<Device> inactiveDevices=new List<Device>();
    public IEnumerable<Device> MapDevices=>devices.Concat(inactiveDevices);
    public IEnumerable<Foe> MapFoes=>foes.Concat(inactiveFoes);

    void ClearLesson(){
        practiceRun=null;HasLesson=false;LessonElapsed=0;
        LessonTiles.Clear();inactiveDevices.Clear();inactiveFoes.Clear();
        PracticeReset=PracticeRefill=responseTime=0;PracticeHint=1;
    }
    public bool StartLesson(){
        if(HasLesson||b!=null||page!=Page.Play||p.floor==null)return false;
        var entry=p.floor;
        PracticeExitX=L==1?ax+LessonLengths[L]:ax;
        PracticeExitY=ay;
        LessonDX=PracticeExitX-LessonLengths[L];
        LessonDY=ay-(L==4?3.7f:0);
        // Keep the issued Run reference untouched, including its skill timers.
        var saved=r;
        practiceRun=new Run{
            level=L,seed=saved.seed,mask=saved.mask,hp=saved.hp,coins=saved.coins,
            unlocked=saved.unlocked,energy=PracticeEnergy,total=saved.total,
            set=(int[])saved.set.Clone(),quality=(int[])saved.quality.Clone(),stars=(int[])saved.stars.Clone()
        };
        HasLesson=true;
        introGuide=null;
        devices.RemoveAll(d=>d.key=="guide"||L==1&&d.key=="yarn");
        foes.RemoveAll(f=>f.data.tutorial&&!f.data.official);
        (devices,inactiveDevices)=(inactiveDevices,devices);
        (foes,inactiveFoes)=(inactiveFoes,foes);
        void Deck(float start,float end,float y,string kind="",float thickness=.4f){
            float x=LessonX(start),x2=Min(entry.x,LessonX(end));
            if(x2<=x+.0001f)return;
            var tile=new Tile{id="lesson-"+L+"-"+LessonTiles.Count,label=kind,x=x,x2=x2,y=LessonY(y),h=thickness,
                one=kind=="ledge",noDrop=kind=="ledge"};
            LessonTiles.Add(tile);tiles.Add(tile);
            left=Min(left,x);top=Max(top,tile.y);bottom=Min(bottom,tile.y);
        }
        // The market already has the exact platforms. For levels 2-5 the last
        // deck ends flush with the first authored surface, never on top of it.
        switch(L){
            case 2:
                Deck(-4,6.4f,0);Deck(9.85f,20.25f,0);Deck(20.25f,22.9f,-1.65f);Deck(22.9f,24.5f,0);
                Deck(8.125f-193f/68,8.125f+193f/68,5.26f,"roof",4.38f);
                break;
            case 3:
                Deck(-3.6f,3.35f,1.05f);Deck(3.35f,23,0);Deck(26,28,0);
                break;
            case 4:
                Deck(-4,5.5f,0);Deck(18,22.15f,3.7f,"ledge");
                break;
            case 5:
                Deck(-3.45f,2.55f,0);Deck(4.55f,9.65f,3.6f,"ledge");
                Deck(11.3f,16.4f,4.5f,"ledge");Deck(18.3f,23.55f,0);
                break;
        }
        ax=LessonX(L==5?-.35f:0);ay=LessonY(L==3?1.05f:0);
        p.Place(ax,ay,Ground(tiles,ax,ay));invul=0;
        PracticeX=ax;PracticeY=ay;
        devices.Add(new Device(new Node{id="lesson-guide",kind="角色",name="哈基米德",
            x=LessonX(L==1?2.63f:L==5?-1.46f:1.62f),y=ay}));
        switch(L){
            case 1:SetupMarket();break;
            case 2:SetupForest();break;
            case 3:
                var mainPipes=pipes.ToArray();
                SetupWorks();pipes.AddRange(mainPipes);break;
            case 5:SetupPlanet();break;
        }
        // This per-run map is also used by the map screen. Never mutate the
        // source template, since another run could load it again.
        map=new Map{name=map.name,level=map.level,fromScene=map.fromScene,decor=map.decor,
            tiles=tiles.ToArray(),actors=MapDevices.Select(d=>d.a).Concat(MapFoes.Select(f=>f.data)).ToArray()};
        return true;
    }
    int nextPracticeCat;
    Foe PracticeCat(float x,float y,int hp=3,int type=0){
        x=LessonX(x);y=LessonY(y);
        var data=new Node{id="target-"+L+"-"+nextPracticeCat++,name="练习猫",kind="敌人",x=x,y=y,type=type,tutorial=true};
        var f=new Foe{data=data,x=x,y=y,hp=hp,max=hp};
        foes.Add(f);return f;
    }
    public void FinishLesson(){
        if(!IsPractice)return;
        (devices,inactiveDevices)=(inactiveDevices,devices);
        (foes,inactiveFoes)=(inactiveFoes,foes);
        practiceRun=null;
        ax=PracticeExitX;ay=PracticeExitY;
        LessonElapsed=sceneTime;
        // The camera, motor, floor, horizontal motion and room never change.
        // End only borrowed actions and effects, preserving a jump in progress.
        if(act=="dash"||act=="roll")p.vx=Motor.Clamp(p.vx,-5,5);
        trip=null;transitionReset();visualTime=0;
        struck.Clear();cues.Clear();ClearShopInput();
        claws=0;slide=comboTimer=remaining=0;
    }
    void Checkpoint(float x,float y){PracticeX=LessonX(x);PracticeY=LessonY(y);}
    void Retry(string cn,string en){
        if(PracticeReset>0)return;
        PracticeReset=.6f;responseTime=1.55f;responseCN=cn;responseEN=en;
        Fx("pit",p.x,p.y);PracticeHint=0;
    }
    void Praise(string cn,string en){
        if(PracticeReset>0)return;
        responseTime=1.02f;responseCN=cn;responseEN=en;Sfx("技能就绪");
    }
    void RefillPractice(){
        r.energy=PracticeEnergy;
        Array.Clear(r.cd,0,r.cd.Length);
        PracticeRefill=.52f;
    }
    void RestartPracticeStep(){
        p=new Motor();
        p.Place(PracticeX,PracticeY,Ground(tiles,PracticeX,PracticeY));
        act="";remaining=actTime=glide=rollCD=pushCD=invul=stun=boost=0;
        combo=claws=vineMotion=0;comboTimer=slide=wuPushBuffer=nextClaw=0;
        struck.Clear();cues.Clear();toast=0;
        RefillPractice();
        switch(L){
            case 1:ResetMarket();break;
            case 2:ResetForest();break;
            case 3:ResetWorks();break;
            case 5:ResetPlanet();break;
        }
        Fx("return",p.x,p.y);Sfx("回复");version++;
    }
    public string CourseTip(bool en){
        if(responseTime>0)return en?responseEN:responseCN;
        switch(L){
            case 1:return MarketTip(en);
            case 2:return ForestTip(en);
            case 3:return WorksTip(en);
            case 4:return CityTip(en);
            default:return PlanetTip(en);
        }
    }
    public bool StepPractice(Keys k){
        if(!IsPractice||page!=Page.Play)return false;
        visualTime+=Dt;sceneTime+=Dt;
        while(cues.Count>0&&visualTime-cues[0].at>2.4f)cues.RemoveAt(0);
        PracticeRefill=Max(0,PracticeRefill-Dt);responseTime-=Dt;
        if(PracticeReset>0){
            PracticeReset=Max(0,PracticeReset-Dt);
            if(PracticeReset<.0001f){PracticeReset=0;RestartPracticeStep();}
            return false;
        }
        if(PracticeHint<1||Abs(p.x-ax)>.6f||k.skill>0||k.jump||k.roll||k.claw||k.push)
            PracticeHint=Max(0,PracticeHint-Dt*3.5f);
        k.super=false;
        toast-=Dt;invul-=Dt;rollCD-=Dt;pushCD-=Dt;boost-=Dt;
        for(int i=0;i<4;i++)r.cd[i]=Max(0,r.cd[i]-Dt);
        if(L==1&&BeforeMarket(k)||L==2&&BeforeForest(k)||L==3&&BeforeWorks(k)||L==5&&BeforePlanet(k))return false;
        if(k.use&&Closest()?.key=="guide"){Use();return false;}
        bool fold=L==4&&glide>0&&k.skill==3;
        Player(k);Enemies();
        if(p.x<left+Radius){p.x=left+Radius;p.vx=0;}
        switch(L){
            case 1:StepMarket(k);break;
            case 2:StepForest(k);break;
            case 3:StepWorks(k);break;
            case 4:StepCity(fold);break;
            case 5:StepPlanet(k);break;
        }
        if(PracticeReset>0||RidingPipe||transit!=null)return false;
        if(InvalidPosition()||LocalY<(L==2?-2.13f:-.48f)){
            Retry("回到脚印，再试一次！","Try again from your paw print!");return false;
        }
        if(p.floor!=null&&act==""&&glide<=0&&r.energy<PracticeEnergy)RefillPractice();
        return p.x>=PracticeExitX&&p.y>=PracticeExitY-.05f&&
            (L!=3||WorksComplete)&&(L!=5||PlanetComplete);
    }
}
}
