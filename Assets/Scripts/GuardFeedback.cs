using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    // All ages come from accepted events on the fixed clock. This pass never
    // owns input, camera movement, stun recovery or the boss counter timer.
    void ShieldBehindPlayer(){
        if(g.r.hp>0&&g.BreakAge<.20f&&g.b!=null&&!g.b.transit&&g.b.window>0)
            CrackedShield(hh/360f,g.L==4,g.BreakAge);
    }
    void DrawGuardFeedback(){
        if(g.r.hp<=0||g.Crossing||g.transit!=null||g.b!=null&&g.b.transit)return;
        float pixel=hh/360f;
        if(!g.HurtGuard)return;
        float age=g.HurtAge;
        if(!g.HurtPit&&age<.12f)ShowIncident(pixel,age);
        if(age>.06f||g.HurtPit)ShowRecovery(pixel,age);
    }

    void CrackedShield(float pixel,bool neon,float age){
        // F337 and the two breaks in the rim stay at the intercepted shield.
        // Wu's live body and its timer can already be falling away from it.
        float u=Clamp01((age-.04f)/.16f);
        float ease=1-(1-u)*(1-u);
        float alpha=(1-u)*(g.HurtAge<.12f?.52f:1);
        float x=g.BreakX,y=g.BreakY;
        Color rim=C(neon?0xa991ff:0x39d8ff,alpha);
        Color glint=C(neon?0xe2fcff:0xfff5b6,alpha);
        foreach(int side in signsLR){
            // Leave the central weak sprite, paw marker and J timer uncovered.
            float edge=x+side*(.98f+.44f*ease);
            float bottom=y+(neon?.08f:.26f)+.12f*ease;
            float extend=neon?.94f:1.21f;
            Vector2 point=new Vector2(edge,bottom);
            for(int i=1;i<=5;i++){
                float offset=i==1?.21f:i==2?.12f:i==3?.33f:i==4?.26f:.13f;
                var end=new Vector2(edge+side*offset,bottom+extend*i*.2f);
                Line(point.x,point.y,end.x,end.y,3.6f*pixel,rim);
                Line(point.x,point.y,end.x,end.y,1.45f*pixel,glint);
                point=end;
            }
            if(effects){
                for(int i=0;i<2;i++){
                    float sx=edge+side*(.39f+i*.13f+.26f*ease);
                    float sy=bottom+extend*(.32f+.45f*i)+.24f*ease;
                    float angle=side*(29+51*i+u*95);
                    RectAt(sx,sy,8*pixel,4*pixel,rim,angle);
                    RectAt(sx,sy+pixel,5*pixel,1.8f*pixel,glint,angle);
                }
            }
            if(!neon)continue;
            // Two low zigzags retreat towards the edges of the live plate.
            float elbow=x+side*(.51f+.74f*ease);
            float tip=x+side*(1.21f+.18f*ease);
            Line(elbow,y+.08f,edge,y+.2f,2.5f*pixel,rim);
            Line(edge,y+.2f,tip,y+.08f,2*pixel,glint);
        }
    }

    void ShowIncident(float pixel,float age){
        float u=Clamp01(age/.12f);
        float alpha=Clamp01((.12f-age)/.06f);
        Color outline=C(0xb8264b,alpha),inner=C(0xffc29a,alpha);
        float dx=g.HurtX,dy=g.HurtY;
        if(effects){
            float angle=Atan2(dy,dx);
            LightAt(GlowKey.KHurt,p.x+.641f*Cos(angle),p.y+.37f+.52f*Sin(angle),alpha,angle:angle*Rad2Deg);
        }
        if(dy<-.88f){
            // Sparks bracket the foot rather than obscuring a platform edge.
            foreach(int side in signsLR){
                float x=p.x+side*(.23f+3*pixel*(1-u)),y=p.y+3*pixel;
                Line(x,y,x+side*.11f,y+8*pixel,4*pixel,outline);
                Line(x,y+pixel,x+side*.10f,y+9*pixel,2*pixel,inner);
                RectAt(x+side*.13f,y+12*pixel,3*pixel,3*pixel,inner,45);
            }
            return;
        }
        if(dx==0&&dy==0){
            // A centred explosion has no reliable left or right origin.
            foreach(int side in signsLR)IncidentArc(side,0,pixel,u,outline,inner,true);
        }else IncidentArc(dx,dy,pixel,u,outline,inner,false);
    }

    void IncidentArc(float dx,float dy,float pixel,float u,Color outline,Color inner,bool small){
        // A concave coral line closes towards the fur by three screen pixels.
        // dx,dy is normalized once at impact. Turning cannot flip the arc.
        Vector2 normal=new Vector2(dx,dy),across=new Vector2(-dy,dx);
        float radius=Lerp(.58f,.46f,Abs(dy))+3*pixel*(1-u);
        Vector2 center=new Vector2(p.x,p.y+.37f)+normal*radius;
        float size=small?6:10;
        Vector2 prev=center-across*(size*pixel)-normal*(4*pixel);
        for(int i=1;i<=6;i++){
            float v=i/3f-1;
            var end=center+across*(size*pixel*v)-normal*(4*pixel*v*v);
            var a=prev+normal*(1.2f*pixel);
            var b=end+normal*(1.2f*pixel);
            Line(a.x,a.y,b.x,b.y,4*pixel,outline);
            Line(prev.x,prev.y,end.x,end.y,2.2f*pixel,inner);
            prev=end;
        }
        if(small)return;
        Vector2 tip=center+normal*(6*pixel);
        RectAt(tip.x,tip.y,4*pixel,4*pixel,inner,45);
        if(effects){
            var flare=tip+normal*(5*pixel);
            RectAt(flare.x,flare.y,2.6f*pixel,2.6f*pixel,outline,45);
        }
    }

    void ShowRecovery(float pixel,float age){
        float appear=g.HurtPit?1:Clamp01((age-.06f)/.10f);
        float left=Clamp01(g.invul/.20f);
        float radius=.515f-(1-left)*3*pixel;
        float span=.28f+.61f*left;
        float x=p.x,y=p.y+.36f;
        // Body opacity stays steady. The end brackets contract according to
        // actual immunity, disappearing on its first unprotected tick.
        if(effects&&left>0)
            Strip("fx/guard",x,y,radius*2,radius*2,age,1,A(Color.white,.24f*appear*left));
        if(effects&&left>0)LightAt(GlowKey.KGuard,x,y,appear*left,sx:radius/.515f,sy:radius/.515f);
        Color rim=C(0x66defd,.74f*appear),pin=C(0xebffff,.92f*appear);
        foreach(int side in signsLR){
            Vector2 prev=new Vector2(x+side*radius*Cos(span),y-radius*Sin(span));
            for(int i=1;i<=8;i++){
                float a=span*(i*.25f-1);
                var end=new Vector2(x+side*radius*Cos(a),y+radius*Sin(a));
                Line(prev.x,prev.y,end.x,end.y,1.8f*pixel,rim);
                prev=end;
            }
            RectAt(x+side*radius,y,3.5f*pixel,3.5f*pixel,pin,45);
        }
    }
}
}
