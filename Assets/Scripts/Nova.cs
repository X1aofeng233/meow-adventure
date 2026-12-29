using System;
using System.Collections.Generic;
using static System.Math;
namespace Paws {
public sealed partial class Battle {
    public static readonly string[] Sectors={"青菱","琥珀","翡翠","紫晶"};
    public string CabinName=>room>0?Sectors[room-1]+"舱":"主舱";
    float gateWarn,bulkheadRight=24.84f;
    public float GateX(int i)=>portals[i].x;
    public float GateY(int i)=>portals[i].y;
    public float PipeX(bool upper)=>upper?pipeA.x:pipeB.x;
    public float PipeY(bool upper)=>upper?pipeA.y:pipeB.y;
    static readonly int[] crystalIds={5,14,28,38};
    public string CrystalNode=>room==0?"nova-central":"L5-cabins-v2-v"+crystalIds[room-1];
    readonly List<Node> lasers=new List<Node>(3);
    void BindLasers(Map layout){
        if(layout?.tiles!=null)foreach(var tile in layout.tiles)
            if(tile.room==2&&tile.label=="管道隔墙")bulkheadRight=tile.x2;
        if(layout?.actors==null)return;
        foreach(var node in layout.actors)if(node.kind=="陷阱"&&node.name=="定时激光")lasers.Add(node);
    }
    public readonly int[] Crystals={6,6,6,6};
    public int Barrier{get;private set;}=6;
    public int Visit{get;private set;}
    public bool Unlocked=>state==State.Door;
    public int Integrity=>room>0?Crystals[room-1]:Unlocked?Crystals[locks]:Barrier;
    public float TargetCX=>room==0?shieldFoot.x:Lock.x;
    public float TargetCY=>room==0?shieldFoot.y:Lock.y;
    public float Center=>room==2||room==4?20.8f:0;
    public float Deck=>room>=3?-12.5f:0;
    public float Flash{get;private set;}
    public int VolleyFrame{get;private set;}
    public const int Interval=145,FireAt=54;
    public int Beat=>VolleyFrame%Interval;
    public int Pattern{get;private set;}
    public string AttackName=>Pattern==0?"全屏散弹":Pattern==1?"格栅激光":"区域爆炸";
    public const float BlastRadius=1.32f;
    public struct Field {
        public string key;
        public float x,y,w,h,progress;
        public bool live;
        public int visualFrame; // Same step as the hit test, independent for each emitter.
    }
    public readonly List<Field> Fields=new List<Field>(40);
    bool counted,sendBack;
    int firstPattern;
    float aimX,aimY;
    void ResetVolley(int start){
        VolleyFrame=-1;firstPattern=Pattern=start;Fields.Clear();
        pipeCD=gateWarn=Flash=0;Visit=0;sendBack=false;
        x=Center+home.x;y=Deck+home.y-SaucerHeight+6.76f;
    }
    void StartShield(){
        Barrier=6;Set(State.Shield);ResetVolley(locks%3);
        hint="靠近中央水晶，按住 J 连击";
    }
    // J3 and sustained skills resolve on multiple ticks. Count the action once.
    public void NewSwing(){counted=false;}
    public bool HitNova(float ax,float ay,int face,float reach){
        if(counted||sendBack||landed||won||!(state==State.Shield||state==State.Cabin))return false;
        if(room==2&&ax<bulkheadRight)return false;
        if(Abs(ay-TargetCY)>1.05f||!Within(ax,ay,face,reach,TargetCX,TargetCY,.38f))return false;
        counted=true;Flash=.16f;
        cue?.Invoke("hit",TargetCX,TargetCY+.52f,face==0?1:face,1);
        if(room==0){
            if(--Barrier==0)Set(State.Door);
        }else{
            Crystals[room-1]--;Visit++;
            sendBack=Visit==3||Crystals[room-1]==0;
        }
        return true;
    }
    void EnterCabin(){
        room=locks+1;Set(State.Cabin);
        ResetVolley((locks+(Crystals[locks]<=3?1:0))%3);
        Warp(entries[locks],1);hint="击中水晶 3 次后自动返航";
    }
    void LeaveCabin(){
        Warp(Door.x<0?-5:5,0,1.25f);room=0;
        if(Crystals[locks]>0){
            Set(State.Door);ResetVolley((locks+2)%3);
            hint="耐久已保留，返回原门再进一次";
        }else if(++locks<4)StartShield();
        else Land();
    }
    void Land(){
        room=0;landed=true;Fields.Clear();x=home.x;y=home.y;
        Set(State.Descend,1.6f);hint="四颗水晶已碎，准备地面战";
    }
    void OrbitStep(){
        if(sendBack){LeaveCabin();return;}
        gateWarn-=dt;pipeCD-=dt;Flash-=dt;
        if(state==State.Door){
            string dir=locks==0?"左下":locks==1?"右下":locks==2?"左上":"右上";
            hint=(gateWarn>0?"站稳再按 E  ·  ":"二段跳至")+dir+Sectors[locks]+"门"+(gateWarn>0?"":"，按 E 进入");
            if(interact){
                if(Near(Door)&&Abs(py-Door.y)<.11f){EnterCabin();return;}
                gateWarn=1;
            }
        }else if(room==0)hint="攻击中央水晶，开启"+Sectors[locks]+"门";
        else if(room==2&&px<bulkheadRight)hint="登上高台，在管道口按 E 穿过隔墙";
        else hint="击中水晶 3 次后自动返航";
        if(room==2&&interact&&pipeCD<=0){
            bool upper=Near(pipeA)&&Abs(py-pipeA.y)<.3f;
            if(upper||Near(pipeB)&&Abs(py-pipeB.y)<.3f){
                Warp(upper?pipeB:pipeA,.8f);pipeCD=.55f;
            }
        }
        VolleyFrame++;
        Pattern=(firstPattern+VolleyFrame/Interval)%3;
        Fields.Clear();
        if(Beat==0){
            aimX=Clamp(px,Center-7.9f,Center+7.9f);
            aimY=Clamp(py+.33f,Deck+.35f,Deck+6.8f);
        }
        if(Pattern==0)Scatter();
        else if(Pattern==1)Grid();
        else Bursts();
        foreach(var laser in lasers)if(laser.room==room)Trip(laser);
    }
    void Add(string key,float fx,float fy,float w,float h,bool live,float progress,string source,int visualFrame=0){
        Fields.Add(new Field{key=key,x=fx,y=fy,w=w,h=h,live=live,visualFrame=visualFrame,progress=Clamp(progress,0,1)});
        if(!live||hurt||warp)return;
        if(key=="orb"||key=="blast"){
            float dx=Max(0,Abs(fx-px)-Motor.Radius),dy=Max(0,Abs(fy-py-Motor.Height/2)-Motor.Height/2);
            if(dx*dx+dy*dy>w*w)return;
        }else if(!Touch(fx,fy-h/2,w,h))return;
        hurt=true;Source=source;
    }
    void Scatter(){
        // A second, offset fan fills only alternate lanes.
        for(int wave=0;wave<2;wave++){
            int age=Beat-FireAt-wave*19;
            if(age<0&&wave==1)continue;
            for(int i=-8;i<=8;i++){
                if(wave==1&&i%2==0)continue;
                float a=(i+wave*.52f)*.175f;
                float dx=(float)Sin(a),dy=-(float)Cos(a);
                if(age<0){
                    Add("ray",x,y,dx,dy,false,Beat/(float)FireAt,AttackName);continue;
                }
                float d=age*.151f;
                float bx=x+dx*d,by=y+dy*d;
                if(Abs(bx-Center)>9||by<Deck-.13f)continue;
                Add("orb",bx,by,.132f,a,true,age/60f,AttackName,age);
            }
        }
    }
    void Grid(){
        if(Beat>=FireAt+16)return;
        bool active=Beat>=FireAt;
        float q=Beat/(float)FireAt;
        bool odd=((VolleyFrame/(3*Interval)+room+locks+firstPattern)&1)==1;
        for(int i=0;i<6;i++)
            Add("grid",Center-7.5f+i*3+(odd?.57f:-.57f),Deck+3.9f,.14f,7.8f,active,q,AttackName);
        for(int i=0;i<3;i++)
            Add("grid",Center,Deck+(odd?1.45f:.36f)+i*2.56f,18,.14f,active,q,AttackName);
    }
    void Bursts(){
        for(int i=0;i<4;i++){
            float fx=i==0?aimX:Center+(i-2)*6;
            float fy=i==0?aimY:Deck+.68f+((i+room+VolleyFrame/Interval)%3)*2.52f;
            if(i>0&&Abs(fx-aimX)<2.1f&&Abs(fy-aimY)<2.1f)fy=Deck+(fy-Deck>3?1:5.8f);
            int age=Beat-i*7;
            if(age<0||age>=FireAt+14)continue;
            Add("blast",fx,fy,BlastRadius,0,age>=FireAt,age/(float)FireAt,AttackName,age);
        }
    }
    void Trip(Node laser){
        int frame=(VolleyFrame+(int)Round(laser.offset/Motor.Dt))%155;
        Add("trip",laser.x,laser.y+.30f,laser.w,laser.h,frame>=100&&frame<132,(frame-61)/39f,"定时激光",frame-61);
    }
}
public sealed partial class Game {
    readonly List<Foe>[] crews=new List<Foe>[5];
    void Crew(){
        shots.Clear();foes.Clear();attackGap=0;
        if(room==0)return;
        if(crews[room]==null){
            crews[room]=new List<Foe>();
            foreach(var n in map.actors)if(n.room==room&&n.kind=="敌人"){
                int life=n.type==3?4:3;
                crews[room].Add(new Foe{data=n,x=n.x,y=n.y,hp=life,max=life});
            }
        }
        foreach(var f in crews[room])if(!f.Dead){
            f.aware=false;f.wind=f.charge=f.push=f.lure=0;f.rest=.36f;
            foes.Add(f);
        }
    }
}
}
