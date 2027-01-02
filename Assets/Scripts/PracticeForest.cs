using static System.Math;
using static Paws.Motor;

namespace Paws {
public sealed partial class Game {
    public bool ForestDashed {get;private set;}
    public bool ForestCrushed=>ForestBox!=null&&ForestBox.used;
    public Device ForestSpikes {get;private set;}
    public Device ForestBox {get;private set;}
    bool forestGroundDash,forestSafe;
    void SetupForest(){
        ForestSpikes=new Device(new Node{id="grove-spikes",kind="陷阱",name="伸缩尖刺",x=LessonX(15.3f),y=LessonY(0)}){awake=true,t=.09f};
        ForestBox=new Device(new Node{id="grove-crate",kind="机关",name="推箱",x=LessonX(19.5f),y=LessonY(0),
            tx=LessonX(21.95f),ty=LessonY(-1.65f)});
        devices.Add(ForestSpikes);devices.Add(ForestBox);
    }
    void ResetForest(){
        forestGroundDash=false;
        ForestSpikes.t=0;ForestSpikes.phase=0;
    }
    bool BeforeForest(Keys k){
        // Evaluate takeoff before the motor clears its supporting floor.
        if(act!="dash"){
            forestGroundDash=k.skill==1&&act==""&&p.floor!=null&&LocalX<=6.4f+Radius
                &&(k.dx>0||k.dx==0&&p.face>0);
        }
        return false;
    }
    void StepForest(Keys k){
        float x=LocalX,y=LocalY;
        if(!ForestDashed){
            if(x>=5.6f&&x<6.4f+Radius&&p.floor!=null&&y<.1f)Checkpoint(6.1f,0);
            // The solid beam handles ordinary jumps. A launch roll followed
            // by an air roll must not count as completing the dash lesson.
            if(x>=9.85f-Radius&&y>=-.05f&&p.floor!=null){
                if(!forestGroundDash||y>.05f){
                    Checkpoint(6.1f,0);
                    Retry("落地站稳，朝右按 1 冲过桥洞","Stand on the left bank and dash with 1.");
                    return;
                }
                ForestDashed=true;Checkpoint(10.2f,0);
                Praise("冲过来了！看前面的地刺","Nice dash! Watch the spikes.");
            }
        }
        if(x>6.3f&&x<9.9f&&y<-.4f){
            Checkpoint(6.1f,0);
            Retry("在岸边朝右按 1，冲过桥洞","Press 1 at the paw to dash across.");
            return;
        }
        // Match the live spike animation and crate trajectory. Running all
        // Devices() here would also invoke Hurt, spoiling the safe retry.
        var spikes=ForestSpikes;
        spikes.t=(spikes.t+Dt)%spikes.Period;
        spikes.phase=spikes.t<spikes.safe?0:spikes.t<spikes.safe+spikes.warn?1:2;
        if(x>=12.8f&&x<14.1f&&p.floor!=null)Checkpoint(13.21f,0);
        if(spikes.phase==2&&spikes.Covers(p.x,p.y)&&act!="dash"&&invul<=0){
            Checkpoint(13.21f,0);
            Retry("等尖刺缩回再走","Wait for the spikes to retract.");
            return;
        }
        if(x>16.49f&&!forestSafe){
            forestSafe=true;Checkpoint(18.45f,0);
            Praise("安全通过！试着推木箱","Safe! Try pushing the crate.");
        }
        var box=ForestBox;
        if(!box.on||box.used)return;
        box.fall=Max(0,box.fall-Dt);
        float u=1-box.fall/.6f;
        box.x=box.a.x+(box.a.tx-box.a.x)*Min(1,u*2);
        float drop=Max(0,(u-box.slideEnd)/(1-box.slideEnd));
        box.y=box.a.y+(box.a.ty-box.a.y)*drop*drop;
        if(box.fall<=.0001f){
            box.used=true;Fx("box",box.x,box.y);Sfx("地形击败");
            Praise("砸中啦！向右跳过树根","Hit! Jump across the roots.");
        }
    }
    public string ForestTip(bool en){
        if(LocalX<5.95f)return en?"D   Walk to the gold paw":"走到左岸的金色爪印处";
        if(LocalX<9.85f)return en?"Face right and press 1 to dash":"面朝右，按 1 探爪冲刺";
        if(LocalX<16.55f)return ForestSpikes.phase==0?
            (en?"D   Go while the spikes are down":"趁地刺缩回，往右走"):
            (en?"Wait for the spikes to retract":"等地刺缩回再过");
        if(LocalY<-1.4f)return en?"Double jump back onto the stump":"二段跳回到树桩上";
        if(LocalX<20.22f&&!ForestBox.on)return en?"Push with K from the crate's left":"站在木箱左边，朝右按 K 推箱";
        return en?"Jump onto the stump across the gap":"按空格跳到对岸的树桩";
    }
}

public sealed partial class WorldView {
    void PracticeForestView(){
        if(!g.ForestDashed)Tag(g.LessonX(8.125f),g.LessonY(-.9f),"1  →",Gold);
        var box=g.ForestBox;
        if(!g.ForestCrushed&&Seen(box.a.tx,box.a.ty)){
            // A passive practice target cannot be defeated by claws, and
            // can never award coins or count toward a stage's quota.
            ArtAt("E06",box.a.tx,box.a.ty,.81f,0,t,-1,null,true);
            if(!box.on&&!g.CanPushBox(box))Tag(box.x,box.y+1.43f,"K  推箱",Gold);
        }
    }
}
}
