using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    // Effects use a fixed canvas. Trimming each frame would erase expansion and motion.
    void Strip(string key,float x,float y,float w,float h,float clock,int dir=1,Color? tint=null){
        var sprite=Art.Get(key,clock);
        if(!sprite)return;
        var frame=sprite.bounds.size;
        Paint(sprite,x,y,w/frame.x,h/frame.y,tint??Color.white,dir<0);
    }
    void Pipe(float x,float y,float w,float h,bool open,Color tint){
        ArtAt("pipe",x,y,h,w,0,1,tint);
        if(open)Strip("fx/pipe",x,y+h*.84f,1.21f,.78f,t);
    }
    void PeaceBehindPlayer(){
        if(!g.won || g.L>4)return;
        foreach(var cue in g.cues){
            if(cue.id!="peace" || cue.room!=g.room)continue;
            float a=g.visualTime-cue.at;
            if(a<1.54f)ArtAt("B0"+g.L+"peace",cue.x,cue.y,g.L==3?1.7f:1.48f,0,Min(.718f,a),cue.dir,A(Color.white,Clamp01((1.54f-a)*1.65f)),true);
        }
    }
    void Sparks(){
        foreach(var cue in g.cues){
            if(cue.room!=g.room||!Seen(cue.x,cue.y,3))continue;
            float x=cue.x,y=cue.y,a=g.visualTime-cue.at,w=cue.size;
            switch(cue.id){
                case "foe/vanish":if(a<.24f)Strip(cue.id,x,y,.84f,.84f,a);break;
                case "bossHit":
                    if(w>0&&a<.22f){
                        if(effects)Vfx(38,MobClock(a),x,y,cue.dir);
                        else Strip("fx/hit",x,y,1.32f,1.32f,a);
                    }
                    break;
                case "half":if(a<.45f)Strip("fx/half",x,y,1.18f,1.18f,a);break;
                case "energy":if(a<.45f)Strip("fx/nova",x,y+.45f,1.92f,1.37f,a);break;
                case "heal":if(a<.923f)Strip("fx/heal",x,y+.32f,1.65f,1.65f,a);break;
                case "equip":if(a<.38f)Strip("fx/deal",x,y+.65f,.9f,.9f,a);break;
                case "coin":if(a<.563f)Strip("fx/coin",x,y+.25f,1.15f,1.15f,a);break;
                case "token":case "shard":
                    if(a<.56f)Strip("fx/token"+g.L,x,y+.86f,1.75f,2.34f,a);break;
                case "full":if(a<.563f)Strip("fx/full",p.x,p.y+1.11f,1.62f,1.22f,a);break;
                case "bell":case "button":
                    if(a<.44f)Strip("fx/ring",x,y+.12f,1.85f,.98f,a*.72f);break;
                case "box":
                    if(a<.555f)Strip("fx/crate",x,y+.39f,1.34f,1.2f,.8f+a,1,A(Color.white,Clamp01((.555f-a)*5)));
                    goto case "impact";
                case "impact":case "bucket":
                    if(cue.id!="bucket"&&a<.3f)Strip("fx/dust",x,y+.29f,Max(2,w*1.48f),1.08f,a);
                    if(cue.id=="bucket"&&a<.32f)Strip("fx/bucket",x,y+.58f,w*1.24f,1.91f,.67f+a);
                    break;
                case "land":if(effects&&w!=2&&a<.3f)Strip("fx/dust",x,y+.2f,1.72f,.84f,a,cue.dir);break;
                case "double":if(!effects&&a<.32f)Strip("fx/ring",x,y,1.92f,.89f,a);break;
                case "depart":case "arrive":
                    if(a<.664f)Strip("fx/cross",x,y+.7f,1.52f,1.96f,a);
                    if(a<.15f)Strip("fx/warp",x,y+.47f,1.68f,1.22f,a);break;
                case "enter":case "exit":if(a<.45f)Strip("fx/pipe",x,y+.6f,1.65f,1.16f,a);break;
                case "peace":
                    if(g.L==5&&a<1.54f){
                        // The last guardian may retreat right on the core's landing spot.
                        bool atCore=Abs(x-g.RewardX)<1.28f;
                        float opacity=atCore?1-SmoothStep(0,1,InverseLerp(.32f,.66f,a)):Clamp01((1.54f-a)*1.65f);
                        ArtAt("B05peace",x,y,1.48f,0,Min(.718f,a),cue.dir,A(Color.white,opacity),true);
                    }
                    break;
                case "pit":
                    if(a<.5f)DrawDressed(g.r.power>0?"superPit":"pit",x,y,a,cue.dir,Color.white,false);
                    break;
                case "wrong":if(a<.4f)Strip("fx/zap",x,y+.5f,1.8f,1.8f,a);break;
                case "breath":
                    if(a<.31f)Strip("fx/"+cue.id,x,y+.3f,w*1.09f,1.68f,
                        .82f+a,cue.dir,A(Color.white,1-a/.31f));break;
                case "starline":if(g.L==5&&effects)break;
                    if(a<.3f)Strip("fx/starline",x,y+.33f,w,1.52f,.9f+a,1,A(Color.white,1-a/.3f));break;
            }
        }
    }
    // Preserve the two-person scene's 320x144 layout. Reuse the dressed
    // 160x120 player at the left-hand pivot so gear stays on for the finale.
    void Finale(){
        float a=2-g.ending,s=Min(hw/185,hh/116);
        RectAt(cx,cy,hw*2.1f,hh*2.1f,C(0x0D172D));
        Halo(cx,cy,300*s,C(0x3673AF,.68f));
        Halo(cx-80*s,cy-27*s,137*s,C(0xE68D38,.45f));
        Halo(cx+107*s,cy-27*s,143*s,C(0x37B798,.58f));
        Strip("fx/sky",cx,cy+39*s,320*s,66*s,a);
        Strip("fx/duet",cx+58*s,cy-33*s,204*s,78*s,a);
        DrawDressed(g.r.power>0?"superPurr":"purr",cx-80.5f*s,cy-57*s,a,1,Color.white,false,55*s);
    }
    void Player(){
        float x=p.x,y=p.y,now=g.visualTime;
        int dir=p.face;
        bool power=g.r.power>0;
        float clock=now;
        string k="idle";
        if(g.transit!=null||g.b!=null&&g.b.transit){
            bool portal=g.transit!=null&&g.transit.key=="portal";
            float a=g.transit!=null?(portal?.15f:.85f)-g.warp:g.b.Elapsed;
            k=portal?"portalRide":a<.2f?"enter":"tunnel";
            clock=k=="tunnel"?Min(.448f,a-.2f):a;
        }
        else if(g.hitFlash>0&&g.Since("return")>.17f){k="hurt";clock=.16f-g.hitFlash;}
        else if(g.act!=""){
            k=g.act=="recover"?"roll":g.act;clock=g.actTime;
            if(k=="j3"&&g.Since("follow")<.14f){k="follow";clock=g.Since("follow");}
            else if(k[0]=='j')clock+=g.AttackLeadCorrection;
            dir=g.AttackDirection;
        }
        else if(g.glide>0){k="glide";clock=3-g.glide;}
        else if(p.vine!=null)k=g.vineMotion>0?"climb":g.vineMotion<0?"slide":"hang";
        else if(g.Since("exit")<.2f){k="exit";clock=g.Since("exit");}
        else if(g.Since("leap")<.2f){k="leap";clock=g.Since("leap");}
        else if(g.Since("drop")<.18f){k="drop";clock=g.Since("drop");}
        else if(g.Since("return")<.64f&&p.floor!=null&&Abs(p.vx)<.25f){k="return";clock=g.Since("return");}
        else if(g.Since("pull")<.4f&&Abs(p.vx)<.5f){k="pull";clock=g.Since("pull");}
        else if(power&&g.Since("transform")<.856f&&p.floor!=null&&Abs(p.vx)<.25f){k="transform";clock=g.Since("transform");}
        else if(p.floor==null){
            k=p.vy>0?(p.jumps==2?"double":"jump"):"fall";
            if(p.vy>0)clock=Min(g.Since(k),Art.Duration(k)-.002f);
        }
        else if(p.landing>0){k="land";clock=g.Since("land")*.312f/p.landTime;}
        else if(Abs(p.vx)>.1f)k="run";
        string clip=power&&k!="transform"?(k=="idle"?"super":"super"+char.ToUpperInvariant(k[0])+k.Substring(1)):k;
        Color cat=g.hitFlash>0?C(0xFFBEA0):Color.white;
        if(g.invul>0&&g.hitFlash<=0&&!g.HurtGuard){
            if(!effects||(k!="roll"&&k!="dash"))Strip("fx/guard",x,y+.4f,1.26f,1.26f,1-g.invul,1,A(Color.white,.64f));
        }
        if(k=="tunnel")cat.a=.35f;
        if(p.floor!=null)Paint(glow,x,y,.96f,.14f,A(Ink,.85f));
        if(!power)Halo(x,y+.34f,1.46f,C(0xFFEDAC,.26f));
        if(power&&!effects)Strip("fx/feet",x,y+.17f,1.47f,1.03f,now,1,A(Color.white,Clamp01(g.r.power/.4f)));
        if(power&&g.hitFlash<=0){
            float rise=g.Since("transform")/.22f;
            if(rise<1){
                float glowY=y+.07f+rise*.76f;
                Halo(x,glowY,1.33f,C(0xFFD23E,.44f*(1-rise)));
                for(int i=-1;i<=1;i+=2){
                    float edge=x+i*(.33f+.19f*Sin(PI*rise));
                    RectAt(edge,glowY,.055f,.22f,C(0xFFE470,1-rise*.6f),i*14);
                    RectAt(edge,glowY+.09f,.095f,.095f,C(0xFFF4AD,1-rise),45);
                }
            }
        }
        if(effects&&g.boost>0&&g.r.Suit==2&&k=="run")Strip("fx/leaf",x-.54f*dir,y+.28f,.48f,.48f,.75f+Repeat(now,1));
        if(!effects&&(k=="roll"||k=="dash")){
            if(clock<.24f)Strip("fx/"+k,x-dir*.56f,y+.32f,1.78f,.93f,clock,dir);
            if(k=="roll"&&g.r.set[2]==4)Halo(x,y+.4f,2,Themes[4]);
        }
        if(!effects&&k=="hiss")Strip("fx/hiss",x,y+.41f,8.05f,8.05f,clock,dir,A(Color.white,(nearWarning?.36f:.68f)*(1-InverseLerp(.1f,.3f,clock))));
        if(!effects&&k=="slam"&&clock>=.25f){
            var tint=A(Color.white,(nearWarning?.55f:1)*(1-InverseLerp(.36f,.55f,clock)));
            Strip("fx/shock",x+dir*2,y+.85f,4.05f,1.88f,clock-.25f,dir,tint);
            if(g.L==4&&g.b!=null)Strip("fx/shock",x-dir*2,y+.85f,4.05f,1.88f,clock-.25f,-dir,tint);
        }
        if(k=="glide")SpiritWing(0,dir);
        if(effects)PlayerInk(0,k,dir);
        float bodyX=x,bodyY=y;
        ContactPose(k,dir,ref clock,ref bodyX,ref bodyY);
        DrawDressed(clip,bodyX,bodyY,clock,dir,cat);
        if(effects)PlayerInk(1,k,dir);
        if(k=="glide")SpiritWing(1,dir);
        if((!power&&!effects&&(k=="j1"||k=="j2"||k=="j3"))||k=="follow"){
            float age=clock-(k=="j1"?.1f:k=="j3"?.14f:k=="follow"?0:.12f);
            float width=1.66f*(1+.12f*g.r.Mod(1,0));
            if(age>=0&&age<.16f&&age<Art.Duration("fx/"+k))
                Strip("fx/"+k,x+dir*width*.57f,y+.48f,width,1.16f,age,dir,A(Color.white,1-InverseLerp(.06f,.16f,age)));
        }
    }
}
}
