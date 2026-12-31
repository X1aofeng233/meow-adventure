using System;
using System.Collections.Generic;
using static System.Math;

namespace Paws {
// Coordinates are the original stage's foot anchors. Distances run from the
// left (or lower, for stacked mouths) to the other end in either direction.
internal sealed class PipePath {
    public const float Lip=.64f, Radius=.36f;
    public readonly Node left,right;
    public readonly Device switchEnd;
    public readonly int pair;
    public readonly float low;
    public float Length {get; private set;}
    struct Part {
        public float start,x,y,ux,uy,bend;
    }
    readonly List<Part> parts=new List<Part>(9);
    internal readonly List<float> elbows=new List<float>(4);
    float x,y,ux,uy;
    // Each straight and quarter turn shares a tangent with the next part.
    void Line(float length){
        if(length<=.00001f)return;
        parts.Add(new Part{start=Length,x=x,y=y,ux=ux,uy=uy});
        Length+=length;x+=ux*length;y+=uy*length;
    }
    void Arc(float r,int side){
        elbows.Add(Length+r*(float)(PI/4));
        parts.Add(new Part{start=Length,x=x,y=y,ux=ux,uy=uy,bend=r*side});
        Length+=r*(float)(PI/2);
        x+=r*(ux-side*uy);y+=r*(uy+side*ux);
        float prev=ux;ux=-side*uy;uy=side*prev;
    }
    public PipePath(Node a,Node b,Device device=null){
        switchEnd=device;
        bool stacked=Abs(a.x-b.x)<1.92f;
        bool flip=stacked?a.y>b.y:a.x>b.x;
        left=flip?b:a;right=flip?a:b;
        pair=device==null?2:(a.name[0]=='管'?a.name[a.name.Length-1]:a.name[0])-'A';
        low=Min(a.y,b.y)-1.70f;
        x=left.x;y=left.y+Lip;ux=0;uy=-1;
        float r=stacked?.83f:.94f;
        Line(y-low-r);Arc(r,1);
        if(stacked){
            // The vertical pair in Neon City needs a side loop, otherwise
            // a straight downpipe would run through the lower mouth.
            float side=Max(left.x,right.x)+2.48f;
            Line(side-r-x);Arc(r,1);
            Line(right.y-1.44f-y-r);Arc(r,1);
            Line(x-right.x-r);Arc(r,-1);
        }else{
            Line(right.x-r-x);Arc(r,1);
        }
        Line(right.y+Lip-y);
    }
    public void Sample(float distance,out float px,out float py,out float nx,out float ny){
        distance=Max(0,Min(Length,distance));
        int i=parts.Count-1;
        while(i>0&&distance<parts[i].start)i--;
        var a=parts[i];float s=distance-a.start;
        nx=-a.uy;ny=a.ux;
        if(a.bend==0){px=a.x+s*a.ux;py=a.y+s*a.uy;return;}
        float angle=s/a.bend,cs=(float)Cos(angle),sn=(float)Sin(angle);
        px=a.x+a.bend*(sn*a.ux+(1-cs)*nx);
        py=a.y+a.bend*(sn*a.uy+(1-cs)*ny);
        nx=-a.uy*cs-a.ux*sn;ny=a.ux*cs-a.uy*sn;
    }
}
internal sealed class PipeTrip {
    public const int Dive=23, Emerge=24;
    public readonly PipePath path;
    public readonly Node from,to;
    public readonly float startX,startY;
    public readonly int travel;
    public int tick;
    public int Duration=>Dive+travel+Emerge;
    public int Remaining=>Duration-tick;
    public bool Inside=>tick>=Dive && Remaining>=Emerge;
    public float Distance=>DistanceAt(tick);
    public float DistanceAt(int at){
        float u=Max(0,Min(1,(at-Dive)/(float)travel));
        // A short acceleration at each socket, constant arc speed in the bends.
        const float k=.095f;
        float t=u<k?u*u/(2*k):u>1-k?1-k-(1-u)*(1-u)/(2*k):u-k/2;
        float s=path.Length*t/(1-k);
        return from==path.left?s:path.Length-s;
    }
    public PipeTrip(PipePath path,Node entry,Motor p){
        this.path=path;from=entry;to=from==path.left?path.right:path.left;
        startX=p.x;startY=p.y;
        travel=Min(159,(int)Round(30+path.Length*3.8f));
    }
}
public sealed partial class Game {
    internal readonly List<PipePath> pipes=new List<PipePath>();
    internal PipeTrip trip;
    internal bool RidingPipe=>trip!=null;
    void BindPipes(){
        trip=null;pipes.Clear();
        if(b!=null){
            if(L!=5)return;
            var a=Array.Find(map.actors,n=>n.id=="L5-cabins-v2-v21");
            var z=Array.Find(map.actors,n=>n.id=="L5-cabins-v2-v22");
            if(a!=null && z!=null)pipes.Add(new PipePath(a,z));
            return;
        }
        foreach(var d in devices){
            if(d.key!="pipe"||string.CompareOrdinal(d.a.id,d.a.link)>=0)continue;
            var mate=devices.Find(o=>o.key=="pipe"&&o.a.id==d.a.link&&o.a.link==d.a.id);
            if(mate!=null)pipes.Add(new PipePath(d.a,mate.a,d));
        }
    }
    internal PipePath PipeAt(Node entry){
        foreach(var path in pipes)if(path.left==entry||path.right==entry)return path;
        return null;
    }
    bool BeginPipe(Node entry){
        if(!ShowGateTravel)return false;
        var path=PipeAt(entry);
        if(path==null)return false;
        trip=new PipeTrip(path,entry,p);
        nextClaw=useBuffer=p.buffer=0;shopBuffer=gateBuffer=false;
        return true;
    }
    // Interleave the original 43 simulation steps with the longer visual
    // passage. Cooldowns, hazards and the run clock retain their old budget.
    bool AdvancePipe(){
        var ride=trip;
        int last=ride.tick++;
        if(b!=null){
            if(ride.Remaining==0){
                p.Place(ride.to.x,ride.to.y,GroundForPipe(ride.to));
                ax=p.x;ay=p.y;invul=Max(invul,b.protection);version++;
                trip=null;
            }
            return true;
        }
        int steps=(int)Ceiling(.85f/Motor.Dt);
        if(ride.tick*steps/ride.Duration==last*steps/ride.Duration)return true;
        if(ride.Remaining==0)trip=null;
        return false;
    }
    Tile GroundForPipe(Node a)=>Motor.Ground(tiles,a.x,a.y);
}
}
