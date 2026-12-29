using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    internal const float CoreReleaseDelay=.20f;
    void StarCore(Battle b,bool released){
        // Both halves are fixed to the bridge. The core alone hovers and descends.
        const float px=12.4f/720f;
        float age=g.CoreTicks*Motor.Dt;
        float u=SmoothStep(0,1,Clamp01((age-CoreReleaseDelay)/.58f));
        bool showLock=!released||!g.CoreReady;
        float clock=released?age:t;
        float lockY=b.CoreY+.55f;
        if(showLock)Strip(released?"coreBackOpen":"coreBack",b.CoreX,lockY,224*px,160*px,clock);
        float x=Lerp(b.CoreX,g.RewardX,u);
        float y=Lerp(b.CoreY,.16f,u);
        // Keep the reward visible above a cat standing directly under it.
        // Its interaction point remains fixed at the centre of the deck.
        if(released){
            float near=1-SmoothStep(0,1,InverseLerp(.32f,1.06f,Abs(p.x-x)));
            y=Max(y,.16f+.70f*near);
        }
        y+=Lerp(2*px,.065f,u)*Sin(3.6f*t);
        Halo(x,y+.53f,3.3f,A(Ice,Lerp(.24f,.53f,u)));
        ArtAt("matching",x,y,Lerp(1.10f,.94f,u));
        if(showLock)Strip(released?"coreFrontOpen":"coreFront",b.CoreX,lockY,224*px,160*px,clock);
        if(released&&u>.5f)Tag(x,y+1.49f,g.CanWakeCore?"E  唤醒核心":"九命核心",Ice);
    }
    void BossActor(Battle b){
        if(g.L==4){NeonCast(b);return;}
        if(g.L==2){
            ForestArt(b);
            if(!b.visible&&b.WuPush)WuFlight(b);
        }
        if(g.L<=3)BossInk(b,0);
        if(!b.visible){if(g.L<=3)BossInk(b,1);return;}
        if(g.L==5)StarCore(b,false);
        float h=g.L==5?(b.landed?1.4f:1.88f):g.L==3?1.7f:1.52f;
        int face=p.x<b.x?-1:1;
        string pose="";
        float a=b.Elapsed,clock=a;
        bool loop=false;
        if(b.window>0){
            pose=g.L==1&&b.second?"tired":g.L==5&&b.Opening=="High"?"low":g.L==5&&b.Opening=="Echo"?"slip":"weak";
            Halo(b.x,b.y+.67f,3.85f,A(Gold,.65f));
            if(g.Since("bossHit")<.21f){pose="hurt";clock=g.Since("bossHit");}
        }else switch(b.step){
            case "Shift":pose=g.L==5?"hurt":"shift";clock=g.L==5?a*.37f:a;break;
            case "Pounce":case "Jump":
                pose=b.FollowUp?"extra":"attack";face=b.Facing;
                if(b.step=="Jump")clock+=b.FollowUp?.85f:1;break;
            case "Sweep":case "Swipe":case "Recover":
                pose="alt";face=b.Facing;
                clock=b.step=="Sweep"?a:b.step=="Swipe"?.8f+a:1+a*1.68f;break;
            case "TrackA":case "PalmA":case "TrackB":case "PalmB":
                pose="attack";face=b.Facing;
                clock=b.step.StartsWith("Track")?b.Progress:1+.498f*b.Progress;break;
            case "WaveTell":case "Wave":case "Ambush":
                pose="shock";clock=b.Progress*(Art.Duration("B02shock")-.002f);break;
            case "VineTell":case "VineSwipe":
                face=b.Side;pose="alt";clock=b.step=="VineTell"?b.Progress:1+.648f*b.Progress;break;
            case "PlungeAim":case "Plunge":case "ImpactHold":
                pose="extra";clock=b.step=="PlungeAim"?b.Progress:b.step=="Plunge"?1+.25f*b.Progress:1.25f+.148f*b.Progress;break;
            case "SteamPrep":case "SteamLift":
                if(b.FanWarning||b.FanLive&&b.SteamFrame<70){
                    pose="extra";
                    clock=b.FanWarning?.38f+.62f*(b.SteamFrame-Battle.FanTell)/(Battle.FanLaunch-Battle.FanTell):
                        1.012f+(b.SteamFrame-Battle.FanLaunch)*.015f;
                }
                else if(b.y<6.5f){pose="alt";clock=.9f+a*.6f;}
                else loop=true;
                break;
            case "SteamAim":pose="attack";clock=.18f+.55f*b.Progress;break;
            case "SteamFeint":pose="attack";clock=.78f+.25f*Sin(PI*b.Progress);break;
            case "SteamLock":pose="attack";clock=.92f+.62f*b.Progress;face=b.Facing;break;
            case "SteamFall":pose="hurt";clock=a*.7f;break;
            case "Intro":case "Shield":case "Door":
                loop=true;
                break;
            case "Descend":pose="descend";h=2.45f;break;
            case "Low":case "High":pose="alt";clock=.9f*b.Progress;break;
            case "Stars":pose="twin";break;
            case "Rush":case "RushMove":pose="attack";face=b.Facing;if(b.step=="RushMove")clock+=.95f;break;
            case "Echo":pose="slip";break;
            default:loop=true;break;
        }
        string key="B0"+g.L+pose;
        if(!loop)clock=Min(clock,Art.Duration(key)-.002f);
        if(g.L==5&&b.landed)face=-face;
        piece=stage?stage.Id("boss"):null;
        ArtAt(key,b.x,b.y,h,0,clock,face,g.Since("bossHit")<.095f?C(0xFFADA0):Color.white,true);
        piece=null;
        if(g.L<=3)BossInk(b,1);
        if(b.window>0&&!(g.L==2&&b.second&&(b.WuShield||b.WuSeconds>0))){
            ArtAt("fx/paw",b.x,b.y+h+.08f,.54f,0,a);
            if(g.L!=3)Tag(b.x,b.y+h+.91f,"J  "+(g.L==2?CeilToInt(b.window*10-.001f)*.1f:b.window).ToString("0.0")+" s",Gold);
        }
        if(g.L==2&&!b.second&&b.WuPush)WuFlight(b);
    }

    void ForestArt(Battle b){
        if(g.won)foreach(var n in g.map.actors)if(n.name=="伏击点"){
            piece=n.id;
            Battle.WuBushSize(g.map.tiles,n.x,n.y,out float bushW,out float bushH);
            ArtAt("bush",n.x,n.y,bushH,bushW);
        }
        foreach(var v in g.vines){
            piece=v.id;
            for(float offset=0;offset<v.h;offset+=.65f)
                ArtAt(offset==0?"vineEnd":"vine",v.x,v.y+offset,Min(.69f,v.h-offset+.03f),.32f);
            ArtAt("vineTop",v.x,v.y+v.h-.44f,.48f,.58f);
            if(Abs(p.x-v.x)<1.5f&&p.vine==null)Tag(v.x,v.y+.25f,"W  抓藤",Mint);
        }
        piece=null;
        foreach(var m in b.marks){
            float x=m.x,y=m.y;
            switch(m.kind){
                case "bush":
                    bool rustle=m.phase==1;
                    if(rustle)Halo(x,y+m.h*.45f,3,Gold);
                    ArtAt("bush",x+(rustle?.06f*Sin(t*43):0),y,m.h,m.w,0,1,rustle?Gold:Color.white);
                    if(rustle){
                        ArtAt("fx/alert",x,y+m.h+.2f,.65f,0,t);
                        if(!effects)Strip("fx/leaf",x-.52f,y+m.h+.02f,.57f,.57f,Repeat(t,1.95f));
                    }
                    break;
                case "carrier":
                    ArtAt("E08",x,y,.94f,0,t,p.x<x?-1:1,Color.white,true);
                    ArtAt("dud",x+.36f,y+.57f,.52f);
                    if(effects&&m.phase==1)Vfx(333,Clamp(1.2f-b.Fuse,0,1.2f),x,y);
                    RectAt(x,y+1.19f,1.36f,.115f,Ink);
                    float bar=1.3f*Clamp01(b.Fuse/6.5f);
                    RectAt(x-.65f+bar*.5f,y+1.19f,bar,.068f,m.phase==1?Fire:Gold);
                    Tag(x,y+1.62f,"J  携弹怪",m.phase==1?Fire:Gold);
                    break;
                case "lit":
                    ArtAt("bomb",x,y,m.h);
                    if(effects)Vfx(334,Clamp(-b.InkFuse,0,1),x,y);
                    Tag(x,y+1.23f,"快撤",Fire);
                    break;
                case "dud":
                    if(b.WuPush)break;
                    Halo(x,y+.31f,1.85f,Mint);
                    ArtAt(m.phase==3?"armed":"dud",x,y,m.h);
                    if(!g.won)WuDud(x,y);
                    break;
                case "burst":
                    if(!effects)Strip("fx/nova",x,y+.65f,3.3f,2.3f,b.BlastAge*2);
                    break;
            }
        }
        if(b.step=="VineTell"||b.step=="VineSwipe"){
            WarnVine(b);
            Line(0,12,b.x,b.y+1.14f,.115f,C(0x1B4939));
            Line(0,12,b.x,b.y+1.14f,.057f,C(0x8DCC63));
        }
    }
    // The outlined area is always the simulation's own hitbox. The art can
    // extend beyond it for sparks, dust and the heads-up targeting glyph.
    void BossZone(Battle.Mark m){
        var b=g.b;
        float a=b.Elapsed,x=m.x,y=m.y,w=m.w,h=m.h;
        bool active=m.phase==2;
        // Warning geometry is independent of the CombatInk quality setting.
        if(effects&&g.L<=3&&b.ink!=null)return;
        Color tint=A(Color.white,active?1:.83f);
        if(m.text=="落羽"){Strip("fx/feather",x,y+1.44f,3.98f,3.75f,Min(1.298f,b.FeatherClock));return;}
        if(m.text=="电桥"){Strip("fx/electric",x,y+.42f,w*1.06f,1.14f,active?2.7f+Repeat(t,1.08f):1.84f+Repeat(t,.84f));return;}
        if(g.L==1){
            if(h<.5f)Strip("fx/sweep",x,y+.32f,w*1.16f,2.14f,active?.8f+b.Progress*.642f:Min(a,.798f),b.Facing,tint);
            else Strip(b.FollowUp?"fx/repeat":"fx/pounce",b.TargetX,active?b.TargetY+.52f:y+.52f,2.53f,2.14f,
                active?(b.FollowUp?.85f:1)+a:a,1,tint);
        }else if(g.L==2){
            if(w>20)Strip("fx/wave",x,y+.24f,w*1.04f,2.24f,active?1+.49f*b.Progress:b.Progress,1,tint);
            else if(w==2.25f)Strip("fx/vines",x,y+.56f,3.8f,2.3f,1+.64f*b.Progress,b.Side,tint);
            else if(w==2.5f){
                Strip("fx/vineDrop",x,y+1.04f,4.35f,3.2f,active?1+.392f*b.Progress:Min(.99f,b.Progress),1,tint);
            }else if(w==4.8f||w==1.8f){
                Strip("fx/claw",x,y+h*.48f,w==4.8f?5.45f:3.12f,w==4.8f?1.75f:4.1f,
                    active?1+.496f*b.Progress:b.Progress,b.Facing,tint);
            }
        }else if(g.L==3){
            if(b.step=="FlyBy")Strip("fx/flyby",x,y+.36f,active?3.1f:w,1.84f,a,-1,tint);
            else if(b.step=="Dive"||b.step=="Swoop")Strip("fx/swoop",x,y+.59f,3.4f,2.28f,active?1.1f+a:a,b.Facing,tint);
        }else if(g.L==5&&b.landed){
            if(effects){NovaGroundFx(b,m);return;}
            if(m.text=="1"||m.text=="2")Strip("fx/star",x,y+.52f,w*1.35f,2.38f,Clamp(a-(m.text=="1"?0:.65f),0,1.048f),1,tint);
            else if(w>12||b.step=="Echo")Strip("fx/starline",x,y+h*.49f,w*1.08f,Max(1.6f,h*1.25f),active?.91f:Min(.89f,b.Progress*.9f),1,tint);
            else Strip("fx/rush",x,y+.42f,w*1.21f,1.73f,active?.95f+a:a,b.Facing,tint);
        }
    }
}
}
