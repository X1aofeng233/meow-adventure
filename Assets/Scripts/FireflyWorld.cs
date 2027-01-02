using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    // Instanced world effects. All ages are sampled from the original device
    // or cue. No new timers, triggers, physics bodies or random draws.
    void RelicLight(string name,float x,float y){
        int id=name=="shard"?GlowKey.Kshard:name=="yarn"?GlowKey.Kyarn:
               name=="mint"?GlowKey.Kmint:name=="mintBig"?GlowKey.Kbundle:
               name=="gem"?GlowKey.Kgem:name.StartsWith("token")?GlowKey.Ktoken1+Clamp(g.L-1,0,3):GlowKey.KgearDrop;
        float wave=Sin(3.6f*t+x);
        LightAt(id,x,y,.925f+.075f*wave,sy:1+.034f*wave);
    }
    void BurstAt(int key,float x,float y,float age,float duration,float peak=.26f){
        if(!effects||age<0||age>=duration)return;
        float f=age/duration,a=BellCurve(f,peak);
        float s=Lerp(.73f,1.07f,Clamp01(f/peak)*.84f+f*.16f);
        LightAt(key,x,y,a,1,s,s,drift:f);
    }
    void CueLight(string kind,float x,float y,float age){
        if(!effects)return;
        switch(kind){
            case "half":BurstAt(GlowKey.Khalf,x,y,age,.45f);break;
            case "energy":BurstAt(GlowKey.Kenergy,x,y,age,.45f,.4f);break;
            case "heal":BurstAt(GlowKey.Kheal,x,y,age,.923f,.36f);break;
            case "equip":BurstAt(GlowKey.Kequip,x,y,age,.38f,.44f);break;
            case "coin":BurstAt(GlowKey.Kcoin,x,y,age,.563f,.34f);break;
            case "shard":case "token":
                int key=kind=="token"?GlowKey.Kget1+Clamp(g.L-1,0,3):
                    g.L==1?GlowKey.Kshard1:g.L==2?GlowKey.Kshard2:GlowKey.Kget1+Clamp(g.L-1,0,3);
                if(kind=="token"&&g.L==4)key=GlowKey.Ktoken;
                BurstAt(key,x,y,age,.56f,.38f);break;
            case "full":BurstAt(GlowKey.Kfull,p.x,p.y,age,.563f,.3f);break;
            case "button":BurstAt(GlowKey.Kpad,x,y,age,.44f);break;
            case "box":BurstAt(GlowKey.Kcrate,x,y,age,.3f,.32f);break;
            case "bucket":BurstAt(g.L==4?GlowKey.Kbarrel4:GlowKey.Kbarrel5,x,y,age,.32f);break;
            case "arrive":case "depart":
                BurstAt(GlowKey.Kcross,x,y,age,.664f,.19f);break;
            case "wrong":BurstAt(GlowKey.Kshock,x,y+.5f,age,.4f);break;
        }
    }
    void HazardLight(Device d,bool warn,bool hot,float age){
        if(!effects||!hot&&!warn)return;
        float x=d.x,y=d.y;
        float q=warn?Clamp01((d.t-d.safe)/d.warn):Clamp01(age/d.active);
        float a=warn?.42f+.48f*q+.1f*Sin(19*t):.93f+.07f*Sin(25*t);
        int id;
        switch(d.key){
            case "spikes":id=g.L==2?GlowKey.Kspikes2Warn:g.L==3?GlowKey.Kspikes3Warn:GlowKey.Kspikes5Warn;break;
            case "press":
                id=g.L==3?GlowKey.Kpress3Warn:g.L==4?GlowKey.Kpress4Warn:GlowKey.Kpress5Warn;
                if(hot){BurstAt(id+1,x,y,age,.30f,.32f);return;}
                break;
            case "pulse":id=GlowKey.KpulseWarn;break;
            case "gear":id=GlowKey.KgearWarn;break;
            case "laser":id=GlowKey.KlaserWarn;break;
            case "steam":id=GlowKey.KsteamWarn;break;
            case "electric":id=GlowKey.KelectricWarn;break;
            default:return;
        }
        int face=d.key=="gear"&&d.iteration%2!=0?-1:1;
        float angle=d.key=="pulse"?(hot?-q*31:q*28):0;
        float height=d.key=="steam"&&hot?.89f+.11f*SmoothStep(0,1,q*6):1;
        if(d.key=="press")height=(d.a.y-y)/(g.L==5?2:2.25f);
        LightAt(id+(hot?1:0),x,y,a,face,1,height,angle,drift:q*.63f);
    }
    void GateShine(){
        if(!gateFront||!effects||gateOpenedAt<0||gateNumber<1||gateNumber>9)return;
        float age=g.visualTime-gateOpenedAt;
        float a=SmoothStep(0,1,age/.69f)*(.92f+.08f*Sin(t*4));
        LightAt(g.Crossing&&gateNumber==3?GlowKey.Kwalk:GlowKey.Kgate1+gateNumber-1,gateX,gateY,a);
        if(g.Crossing&&gateNumber!=3){
            float q=Clamp01(g.GateElapsed/Game.GateDuration);
            LightAt(GlowKey.Kcross,gateX,gateY,Sin(PI*q),1,1.12f,1.23f,drift:q);
        }
    }
    void SkyLights(float x,float y,float s,float age){
        float q=SmoothStep(0,1,InverseLerp(.24f,1.48f,age));
        float wave=1+.025f*Sin(age*4);
        LightAt(GlowKey.Ksky,x,y,1-q,1,s,s*wave);
        LightAt(GlowKey.Kduet,x,y,q,1,s,s*wave,drift:q*.48f);
    }
    internal void ShopHalo(HudLayer layer,string badge,float x,float y){
        int key=badge=="buyHeal"?GlowKey.KbuyHeal:badge=="buyGear"?GlowKey.KbuyGear:
            badge=="deal"?GlowKey.Kdeal:badge=="poor"?GlowKey.Kpoor:GlowKey.KmaxHp;
        ScreenGlow(layer,key,x,y,65,.92f+.08f*Sin(Time.unscaledTime*6));
    }
}
}
