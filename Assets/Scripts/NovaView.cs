using UnityEngine;
using static UnityEngine.Mathf;
namespace Paws {
public sealed partial class WorldView {
    static readonly Color[] Spectrum={C(0x56E5FF),C(0xFFB52E),C(0x41F6B2),C(0xC8A1FF)};
    // The play area stays fixed while the sky and local tracking lights move.
    void NovaDeck(Battle b){
        float m=b.Center,d=b.Deck;
        Color c=b.room==0?C(0xA78FFF):Spectrum[b.room-1];
        RectAt(m,d+3.92f,18.1f,7.92f,C(0x182540));
        for(int i=0;i<9;i++){
            float x=m-8+2*i;
            RectAt(x,d+3.94f,1.97f,7.8f,C(0x141F37));
            RectAt(x,d+7.82f,1.96f,.055f,A(c,.31f));
            RectAt(x,d+.075f,1.96f,.07f,A(c,.28f));
            RectAt(x,d+7.82f,.32f,.055f,A(c,.85f));
        }
        for(int i=1;i<4;i++)RectAt(m,d+i*1.95f,18,.024f,C(0x1D2B48));
        for(int i=1;i<=82;i++){
            float x=m-8.87f+(i*171%263)*.0675f,y=d+.21f+(i*139%227)*.0328f;
            float q=.27f+.14f*Sin(t*1.6f+i);
            RectAt(x,y,.035f,.035f,A(c,q+.08f));
            if(i%7==0){RectAt(x,y,.115f,.018f,A(c,q));RectAt(x,y,.018f,.128f,A(c,q));}
        }
        Halo(m,d+5.4f,11,A(c,.095f));
    }
    void NovaArena(Battle b){
        BeginNovaFx(b);
        if(b.room==0){
            for(int i=0;i<4;i++){
                float x=b.GateX(i),y=b.GateY(i);
                bool go=b.Unlocked&&i==b.locks,done=i<b.locks;
                Color c=Spectrum[i];
                if(go)Halo(x,y+.55f,3.15f,A(c,.94f));
                piece="L5-boss-v2-v"+(4+i*2);
                ArtAt("portal",x,y,1.14f,1.2f,t,1,go?Color.white:A(c,done?.22f:.65f));
                piece=null;
                if(!done){
                    RectAt(x,y+.54f,.55f,.55f,A(c,go?1:.57f),45);
                    RectAt(x,y+.54f,.20f,.20f,A(Cream,go?1:.77f),45);
                }
                if(go){
                    for(int j=0;j<3;j++)RectAt(x+(x<0?1:-1)*(.94f+j*.20f),y+.54f,.11f,.11f,A(c,.76f+.23f*Sin(t*7+j)),45);
                }
                Tag(x,y+1.48f,(go?"E  ":"")+Battle.Sectors[i]+(done?" · 已破":"门"),go?Cream:done?C(0x8195AB):c);
            }
            StarCore(b,false);
        }
        if(b.room==2&&g.pipes.Count>0){
            Pipes();
            if(!g.RidingPipe){
                Tag(b.PipeX(true)+1.04f,b.PipeY(true)+.92f,"E  管道",Mint);
                Tag(b.PipeX(false),b.PipeY(false)+1.11f,"E  返回",Mint);
            }
        }else if(b.room==2){
            piece="L5-cabins-v2-v21";
            Pipe(b.PipeX(true),b.PipeY(true),.74f,.74f,true,Mint);
            piece="L5-cabins-v2-v22";
            Pipe(b.PipeX(false),b.PipeY(false),.74f,.74f,true,Mint);
            piece=null;
            Tag(b.PipeX(true)+1.04f,b.PipeY(true)+.92f,"E  管道",Mint);
            Tag(b.PipeX(false),b.PipeY(false)+1.11f,"E  返回",Mint);
        }
        foreach(var a in b.Fields)if(a.key!="orb")DrawNovaTell(b,a);
        // The second eight lanes have no Field until the first orb appears.
        // They sit between the first wave's rays, 19 simulation ticks later.
        if(b.Pattern==0&&b.Beat>=19&&b.Beat<Battle.FireAt+19){
            for(int j=-7;j<=7;j+=2){
                float angle=(j+.52f)*.175f;
                WarnNovaLane(b,Sin(angle),-Cos(angle),true);
            }
        }
        foreach(var f in g.foes){piece=f.data.id;Enemy(f);}
        piece=null;
        DrawShots();
        if(!b.Unlocked){
            float x=b.TargetCX,y=b.TargetCY;
            Color c=Spectrum[b.locks];
            Halo(x,y+.62f,2.76f,A(c,.42f+.11f*Sin(4*t)));
            RectAt(x,y+.05f,1.13f,.10f,Ink);
            RectAt(x,y+.077f,.88f,.049f,c);
            piece=b.CrystalNode;
            ArtAt("starCrystal",x,y+.14f+.037f*Sin(4*t),.98f,0,t,1,b.Flash>0?C(0xFF937A):Color.white);
            piece=null;
            RectAt(x,y+1.32f,1.56f,.22f,Ink);
            for(int i=0;i<6;i++)
                RectAt(x+(i-2.5f)*.243f,y+1.32f,.20f,.115f,i<b.Integrity?c:C(0x3F485C));
            if(b.room==0||Abs(p.x-x)<2.3f&&Abs(p.y-y)<1.25f)Tag(x,y+1.74f,"J  水晶",c);
        }
        Color charge=b.Pattern==0?Gold:b.Pattern==1?C(0xFF79BF):Fire;
        Halo(b.x,b.y+.27f,2.52f,A(charge,.42f));
        // The bridge object is inactive in a side room. Draw the saucer in that room's space.
        piece=stage&&b.room==0?stage.Id("boss"):null;
        ArtAt("B05ufo",b.x,b.y-.1f+.052f*Sin(t*3),1.38f,0,t,p.x<b.x?-1:1,null,true);
        piece=null;
        if(b.Beat>=0&&b.Beat<Battle.FireAt&&(!effects||!Vfx(520,b.Beat*.02f,b.x,b.y))){
            float size=.125f+.18f*b.Beat/Battle.FireAt;
            Halo(b.x,b.y,1.57f,charge);RectAt(b.x,b.y,size,size,charge,45);RectAt(b.x,b.y,size*.51f,size*.51f,Cream,45);
        }
        foreach(var a in b.Fields)if(a.key=="orb"&&(!effects||!NovaFieldFx(b,a)))DrawNovaOrb(a);
    }
    void DrawNovaOrb(Battle.Field a){
        float x=a.x,y=a.y,w=a.w;
        Halo(x,y,.93f,A(Fire,.9f));
        Line(x,y,x-.41f*Sin(a.h),y+.41f*Cos(a.h),.083f,A(Gold,.60f));
        RectAt(x,y,w*1.89f,w*1.89f,C(0x77193B),45);
        RectAt(x,y,w*1.52f,w*1.52f,C(0xFF572B),45);
        RectAt(x,y,w,w,C(0xFFF399),45);
        RectAt(x,y,w*.61f,w*.61f,Color.white);
    }
    void DrawNovaTell(Battle b,Battle.Field a){
        float x=a.x,y=a.y,w=a.w,h=a.h;
        if(a.key=="ray"){
            WarnNovaLane(b,w,h,false);
            return;
        }
        if(a.key=="trip"){
            // Timed lasers use a local frame offset. During their safe phase
            // leave only the two hardware tips and a faint standby filament.
            bool idle=a.visualFrame<0||a.visualFrame>=71;
            for(int i=-1;i<=1;i+=2){
                float ex=x+i*w*.5f;
                RectAt(ex,y,.18f,.61f,Ink);RectAt(ex,y,.12f,.53f,C(0x69829D));
                RectAt(ex-i*.058f,y,.065f,.38f,idle?Mint:a.live?Fire:Gold);
            }
            if(idle){Line(x-w*.5f,y,x+w*.5f,y,.034f,A(Mint,.31f),true);return;}
        }
        // Keep the authored filaments behind the readable charge boundary.
        // Live effects retain their original impact, intersection and fade cels.
        if(effects&&!a.live){
            bool vert=h>w;
            if(a.key=="blast")Vfx(528,a.visualFrame*Motor.Dt,x,y,1,w/Battle.BlastRadius,w/Battle.BlastRadius,0,.48f);
            else if(a.key=="trip")Vfx(526,a.visualFrame*Motor.Dt,x,y,1,w/3.96f,1,0,.48f);
            else if(a.key=="grid")Vfx(vert?525:524,b.Beat*Motor.Dt,x,y,1,vert?h/7.8f:w/18,1,vert?90:0,.48f);
        }
        if(a.key=="blast")WarnCircle(x,y,w,a.progress,a.progress>=.72f,a.live);
        else WarnBeam(x,y,w,h,a.progress,a.live);
        if(a.live&&effects)NovaFieldFx(b,a);
    }
}
}
