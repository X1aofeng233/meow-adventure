using System;
using System.Collections.Generic;
using static System.Math;
namespace Paws {
[Serializable] public class Atlas { public Map[] maps; }
[Serializable] public class Map { [NonSerialized] public bool fromScene; public string name; public int level; public bool boss; public Tile[] tiles,decor; public Node[] actors; }
[Serializable] public class Tile { public string id,label; public float x,x2,y,h; public bool one,noDrop; public int room; }
[Serializable] public class Node {
    public string id,kind,asset,name,tip,link,stop,merchantId,requires;
    public float x,y,w,h,tx,ty,bx,by,cycle,offset,travel;
    public bool exitOnly;
    public int room,zone,type;
    public bool official,tutorial;
}
public struct Keys {
    public int dx,dy,skill;
    public bool jump,drop,up,claw,push,roll,super,use,shop,gate;
}
// Axis-separated, fixed step, foot anchor. The same collision solver runs in the game and in route replays.
public class Motor {
    public const float Dt=.02f, Radius=.297f, Height=.518f;
    public float x,y,vx,vy,buffer,coyote,ignoreTime,grabLock,landing;
    public int jumps,face=1;
    public bool airRoll,airDash,airGlide,boosted;
    public Tile floor,ignored;
    public Node vine,lastVine;
    public float speed=5,groundAccel=40,airAccel=28,landTime=.08f;
    public bool Jumped, Landed;
    public void Place(float X,float Y,Tile f=null){
        x=X;y=Y;floor=f;vx=vy=coyote=buffer=ignoreTime=grabLock=landing=0;jumps=0;
        vine=lastVine=null;ignored=null;airRoll=airDash=airGlide=boosted=false;
    }
    public static float Clamp(float a,float l,float h)=>Min(h,Max(l,a));
    public static float Move(float a,float b,float step)=>a+Clamp(b-a,-step,step);
    public static bool Clear(List<Tile> tiles,float x,float y,float r=Radius,float height=Height) {
        foreach(var t in tiles) if(!t.one&&x+r>t.x+.001f&&x-r<t.x2-.001f&&y<t.y-.001f&&y+height>t.y-t.h+.001f) return false;
        return true;
    }
    public static Tile Ground(List<Tile> tiles,float x,float y,float r=.25f,float gap=.04f){
        Tile best=null;
        foreach(var t in tiles) if(x+r>t.x&&x-r<t.x2&&Abs(t.y-y)<gap&&(best==null||t.y>best.y)) best=t;
        return best;
    }
    static bool VineApproachClear(List<Tile> tiles,float x,float y,float targetX,float targetY){
        int steps=(int)Ceiling(Max(Abs(targetX-x),Abs(targetY-y))/.15f);
        for(int i=1;i<=steps;i++){
            float t=(float)i/steps;
            if(!Clear(tiles,x+(targetX-x)*t,y+(targetY-y)*t))return false;
        }
        return true;
    }
    public void Step(List<Tile> tiles,Keys k,List<Node> vines=null,float forced=float.NaN,bool glide=false,bool autoGrabVines=false){
        Jumped=Landed=boosted=false;
        var old=floor;
        landing-=Dt; grabLock-=Dt; ignoreTime-=Dt;
        if(ignored!=null&&ignoreTime<=0&&y+Height<ignored.y-.001f) ignored=null;
        if(k.dx!=0&&float.IsNaN(forced)) face=k.dx;
        buffer=k.jump?.12f:buffer-Dt;
        coyote=floor!=null?.10f:coyote-Dt;
        if(k.drop&&floor!=null&&floor.one&&!floor.noDrop){ignored=floor;ignoreTime=.18f;floor=null;vy=-2.5f;coyote=0;jumps=1;buffer=0;}
        // Forest vines catch on contact, including while a direction is held.
        // A jump or forced movement keeps control until the next valid contact.
        if((autoGrabVines&&!k.jump||k.up)&&vines!=null&&vine==null&&grabLock<=0&&float.IsNaN(forced)&&!glide){
            Node nearest=null;
            float distance=autoGrabVines?.65f:.58f;
            foreach(var v in vines){
                float gap=Abs(v.x-x);
                float low=autoGrabVines?v.y-Height:v.y-.65f;
                float attachY=autoGrabVines?Max(y,v.y):y;
                if(gap<distance&&y>=low&&y<=v.y+v.h+.1f&&Clear(tiles,v.x,attachY)&&(!autoGrabVines||VineApproachClear(tiles,x,y,v.x,attachY))){
                    nearest=v;distance=gap;
                }
            }
            if(nearest!=null){
                vine=nearest;x=vine.x;
                if(autoGrabVines)y=Max(y,vine.y);
                vx=vy=0;floor=null;buffer=coyote=0;
                if(lastVine!=vine){jumps=1;lastVine=vine;}
            }
        }
        if(vine!=null){
            if((!autoGrabVines&&k.dx!=0)||k.jump||glide||!float.IsNaN(forced)){
                vine=null;grabLock=.20f;buffer=0;
                if(k.jump){vy=10;Jumped=true;}
            } else {
                // Keep a jump's headroom below the solid beam at the end of each vine.
                float limit=vine.y+vine.h;
                foreach(var t in tiles)if(!t.one&&x+Radius>t.x&&x-Radius<t.x2&&
                    t.y-t.h>=vine.y+Height&&t.y-t.h<=vine.y+vine.h+.12f)
                    limit=Min(limit,Max(vine.y,t.y-t.h-Height-1.62f));
                float ny=Clamp(y+Dt*(k.up?3.5f:k.dy<0?-3:0),vine.y,Max(y,limit));
                if(Clear(tiles,x,ny)) y=ny;
                vx=vy=0;
                return;
            }
        }
        if(buffer>0&&!glide&&float.IsNaN(forced)){
            if(floor!=null||coyote>0||jumps<2){
                jumps=floor!=null||coyote>0?1:2;
                Jumped=true;vy=10;buffer=coyote=0;floor=null;
            }
        }
        float a=floor==null?airAccel:k.dx==0?50:groundAccel;
        vx=Move(vx,k.dx*speed,a*Dt);
        if(!float.IsNaN(forced)) {vx=forced;vy=0;}
        else if(glide){
            float mult=k.dx!=0&&k.dy!=0?2.828427f:4;
            vx=k.dx*mult;vy=k.dy*mult;
        }else vy=Max(-20,vy-29.43f*Dt);
        float nx=x+vx*Dt;
        foreach(var t in tiles){
            if(t.one||y>=t.y-.0001f||y+Height<=t.y-t.h+.0001f)continue;
            if(vx>0&&x+Radius<=t.x+.0001f&&nx+Radius>t.x){nx=t.x-Radius;vx=0;}
            if(vx<0&&x-Radius>=t.x2-.0001f&&nx-Radius<t.x2){nx=t.x2+Radius;vx=0;}
        }
        x=nx;
        float next=y+vy*Dt; floor=null;
        foreach(var t in tiles){
            if(t==ignored||x+Radius<=t.x+.0001f||x-Radius>=t.x2-.0001f)continue;
            if(vy<=0&&y>=t.y-.0001f&&next<=t.y+.0001f){next=t.y;floor=t;}
            if(!t.one&&vy>0&&y+Height<=t.y-t.h+.0001f&&next+Height>t.y-t.h){next=t.y-t.h-Height;vy=0;}
        }
        y=next;
        if(floor!=null){
            if(old==null){Landed=true;landing=landTime;boosted=jumps==2;}
            vy=0;jumps=0;airRoll=airDash=airGlide=false;lastVine=null;
        }else if(jumps==0&&coyote<=0) jumps=1;
    }
}
}
