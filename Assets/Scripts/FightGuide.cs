using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class Battle {
    // All predicates refer to the current encounter. A failed attack, a fired
    // valve and an energized plate are each distinct from a successful counter.
    internal bool GuideComplete {
        get {
            switch(level){
                case 1:return PunishedPounce;
                case 2:return WuBreaks>0;
                case 3:return Knockdowns>0;
                case 4:return Breaks>0;
                // The first actual crystal hit is enough. Its barrier can
                // refill only after a lock breaks, never during a visit.
                case 5:return Barrier<6||locks>0||landed;
                default:return true;
            }
        }
    }
    internal int GuideCount=>level==3?Vents.Length:level==4?2:1;
    internal bool GuideTarget(int i,out Vector2 at){
        at=default;
        if(won||transit||GuideComplete||i<0||i>=GuideCount)return false;
        switch(level){
            case 1:
                if(!visible||state!=State.Open||window<=0||Opening!="Jump")return false;
                at=new Vector2(x,y);return true;
            case 2:
                if(!WuDudReady||launchDelay>0||state==State.Shift)return false;
                at=new Vector2(dud.x,dud.y);return true;
            case 3:
                if(Feather||!Available(i)||fired||state==State.Shift||Diving)return false;
                if(Locked&&(!SweetSpot||!Aligned(i)))return false;
                at=new Vector2(Vents[i],0);return true;
            case 4:
                if(!Shielded||Plate(i)==0||Plate(i)==3)return false;
                if(NeonLocked&&(LitPlate!=i||!OverPanel(tx,i)))return false;
                at=new Vector2(NeonPlateX(i),NeonPlateY(i));return true;
            case 5:
                if(state!=State.Shield||room!=0)return false;
                at=new Vector2(TargetCX,TargetCY);return true;
        }
        return false;
    }
    internal bool GuideNearby(int i,Vector2 at,Motor hero){
        float dx=Abs(at.x-hero.x),dy=Abs(at.y-hero.y);
        switch(level){
            case 1:return dx<=2.1f&&dy<.97f;
            case 2:return dx<=1.90f&&dy<.89f;
            case 3:return hero.floor!=null&&dy<.02f&&NearestVent(hero.x)==i;
            case 4:return dx<=3.03f&&dy<.9f;
            case 5:return dx<=1.78f&&dy<.95f;
            default:return false;
        }
    }
}
public sealed partial class WorldView {
    Material guideEdge;
    internal int nearbyGuide {get;private set;}=-1;
    internal Vector2 guideAnchor {get;private set;}
    void DisposeFightGuide(){if(guideEdge)Destroy(guideEdge);}
    void DrawFightGuide(){
        nearbyGuide=-1;
        var b=g.b;
        if(b==null||g.won||g.page!=Page.Play||g.Introducing||g.RidingPipe||g.ending>0)return;
        // These two old unconditional key labels occupy the same slot as
        // the new contextual prompt. Ordinary status and warning tags stay.
        if(g.L==2)signs.RemoveAll(s=>s.text=="K  追踪弹");
        if(g.L==5&&b.room==0)signs.RemoveAll(s=>s.text=="J  水晶");
        if(b.GuideComplete)return;
        float unit=Max(hw/640,hh/360);
        for(int i=0;i<b.GuideCount;i++){
            if(!b.GuideTarget(i,out var a)||!Seen(a.x,a.y))continue;
            bool near=b.GuideNearby(i,a,p);
            float pulse=effects?.5f+.5f*Sin(4.3f*t+i*.32f):.55f;
            var tint=C(0xffda61,.82f+.17f*pulse);
            float radius=g.L==1?1.36f:g.L==4?1.56f:g.L==3?1.12f:g.L==5?.68f:.62f;
            float x=a.x,y=a.y;
            // Keep halos and accent edges behind the player and danger ink.
            int resume=drawOrder;
            drawOrder=92;
            Halo(x,y+.18f,radius*2.98f,A(tint,.25f+.14f*pulse));
            if(effects)Paint(glow,x,y,radius*2.5f,.53f,A(tint,.53f+.18f*pulse));
            drawOrder=resume;
            if(g.L==4){
                // Do not replace the original cyan charge and discharge timer.
                if(b.Plate(i)==1){
                    RectAt(x,y+.063f,3.02f,.042f,tint);
                    RectAt(x,y-.438f,3.06f,.038f,tint);
                    foreach(int sign in signsLR)RectAt(x+sign*1.53f,y-.186f,.039f,.54f,tint);
                }
            }else GuideOutline(b,x,y,tint);
            if(effects)for(int j=0;j<7;j++){
                float v=Repeat(t*.65f+.311f*j+.19f*i,1);
                float xx=x+((j&1)==0?1:-1)*(.72f+.36f*Sin(j+1.27f))*radius+unit*Sin(v*5+j)*3;
                float yy=y+v*(g.L==1?1.12f:.88f);
                float size=unit*(j%3==0?4:2);
                RectAt(xx,yy,size,size,A(tint,.8f*Sin(v*PI)),45);
            }
            if(near){nearbyGuide=i;guideAnchor=a;continue;}
            // Leave the dive reticle and the time-to-counter tag unobstructed.
            if(g.L==4&&b.Plate(i)==2)continue;
            float off=g.L==1?2.6f:g.L==5?2.04f:g.L==2?1.52f:1.19f;
            float pinX=x,pinY=y+off+unit*(5*pulse);
            if(g.L==1)pinX+=x>cx?-.94f:.94f;
            if(g.L==3&&(b.Tracking||b.Locked)&&Abs(b.TargetX-x)<1.45f)pinX+=x<cx?1.36f:-1.36f;
            if(g.L==4&&b.NeonState=="Aim"&&Abs(b.TargetX-x)<1.7f)pinX+=x<cx?1.77f:-1.77f;
            pinY=Min(pinY,cy+hh-136*unit);
            GuidePin(pinX,pinY,unit,pulse);
        }
    }
    void GuideOutline(Battle b,float x,float y,Color tint){
        if(!guideEdge)guideEdge=new Material(Resources.Load<Shader>("FightGuide/Outline"));
        piece=null;
        switch(g.L){
            case 1:
                string key=b.second?"B01tired":"B01weak";
                ArtAt(key,x,y,1.52f,0,Min(b.Elapsed,Art.Duration(key)-.002f),p.x<x?-1:1,tint,true,guideEdge);break;
            case 2:ArtAt("dud",x,y,.71f,0,0,1,tint,false,guideEdge);break;
            case 3:ArtAt("meowlVent",x,-.35f,.51f,2.12f,.01f,1,tint,false,guideEdge);break;
            case 5:ArtAt("starCrystal",x,y,StarCrystalHeight,0,t,1,tint,false,guideEdge);break;
        }
    }
    void GuidePin(float x,float y,float u,float pulse){
        var edge=C(0x281a27);
        Halo(x,y,u*78,A(Gold,.41f+.27f*pulse));
        RectAt(x,y,u*25,u*25,edge,45);
        RectAt(x,y,u*21,u*21,C(0xfff4b2),45);
        RectAt(x,y,u*17,u*17,C(0xffbd3e),45);
        RectAt(x,y+3*u,u*3.7f,u*8.7f,edge);
        RectAt(x,y-5.1f*u,u*3.7f,u*3.6f,edge);
        foreach(int side in signsLR){
            Line(x+side*8*u,y-17*u,x,y-23*u,5*u,edge);
            Line(x+side*8*u,y-17*u,x,y-23*u,2.6f*u,Gold);
        }
    }
}
}
