using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
// Presentation-only accessors. Battle still owns the simulation and all hits.
public sealed partial class Battle {
    public int NeonCueBeat=>volleyFrame;
    public float NovaFirstAnchor=>first;
    public float NovaSecondAnchor=>other;
}

public sealed partial class WorldView {
    // A fade belongs to the exact field that created it. Entry to another
    // cabin, a new encounter or a clock reset invalidates every old location.
    struct NovaAfter {
        public int id,end,first;
        public float x,y,sx,angle;
    }
    readonly List<NovaAfter> novaAfter=new List<NovaAfter>(20);
    Battle novaOwner;
    int novaRoom=-1,novaTick;
    void BeginNovaFx(Battle b){
        if(!effects||novaOwner!=b||novaRoom!=b.room||novaTick>b.VolleyFrame)novaAfter.Clear();
        novaOwner=b;novaRoom=b.room;novaTick=b.VolleyFrame;
        for(int i=novaAfter.Count-1;i>=0;i--){
            NovaAfter a=novaAfter[i];
            int t=novaTick-a.end;
            if(t>=10){novaAfter.RemoveAt(i);continue;}
            if(t>=0)Vfx(a.id,(a.first+t)*.02f,a.x,a.y,1,a.sx,1,a.angle);
        }
    }
    void KeepNovaAfter(int id,int current,int first,Battle.Field f,float sx=1,float angle=0){
        int end=novaTick+first-current;
        foreach(var a in novaAfter)if(a.id==id&&a.end==end&&a.x==f.x&&a.y==f.y)return;
        novaAfter.Add(new NovaAfter{id=id,end=end,first=first,x=f.x,y=f.y,sx=sx,angle=angle});
    }

    void NovaRay(Battle b,int n,float dx,float dy,bool next){
        float q=Clamp01(n/(float)Battle.FireAt);
        float dist=Min(9/Max(Abs(dx),.001f),(b.y-b.Deck+.13f)/Max(-dy,.001f));
        dist=Min(dist,(Battle.Interval-Battle.FireAt-(next?19:0)-1)*.151f);
        float a=Atan2(dy,dx)*Rad2Deg;
        Vfx(521,n*.02f,b.x+dx*1.21f,b.y+dy*1.21f,1,1,1,a);
        // The guides stop where Scatter culls this lane, including the short
        // second volley. Thin point marks stay subordinate to the actual orbs.
        Color guide=A(next?Rose:Gold,(.19f+.37f*q)*(n>=41?1:.7f));
        for(float d=.62f;d<dist;d+=1.12f)RectAt(b.x+d*dx,b.y+d*dy,.098f,.039f,guide,a);
    }
    void NovaSecondTell(Battle b){
        // Only the first wave has 'ray' fields. These are the original eight
        // odd lanes, aimed 0.52 steps between first-wave trajectories.
        for(int j=-7;j<=7;j+=2){
            float a=(j+.52f)*.175f;
            NovaRay(b,b.Beat-19,Sin(a),-Cos(a),true);
        }
    }
    bool NovaFieldFx(Battle b,Battle.Field f){
        switch(f.key){
            case "ray":
                NovaRay(b,b.Beat,f.w,f.h,false);
                return true;
            case "orb":{
                int n=f.visualFrame;
                int id=b.Beat-n>Battle.FireAt+9?523:522;
                return Vfx(id,Min(n,11)*.02f,f.x,f.y,1,1,1,f.h*Rad2Deg-90);
            }
            case "grid":{
                bool upright=f.h>f.w;
                int id=upright?525:524;
                float a=upright?90:0,scale=upright?f.h/7.8f:f.w/18;
                RectAt(f.x,f.y,f.w,f.h,C(0xff4580,f.live?.62f:.075f+.11f*f.progress));
                if(!Vfx(id,b.Beat*.02f,f.x,f.y,1,scale,1,a))return false;
                if(f.live){
                    KeepNovaAfter(id,b.Beat,70,f,scale,a);
                    if(upright)foreach(var cross in b.Fields)
                        if(cross.key=="grid"&&cross.w>cross.h&&cross.live)
                            Vfx(527,(b.Beat-Battle.FireAt)*.02f,f.x,cross.y);
                }
                return true;
            }
            case "trip":{
                int n=f.visualFrame;
                if(n<0||n>=71)return false;
                for(int s=-1;s<=1;s+=2)RectAt(f.x+s*f.w*.5f,f.y,.18f,.61f,Ink);
                RectAt(f.x,f.y,f.w,f.h,A(Shock,f.live?.41f:.13f*f.progress));
                if(f.live)KeepNovaAfter(526,n,71,f,f.w/3.96f);
                return Vfx(526,n*.02f,f.x,f.y,1,f.w/3.96f);
            }
            case "blast":{
                int n=f.visualFrame;
                if(f.live)KeepNovaAfter(528,n,68,f,f.w/Battle.BlastRadius);
                float radius=f.w/Battle.BlastRadius;
                if(!Vfx(528,n*.02f,f.x,f.y,1,radius,radius))return false;
                // Preserve the true circular boundary even at zero charge.
                if(!f.live)for(int j=0;j<36;j++){
                    float theta=PI*j/18;
                    RectAt(f.x+f.w*Cos(theta),f.y+f.w*Sin(theta),.135f,.039f,
                        A(j<f.progress*36?Fire:Gold,.84f),theta*Rad2Deg+90);
                }
                return true;
            }
        }
        return false;
    }

    // A Zone mark survives the state switch on its last tick. Use the mark
    // for the live frame; use the new state clock only for the fading cels.
    void NovaGroundFx(Battle b,Battle.Mark m){
        int n=RoundToInt(b.Elapsed/.02f);
        bool live=m.phase==2;
        if(m.text=="1"||m.text=="2"){
            bool second=m.text=="2";
            int frame=(b.step=="Open"?84:n)-(second?34:1);
            frame=live?Max(42,frame):Clamp(frame,0,41);
            Vfx(second?534:533,frame*.02f,m.x,m.y+3.1f);
        }else if(m.w>12){
            bool high=m.y>.5f;
            int end=high?37:42;
            int frame=live?end:Clamp(n-1,0,end-1);
            Vfx(high?531:530,frame*.02f,m.x,m.y+m.h*.5f,1,m.w/18);
        }else if(m.h>.80f){
            bool moving=b.step=="RushMove";
            int frame=live?(moving?47+n:70):(moving?47:Clamp(n-1,0,47));
            int face=b.step=="Echo"?(b.NovaFirstAnchor>b.x?-1:1):b.Facing;
            Vfx(535,frame*.02f,b.x,b.y+.48f,-face);
        }else{
            int frame=b.step=="Open"?44:Clamp(n-1,0,44);
            int face=b.NovaFirstAnchor>b.x?1:-1;
            Vfx(532,frame*.02f,m.x,m.y+m.h*.5f,face,m.w/5.8f);
        }
    }
    void NovaResidueFx(Battle b){
        int n=RoundToInt(b.Elapsed/.02f);
        string step=b.step;
        if(step=="High"&&n>0&&n<16)
            Vfx(530,(42+n)*.02f,0,.225f);
        if(step=="Echo"&&n>0&&n<9)
            Vfx(535,(70+n)*.02f,b.x,b.y+.48f,b.NovaFirstAnchor>b.x?1:-1);
        if(step=="Stars"&&n>=52&&n<=67)
            Vfx(533,(n-1)*.02f,b.NovaFirstAnchor,3.1f);
        if(step!="Open"||n==0||n>16)return;
        if(b.Opening=="Stars")
            Vfx(534,(50+n)*.02f,b.NovaSecondAnchor,3.1f);
        else if(b.Opening=="High"&&n<16)
            Vfx(531,(37+n)*.02f,0,2.15f);
        else if(b.Opening=="Echo"&&n<9)
            Vfx(532,(44+n)*.02f,(b.NovaFirstAnchor+b.x)*.5f,.24f,
                b.NovaFirstAnchor>b.x?1:-1,(Abs(b.NovaFirstAnchor-b.x)+.8f)/5.8f);
    }
}
}
