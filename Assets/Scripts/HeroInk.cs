using UnityEngine;
using static UnityEngine.Mathf;
namespace Paws {
public sealed partial class Game {
    internal struct PaintEvent {
        public int face;
        public float at,x,y,scale;
    }
    internal struct MotionPoint {
        public float x,y,at,flap,clock;
        public int kind,face;
        public bool power;
    }
    internal sealed class HeroHistory {
        public readonly PaintEvent[] clips=new PaintEvent[35];
        public readonly MotionPoint[] trail=new MotionPoint[48];
        public Motor body;
        public int version,count,head;
        public float startX,powerAge,previousPower,off=-99,wingFold=-99;
        public bool wingOpen;
        public void Add(int id,float at,float x,float y,int face,float scale=1){
            clips[id]=new PaintEvent{at=at,x=x,y=y,face=face,scale=scale};
        }
    }
    internal HeroHistory inkHero;
    internal float InkLead=>actTime-start;
    internal int InkClaws=>claws;
    partial void Swung(int arc){
        inkHero.Add(10+arc,visualTime,p.x,p.y,dir,1+.12f*r.Mod(1,0));
    }
    partial void SampleMotion(float oldX,float oldY,bool grounded){
        if(inkHero==null||inkHero.body!=p||inkHero.version!=version)
            inkHero=new HeroHistory{body=p,version=version};
        var h=inkHero;
        if(glide<=0&&h.wingOpen)h.wingFold=visualTime;
        h.wingOpen=glide>0;
        if(r.power>0){
            if(h.previousPower<=0)h.powerAge=Since("transform")<.1f?0:1.7f;
            else h.powerAge+=Motor.Dt;
        }else if(h.previousPower>0)h.off=visualTime;
        h.previousPower=r.power;
        if(p.Jumped){
            int id=p.jumps==2?22:21;
            h.Add(id,visualTime,oldX,oldY,p.face);
            if(id==21)h.clips[22]=default;
        }
        if(p.Landed)h.Add(p.boosted?24:23,visualTime,p.x,p.y,p.face);
        int kind=act=="dash"?14:act=="roll"?20:glide>0?28:0;
        if(kind==20||kind==14){
            if(actTime<.03f)h.startX=oldX;
            float dist=Abs(p.x-h.startX),expected=kind==14?4:2.6f;
            h.Add(kind,visualTime-actTime,p.x,p.y,dir,Clamp(dist/Max(.01f,expected*actTime/.24f),.19f,1.25f));
        }
        if(act=="slam"&&actTime<=.261f)h.Add(15,visualTime-actTime,p.x,p.y,dir,actTime>=.25f?2:1);
        else if(act!="slam"&&h.clips[15].scale==1)h.clips[15]=default;
        if(act=="hiss"&&actTime<.03f)h.Add(16,visualTime-actTime,p.x,p.y,dir);
        if(kind!=0){
            var pt=new MotionPoint{at=visualTime,x=p.x,y=p.y,face=kind==28?p.face:dir,flap=3-glide,
                kind=kind,clock=actTime,power=r.power>0};
            h.trail[h.head]=pt;
            h.head=(h.head+1)%h.trail.Length;
            h.count=Min(h.count+1,h.trail.Length);
        }
    }
}

public sealed partial class WorldView {
    void PlayerInk(int layer,string pose,int face){
        var h=g.inkHero;
        if(h==null||h.version!=g.version||p!=h.body||g.transit!=null||(g.b!=null&&g.b.transit))return;
        float now=g.visualTime;
        if(g.r.power>0){
            float time=h.powerAge;
            float end=Clamp01(g.r.power/.4f),fade=g.hitFlash>0?.12f:1;
            if(time<1.7f)Vfx(17,MobClock(time),p.x,p.y+.68f,face,alpha:fade*Lerp(1,.3f,InverseLerp(.14f,.24f,time)),layer:layer);
            else Vfx(18,MobClock(Repeat(time-1.7f+.0001f,2.1f)),p.x,p.y+.68f*end,face,
                     .6f+.4f*end,.4f+.6f*end,alpha:fade*.68f*end,layer:layer);
        }else if(g.r.power<=0&&now-h.off<.34f)Vfx(19,MobClock(now-h.off),p.x,p.y+.68f,face,alpha:.62f,layer:layer);
        if(pose=="j1"||pose=="j2"||pose=="j3"){
            int id=pose=="j1"?10:pose=="j2"?11:12;
            float lead=g.InkLead+.08f;
            if(g.InkClaws==0)Vfx(id,lead,p.x+face*.84f*(1+.12f*g.r.Mod(1,0)),p.y+.58f,face,1+.12f*g.r.Mod(1,0),layer:layer);
        }
        for(int id=10;id<=24;id++){
            ref var s=ref h.clips[id];
            if(s.face==0)continue;
            float age=MobClock(now-s.at);
            if(age<0||age>1.17f)continue;
            float x=s.x,y=s.y;
            int d=s.face;
            if(id<=13){
                if(age>.16f||g.act=="roll"||g.hitFlash>0)continue;
                if(age<.071f&&g.act.StartsWith("j")){x=p.x;y=p.y;}
                float alpha=1-InverseLerp(.045f,id==12?.085f:.16f,age);
                Vfx(id,age+.08f,x+.84f*d*s.scale,y+.58f,d,s.scale,alpha:alpha*(id==12?.68f:1),layer:layer);
            }else if(id==14||id==20){
                if(age<.24f&&g.act!=(id==14?"dash":"roll"))continue;
                bool active=g.act==(id==14?"dash":"roll");
                if(active){x=p.x;y=p.y;}
                Vfx(id,age,x,y+(id==14?.38f:.35f),d,s.scale,layer:layer);
            }else if(id==15){
                // A cancelled wind-up must never reach the impact exposure.
                if(g.act!="slam"&&s.scale==1)continue;
                float alpha=(1-.8f*InverseLerp(.34f,.42f,age))*(1-InverseLerp(.5f,.68f,age));
                if(nearWarning)alpha*=layer==0?.45f:.68f;
                Vfx(15,age,x+1.86f*d,y+.85f,d,alpha:alpha,layer:layer);
                if(g.L==4&&g.b!=null&&age>=.25f)Vfx(15,age,x-1.86f*d,y+.85f,-d,alpha:.78f*alpha,layer:layer);
            }else if(id==16)Vfx(id,age,x,y+.4f,d,alpha:(nearWarning?.46f:.74f)*(1-InverseLerp(.09f,.36f,age)),layer:layer);
            else if(id==21)Vfx(id,age,x,y+.30f,d,layer:layer);
            else if(id==22)Vfx(id,age,x,y+.40f,d,layer:layer);
            else if(id==23||id==24)Vfx(id,age,x,y+.39f,d,layer:layer);
        }
        if(pose=="kick"&&g.actTime>=.119f&&g.actTime<.329f)
            LightAt(GlowKey.KPush,p.x+.69f*face,p.y+.39f,BellCurve((g.actTime-.119f)/.21f),face,layer:layer);

        if(layer!=0)return;
        if(p.vy>0&&p.floor==null&&g.glide<=0){
            bool twice=p.jumps==2;
            var m=h.clips[twice?22:21];
            if(m.face!=0)Vfx(twice?26:25,MobClock(now-m.at)+.02f,p.x,p.y-.23f,p.face);
        }
        if(p.vy< -1&&p.vine==null&&g.glide<=0&&p.floor==null&&p.jumps>0)
            Vfx(27,.22f*Clamp01((-p.vy-2)/7),p.x,p.y+.44f,p.face);
        // SpiritWing stays attached for the full glide.
        Trails(h,now);
    }
    void Trails(Game.HeroHistory h,float now){
        int size=h.trail.Length;
        for(int j=h.count;j>0;j--){
            int slot=(h.head+size-j)%size;
            ref var m=ref h.trail[slot];
            float age=MobClock(now-m.at);
            if(age<0||age>.9f)continue;
            if(m.kind!=28){
                bool roll=m.kind==20;
                if(age<.02f||age>(roll?.12f:.22f)||RoundToInt(age*50)%2==0||m.clock>=.2399f)continue;
                if(roll&&age<.05f)continue;
                float fade=Clamp01(1-age/(roll?.142f:.222f));
                Color color=roll?C(0xFFC476,.36f*fade):C(0x74F6FF,.61f*fade*fade);
                string k=m.power?(roll?"superRoll":"superDash"):(roll?"roll":"dash");
                DrawDressed(k,m.x,m.y,m.clock,m.face,color,false);
                continue;
            }
            int tick=RoundToInt(m.flap*50);
            float wing=h.wingOpen?1:1-InverseLerp(.02f,.12f,now-h.wingFold);
            if(wing<=0)continue;
            float drift=Cos(10.472f*m.flap);
            float x=m.x-.57f*m.face,y=m.y+.89f+.238f*drift;
            if(tick%6==1&&age<.56f){
                float s=.44f+.18f*Cos(tick*.71f);
                LightAt(GlowKey.KGlint,x-(.41f+age*.74f)*m.face,y-.16f+age*.28f,
                    wing*(1-age/.56f),1,s,s,angle:age*70);
            }
            if(j==1||age>.66f)continue;
            ref var n=ref h.trail[(slot+1)%size];
            if(n.kind!=28||n.at-m.at>.031f||n.face!=m.face)continue;
            float k0=1-age/.68f,alpha=.23f*k0*k0*wing;
            for(int band=0;band<2;band++){
                float Y(Game.MotionPoint v,float a)=>v.y+(band==0?.89f:.63f)+(.18f+.05f*band)*Cos(10.472f*v.flap-.48f*band)+a*(band==0?.32f:-.15f);
                Line(x-age*.44f*m.face,Y(m,age),n.x-(.57f+(age-.02f)*.44f)*n.face,Y(n,age-.02f),
                    (.025f+.048f*k0)*(band==0?1:.71f),C(band==0?0x89EDFF:0xD0B5FF,alpha));
            }
        }
    }
}
}
