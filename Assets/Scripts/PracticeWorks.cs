using static System.Math;
using static Paws.Motor;

namespace Paws {
public sealed partial class Game {
    Foe lessonGuard,lessonWorker;
    Device lessonSteam,lessonBell,lessonPad,lessonInlet,lessonOutlet;
    float lessonRing,guardRestore;
    bool palmLanded;
    public bool WorksComplete {get;private set;}

    void SetupWorks(){
        WorksComplete=palmLanded=false;
        lessonRing=guardRestore=0;
        // A normal slam deals three damage. The guard must survive to show the stun.
        lessonGuard=PracticeCat(7,0,6);
        lessonWorker=PracticeCat(20.3f,0);
        lessonSteam=new Device(new Node{id="lesson-vapour",kind="陷阱",name="蒸汽",x=LessonX(10.9f),y=LessonY(0)}){awake=true,t=.09f};
        lessonBell=new Device(new Node{id="lesson-cord",name="铃A",x=LessonX(14.9f),y=LessonY(0),
            tx=LessonX(17.8f),ty=LessonY(0),bx=LessonX(17.8f),by=LessonY(1.97f)});
        lessonPad=new Device(new Node{id="lesson-pad",name="踏钮A",x=LessonX(17.8f),y=LessonY(0)});
        // Bind the same reciprocal pair, mesh, occlusion, ride and sound as the main stage.
        lessonInlet=new Device(new Node{id="lesson-a1",link="lesson-a2",name="管道A",kind="传送",
            x=LessonX(22.3f),y=LessonY(0),tx=LessonX(26.7f),ty=LessonY(0)});
        lessonOutlet=new Device(new Node{id="lesson-a2",link="lesson-a1",name="管道A",kind="传送",exitOnly=true,
            x=LessonX(26.7f),y=LessonY(0),tx=LessonX(22.3f),ty=LessonY(0)});
        devices.AddRange(new[]{lessonSteam,lessonBell,lessonPad,lessonInlet,lessonOutlet});
        ShowGateTravel=true;BindPipes();
    }
    void RestoreGuard(){
        foes.Remove(lessonGuard);lessonGuard=PracticeCat(7,0,6);guardRestore=0;
    }
    void RestoreWorker(){
        foes.Remove(lessonWorker);
        lessonWorker=PracticeCat(20.3f,0);
        if(lessonPad.on){lessonWorker.x=lessonPad.x;lessonWorker.y=LessonY(.19f);}
        else {lessonRing=lessonBell.cd=lessonPad.t=0;}
    }
    void ResetWorks(){
        lessonSteam.t=0;lessonSteam.phase=0;
        if(!palmLanded||PracticeX<LessonX(7.5f))RestoreGuard();
        if(!lessonPad.on)RestoreWorker();
    }
    // The outlet remains one-way after the main stage clock starts. A jump
    // back over the trench must not strand the player on the inactive bank.
    void CheckWorksReturn(){
        if(LocalX>=26||LocalX>23+Radius&&LocalY>=-.45f)return;
        var exit=lessonOutlet;
        p.Place(exit.x,exit.y,Ground(tiles,exit.x,exit.y));
        p.face=1;act="";glide=remaining=0;
        Fx("return",p.x,p.y);Sfx("回复");
    }
    bool MissedWorksPipe(){
        // The gap is open air. Falling or reaching the opposite lip without
        // riding the powered pipe returns the cat to its own bank.
        if(LocalX<22&& !WorksComplete)return false;
        bool wrongBank=WorksComplete?LocalX<=23+Radius:LocalX>=26-Radius;
        if(LocalY>=-.45f&&!wrongBank)return false;
        if(WorksComplete)Checkpoint(26.7f,0);
        else Checkpoint(lessonPad.on?21.5f:13.7f,0);
        if(WorksComplete)Retry("从右侧管口向右出发","Head right from the pipe exit.");
        else if(lessonPad.on)Retry("在左侧管口按 E，穿管到对岸","Press E at the left pipe to cross.");
        else Retry("先拉铃点亮踏钮，再穿管","Ring the bell before entering the pipe.");
        return true;
    }
    bool BeforeWorks(Keys k){
        if(RidingPipe){
            var ride=trip;
            AdvancePipe();
            if(!RidingPipe){
                transit=null;warp=0;glide=0;act="";
                if(ride.from!=lessonInlet.a||ride.to!=lessonOutlet.a||!lessonPad.on){
                    Checkpoint(lessonPad.on?21.5f:13.7f,0);
                    Retry("从左侧亮起的管口出发","Use the lit pipe on the left.");return true;
                }
                var to=ride.to;
                p.Place(to.x,to.y,Ground(tiles,to.x,to.y));
                p.face=1;WorksComplete=true;
                Checkpoint(26.7f,0);
                Praise("穿过管道，继续向右！","Through the pipe! Keep moving right.");
            }
            return true;
        }
        if(MissedWorksPipe())return true;
        if(!k.use||p.floor==null||act!="")return false;
        var d=Closest();
        if(d==lessonBell){
            if(!lessonPad.on&&lessonRing<=0){
                // The normal bell's backup circuit fires when no official enemy is near.
                // Use the worker's actual footing here instead of that fallback.
                RestoreWorker();
                lessonBell.cd=BellSeconds;lessonRing=.001f;
                Fx("pull",p.x,p.y);Fx("bell",lessonBell.a.bx,lessonBell.a.by);Sfx("铃铛引诱");
            }
            return true;
        }
        if(!WorksComplete&&d==lessonInlet&&LocalX<23+Radius){Use();return true;}
        return false;
    }
    void StepWorks(Keys k){
        if(MissedWorksPipe())return;
        var d=lessonSteam;
        d.t=(d.t+Dt)%d.Period;
        d.phase=d.t<d.safe?0:d.t<d.safe+d.warn?1:d.t<d.safe+d.warn+d.active?2:3;
        lessonInlet.cd=Max(0,lessonInlet.cd-Dt);
        lessonOutlet.cd=Max(0,lessonOutlet.cd-Dt);
        lessonBell.cd=Max(0,lessonBell.cd-Dt);
        if(!palmLanded&&lessonGuard.stun>1&&act=="slam"){
            palmLanded=true;Praise("趁它晕着，快过去！","Run past while it is stunned!");
        }
        if(lessonGuard.Dead||lessonGuard.hp<lessonGuard.max||lessonGuard.pushed){
            if(guardRestore<=0)guardRestore=palmLanded?1.6f:.65f;
            if((guardRestore-=Dt)<=0)RestoreGuard();
        }
        if(PracticeX<LessonX(7.5f)&&LocalX>7.5f&&p.floor!=null)Checkpoint(8.75f,0);
        if(d.phase==2&&d.Covers(p.x,p.y)){
            Retry("等蒸汽散去再走","Wait for the steam to clear.");return;
        }
        if(PracticeX<LessonX(11.9f)&&LocalX>11.9f&&p.floor!=null)Checkpoint(13.7f,0);
        var worker=lessonWorker;
        if(worker.Dead||worker.hp<worker.max||worker.pushed){
            RestoreWorker();
            if(!lessonPad.on)Praise("工帽猫已回来，再按 E 拉铃","The worker is back. Ring again with E.");
        }else if(lessonRing>0&&!lessonPad.on){
            lessonRing+=Dt;
            float u=Motor.Clamp((lessonRing-.06f)/.84f,0,1);
            worker.face=-1;worker.x=LessonX(20.3f-2.5f*u);worker.y=LessonY(.19f*u);worker.vy=0;
            worker.moving=u>0&&u<1;worker.lure=worker.moving?.1f:0;
            if(u>=1&&Abs(worker.x-lessonPad.x)<.1f)lessonPad.t+=Dt;
            if(lessonPad.t>=.34f){
                lessonPad.on=true;lessonRing=0;
                Fx("button",lessonPad.x,lessonPad.y);Sfx("踏钮触发");Checkpoint(21.5f,0);
                Praise("灯亮了，去右边管口！","The pipe is powered. Go right!");
            }
        }else if(lessonPad.on){worker.x=lessonPad.x;worker.y=LessonY(.19f);worker.vy=0;}
    }
    public string WorksTip(bool en){
        if(RidingPipe)return en?"Follow the paw print.":"跟着管里的爪印走";
        if(WorksComplete)return en?"Keep heading right.":"沿着平台向右走";
        if(LocalX<3.5f)return en?"Step down toward the guard.":"走下矮台，靠近拦路猫";
        if(LocalX<7.3f&&!palmLanded)return en?"Face right and press 2 on the ground.":"落地站稳，朝右按 2 使出撼地掌";
        if(LocalX<11.9f)return lessonSteam.phase==0||lessonSteam.phase==3?
            (en?"The steam is off. Go!":"蒸汽停了，快过去！"):(en?"Wait for the steam to clear.":"等白汽散去再走");
        if(!lessonPad.on){
            if(lessonRing>0)return en?"Let the worker step on the switch.":"等工帽猫踩稳踏钮";
            return LocalX>16.15f?(en?"Go left and ring the bell with E.":"回到左边的铃绳旁，按 E 拉铃"):
                (en?"Press E at the bell cord.":"走到铃绳旁，按 E 拉铃");
        }
        return en?"Press E at the lit green pipe.":"走到亮起的绿管旁，按 E 进入";
    }
}
public sealed partial class WorldView {
    void PracticeWorksView(){
        if(g.LocalX<6.95f&&g.foes.Count>0&&!g.RidingPipe)Tag(g.LessonX(7),g.LessonY(1.48f),"2  撼地掌",Gold);
    }
}
}
