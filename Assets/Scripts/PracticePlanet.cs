using static System.Math;
using static Paws.Motor;

namespace Paws {
public sealed partial class Game {
    Foe planetLeft,planetRight;
    Device blueEntry,blueExit,goldEntry,goldExit;
    float planetRestore;
    bool pastBlue,planetRepelled,planetHit;
    public bool PlanetComplete {get;private set;}
    public bool AwaitingHiss=>IsPractice&&pastBlue&&!planetRepelled&&!PlanetComplete&&p.floor!=null&&Abs(LocalY-3.6f)<.1f;
    void SetupPlanet(){
        pastBlue=PlanetComplete=false;
        Device Gate(string id,string mate,string name,float x,float y,float tx,float ty){
            var gate=new Device(new Node{id=id,link=mate,kind="传送",name=name,
                x=LessonX(x),y=LessonY(y),tx=LessonX(tx),ty=LessonY(ty)});
            devices.Add(gate);return gate;
        }
        blueEntry=Gate("lesson-blue1","lesson-blue2","TP1",1.72f,0,7.1f,3.6f);
        blueExit=Gate("lesson-blue2","lesson-blue1","TP1",7.1f,3.6f,1.72f,0);
        goldEntry=Gate("lesson-gold1","lesson-gold2","TP2",15.15f,4.5f,19.95f,0);
        goldExit=Gate("lesson-gold2","lesson-gold1","TP2",19.95f,0,15.15f,4.5f);
        RestorePair();
    }
    void RestorePair(){
        if(planetLeft!=null)foes.Remove(planetLeft);
        if(planetRight!=null)foes.Remove(planetRight);
        planetLeft=PracticeCat(5.36f,3.6f);planetLeft.face=1;
        planetRight=PracticeCat(8.84f,3.6f);planetRight.face=-1;
        planetRestore=0;planetRepelled=planetHit=false;
    }
    void ResetPlanet(){
        transit=null;warp=0;
        if(!PlanetComplete&&PracticeX<=LessonX(9.65f))RestorePair();
    }
    internal bool LessonGate(Device d)=>d!=null&&(d==blueEntry||d==blueExit||d==goldEntry||d==goldExit);
    internal Device PlanetPortal(){
        if(!IsPractice||L!=5||p.floor==null||PracticeReset>0||transit!=null)return null;
        foreach(var d in devices)if(LessonGate(d)&&Abs(p.y-d.y)<.16f&&Abs(p.x-d.x)<1.63f)return d;
        return null;
    }
    bool BeforePlanet(Keys k){
        foreach(var d in devices)if(LessonGate(d))d.cd=Max(0,d.cd-Dt);
        if(transit!=null){
            warp-=Dt;
            if(warp<=0){
                var d=transit;transit=null;
                var a=d.a;
                p.Place(a.tx,a.ty,Ground(tiles,a.tx,a.ty));p.face=d.x<a.tx?1:-1;
                Fx("arrive",p.x,p.y,p.face);
                if(d==blueEntry||d==blueExit){
                    pastBlue=d==blueEntry;
                    RestorePair();
                }
                if(d==goldEntry||d==goldExit){
                    PlanetComplete=d==goldEntry;
                    if(PlanetComplete)Praise("传送成功，沿着平台向右走","Follow the platform to the right!");
                }
                Checkpoint(LocalX,LocalY);
            }
            return true;
        }
        if(!k.use||act!="")return false;
        var source=PlanetPortal();
        if(source==null)return false;
        if(source.cd>0){Tell("冷却中",.4f);return true;}
        transit=source;warp=.25f;glide=0;ClearShopInput();
        foreach(var d in devices)if(d==source||d.a.id==source.a.link)d.cd=1.5f;
        Fx("depart",p.x,p.y,p.face);Sfx("传送门");
        return true;
    }
    void StepPlanet(Keys k){
        if(!pastBlue&&LocalX>4.05f){
            Retry("蓝门前按 E，先到上层","Press E at the blue portal.");return;
        }
        if(!PlanetComplete&&LocalX>17.6f){
            Retry("到金色 2 号门前按 E","Press E at the gold portal.");return;
        }
        if(pastBlue&&!PlanetComplete&&p.floor!=null&&Abs(LocalY-4.5f)<.1f&&PracticeX<LessonX(11.3f))Checkpoint(14.86f,4.5f);
        if(planetRepelled)return;
        // Real combat impulse and real gravity remove both targets. A lone hit
        // or a different attack must not count as a simultaneous hiss.
        if(act=="hiss"&&p.floor!=null&&LocalX>5.36f&&LocalX<8.84f&&Abs(LocalY-3.6f)<.1f
            &&planetLeft.push<0&&planetRight.push>0)planetHit=true;
        if(planetHit&&planetLeft.y<LessonY(3.1f)&&planetRight.y<LessonY(3.1f)){
            planetRepelled=true;planetRestore=0;
            Praise("两只一起推下去了！","Both cats knocked off!");
        }else if(!planetHit&&(planetLeft.hp<planetLeft.max||planetRight.hp<planetRight.max||
                 planetLeft.pushed||planetRight.pushed)){
            if(planetRestore<=0)planetRestore=.65f;
            if((planetRestore-=Dt)<=0)RestorePair();
        }
    }
    public string PlanetTip(bool en){
        if(transit!=null)return en?"Watch the other end.":"看好另一端的落点";
        if(PlanetComplete)return en?"Follow the platform right.":"沿着平台向右走";
        if(!pastBlue)return LocalX<.09f?(en?"Approach the blue portal. Hold E to look.":"靠近蓝门，在猫眼镜旁长按 E 观察"):
            (en?"Tap E to enter blue portal 1.":"点按 E 穿过蓝色 1 号门");
        if(LocalX<10.2f&&!planetRepelled)return en?"Press 4 between the cats to hiss.":"站在两只猫中间，按 4 哈气推落";
        if(LocalX<11.3f)return en?"Jump from the edge to the right.":"靠近右边缘，按空格跳上右台";
        return en?"Tap E at gold portal 2.":"到金色 2 号门前，点按 E 传送";
    }
}
public sealed partial class WorldView {
    void PracticePlanetView(){
        if(g.transit==null&&g.AwaitingHiss)
            Tag(g.LessonX(7.1f),g.LessonY(5.92f),"4  哈气",Gold);
    }
}
}
