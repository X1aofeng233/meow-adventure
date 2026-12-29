using System;
namespace Paws {
public sealed partial class Battle {
    // Read-only consumer of Battle.Tick. No access to Unity time, random streams,
    // collision flags or game input is required to advance these fixed-step cels.
    internal struct InkStamp {
        internal int id, first, last, end, face;
        internal float x,y,sx,angle;
    }
    internal sealed class InkHistory {
        internal readonly InkStamp[] stamps=new InkStamp[58];
        internal readonly float[] x=new float[16], y=new float[16];
        internal int tick,count,face=1,swipe=1,firstTrail,shotStart,shotLast=-2;
        internal bool chase;
        internal float shotAngle;
        internal void Stroke(int id,int duration,float x,float y,int face=1,float sx=1,float angle=0,bool follow=false){
            ref var s=ref stamps[id-300];
            if(s.id==0||s.last+1<tick){
                s=new InkStamp{id=id,first=tick,end=tick+duration,x=x,y=y,face=face,sx=sx,angle=angle};
            }
            s.last=tick;
            if(follow){s.x=x;s.y=y;}
        }
    }
    internal InkHistory ink;
    internal float InkFuse=>fuse;
    internal float InkFanStep=>FanStep;
    partial void RecordBossInk(){
        if(level>3||won)return;
        if(ink==null)ink=new InkHistory();
        var h=ink;
        h.tick++;
        h.x[h.tick&15]=x;h.y[h.tick&15]=y;
        if(t<.00001f)h.firstTrail=h.tick;
        h.count=Math.Min(15,h.tick-Math.Max(h.firstTrail,1));
        if(level==3){
            if(Locked&&SteamFrame==50)h.Stroke(352,25,tx,0);
            if(Jet&&Age==Pressure)h.Stroke(354,42,Vents[Valve],1.27f);
            // Resetting the valve or changing phase can cancel an unfinished jet.
            if(!Jet&&h.stamps[54].id!=0&&h.tick-h.stamps[54].first<JetLength)
                h.stamps[54]=default;
            if(state==State.SteamFall&&SteamFrame==0)h.Stroke(355,21,x,y);
            if(state==State.Open&&SteamFrame==0)h.Stroke(356,23,x,y);
            return;
        }
        if(level==1&&state==State.Jump&&t==0){
            h.face=Facing;h.chase=followUp;
            h.Stroke(h.chase?306:305,20,x,y,h.face);
        }
        if(level==2){
            if(state==State.TrackA||state==State.TrackB)h.swipe=Facing;
            if(WuBreak>.49f){
                h.Stroke(337,26,x,y+.94f,burst.x<x?-1:1);
                // The shield can break during the active swing or hold.
                h.stamps[29]=default;h.stamps[32]=default;
            }
            if(wuTime>0&&wuTime==WuLength-8)h.Stroke(338,18,x,y);
        }
        foreach(var m in marks){
            if(m.kind=="shot"&&level==1){
                h.shotAngle=(float)(Math.Atan2(vy,vx)*180/Math.PI);
                if(h.shotLast+1<h.tick){
                    h.shotStart=h.tick;
                    h.Stroke(312,11,m.x-vx*dt,m.y-vy*dt,1,1,h.shotAngle);
                }
                h.shotLast=h.tick;
            }
            if(m.kind=="burst"&&level==2&&WuBreak<=0&&blast>.399f)
                h.Stroke(335,15,m.x,m.y+.7f);
            if(m.kind!="zone"||m.phase!=2)continue;
            // Use the emitted mark, including its final active tick when Set()
            // has already moved the actor into the NEXT state and reset t.
            if(level==1){
                if(m.h<.5f)h.Stroke(310,22,m.x,m.y,m.x<x?-1:1,m.w/8f);
                else {
                    h.Stroke(h.chase?304:303,24,m.x,m.y,h.face,follow:true);
                    if(state!=State.Jump)h.Stroke(second?308:307,23,m.x,m.y);
                }
            }else if(m.w==3.1f)h.Stroke(335,15,m.x,m.y+.7f);
            else if(m.w==4.8f)h.Stroke(323,23,m.x,m.y,h.swipe);
            else if(m.w==1.8f)h.Stroke(324,23,m.x,m.y+1.46f,h.swipe);
            else if(m.w==26)h.Stroke(325,23,x,m.y,1,m.w*.5f);
            else if(m.w==3.3f)h.Stroke(327,19,m.x,m.y);
            else if(m.w==2.25f)h.Stroke(329,87,m.x,m.y,side,follow:true);
            else if(m.w==2.5f)h.Stroke(332,22,m.x,m.y);
        }
    }
}
}
