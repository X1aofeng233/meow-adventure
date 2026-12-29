using UnityEngine;
using static UnityEngine.Mathf;
namespace Paws {
public sealed partial class WorldView {
    void FeatherRing(Battle b){
        if(b.FanCount==0)return;
        var flightFeather=effects?null:Art.Get("meowlQuill",(b.SteamFrame-Battle.FanLaunch)*.02f);
        var lilac=C(0xD19AFF);var pale=C(0xF8E8FF);
        bool tell=b.FanWarning;
        float u=Clamp01((b.SteamFrame-Battle.FanTell)/(float)(Battle.FanLaunch-Battle.FanTell));
        float r=b.FanRadius;
        float scale=Clamp(.2f+.37f*r,.42f,1);
        float fx=b.FanX,fy=b.FanY;
        if(effects){
            if(tell)Vfx(b.second?341:340,(b.SteamFrame-Battle.FanTell)*.02f,b.x,b.y+.84f);
            else Vfx(342,(b.SteamFrame-Battle.FanLaunch)*.02f,fx,fy);
        }
        for(int i=0;i<b.FanCount;i++){
            var q=b.FanRay(i);
            float a=Atan2(q.dy,q.dx)*Rad2Deg;
            if(i==b.FanContact)continue;
            if(tell){
                // The phase-two ring has 30 rays and a different opening.
                // FanRay supplies both the actual angle and the room cutoff.
                WarnRay(fx,fy,fx+q.dx*q.edge,fy+q.dy*q.edge,u,b.SteamFrame>=Battle.FanLaunch-8,-1,"feather");
                continue;
            }
            // Mark the crossings at the height of the cat's centre. The sockets
            // stay teal so their interaction state is never mistaken for danger.
            if(b.FanContact<0&&q.dy<-.01f){
                float distance=(fy-Motor.Height*.5f)/-q.dy;
                float at=fx+q.dx*distance;
                if(at>.05f&&at<25.95f&&r<distance){
                    Strip("meowlMark",at,.175f,.77f,.45f,t);
                }
            }
            if(effects){
                // An intercepted feather vanishes independently of its neighbours.
                // The same radius and ray endpoint are used by CheckFan.
                if(r<=q.edge)
                    Vfx(343,(b.SteamFrame-Battle.FanLaunch)*.02f,fx+r*q.dx,fy+r*q.dy,angle:a);
                else
                    Vfx(344,Floor((r-q.edge)/b.InkFanStep)*.02f,fx+q.edge*q.dx,fy+q.edge*q.dy,angle:a);
                continue;
            }
            if(r>q.edge){
                float fade=1-(r-q.edge)/1.1f;
                if(fade>0&&q.dy<-.01f&&fy+q.edge*q.dy<.05f){
                    float at=fx+q.dx*q.edge;
                    for(int s=-1;s<=1;s+=2)
                        RectAt(at+s*(.36f-.3f*fade),.38f-.3f*fade,.17f*fade,.069f,A(pale,fade),s*45);
                }
                continue;
            }
            float x=fx+r*q.dx,y=fy+r*q.dy;
            float trail=Min(.95f,Max(0,(r-1.02f)*.4f));
            if(trail>0){
                float back=.29f+.5f*trail;
                RectAt(x-q.dx*back,y-q.dy*back,trail,.099f,A(lilac,.48f),a);
                RectAt(x-q.dx*(back+.18f),y-q.dy*(back+.18f),trail*1.24f,.034f,A(pale,.67f),a);
            }
            Halo(x,y,1.44f*scale,C(0xB664FF,.68f));
            Paint(flightFeather,x,y,scale*2.92f,scale*2.92f,Color.white,false,a-14);
        }
    }
    void SteamArena(Battle b){
        for(int i=0;i<3;i++)SteamVent(b,i);
        if(g.won)return;
        if(b.Feather){
            float x=b.FeatherX;
            bool hot=b.FeatherLive;
            float v=Clamp01((b.SteamFrame-20)/45f);
            if(b.WarnFeatherOpen)WarnBox("drop",x,0,1.6f,11.25f,v,b.SteamFrame>=55,hot);
            if(effects&&!hot)Vfx(345,b.FeatherClock,x,5.625f);
            if(hot&&!effects){
                float clock=(b.SteamFrame-65)*.02f;
                for(int i=0;i<3;i++){
                    float fall=Repeat(.04f+clock*3.33f+i/3f,1);
                    Strip("meowlPlunge",x+(i-1)*.38f,8.9f-fall*8.38f,.66f,1.58f,clock);
                }
            }
        }
        if(effects&&b.step=="SteamPrep"&&b.SteamFrame>=65&&b.SteamFrame<89&&(b.second||b.SteamRound>1))
            Vfx(346,(b.SteamFrame-65)*.02f,b.FeatherX,5.625f);
        FeatherRing(b);
        if(b.Tracking||b.Locked){
            float x=b.TargetX,y=1.67f;
            bool ready=b.SweetSpot&&b.Available(b.NearestVent(x));
            var color=b.Feint?Gold:b.Tracking?Ice:ready?Mint:Fire;
            // SteamFeint leaves a false reticle only. A successful jet exits
            // SteamLock at frame 40, ten ticks before the landing can hurt.
            if(!b.Feint&&b.WarnDiveOpen){
                float q=Clamp01(((b.Locked?b.WarnAimLength:0)+b.SteamFrame)/(float)(b.WarnAimLength+50));
                WarnBox("area",x,0,2.4f,1.2f,q,b.Locked,b.Locked&&b.SteamFrame>=50,b.Facing);
            }
            if(!b.Diving){
                if(b.Locked)Halo(x,y,2,A(color,.68f));
                float frame=b.Locked?(ready?.49f:1.01f):(b.Feint?.25f:.01f)+.12f*((b.SteamFrame/6)%2);
                if(effects&&b.Feint)Vfx(357,b.SteamFrame*.02f,x,y);
                else Strip("meowlAim",x,y,1.34f,1.34f,frame);
                if(b.Locked){
                    if(ready){
                        float v=Clamp01(1-b.SteamFrame/26f);
                        RectAt(x,y+.72f,1.22f,.18f,Ink);RectAt(x,y+.72f,1.12f*v,.085f,Mint);
                    }
                }
            }
        }
        if(!effects&&b.step=="SteamFall"){
            float frac=b.SteamFrame/20f;
            for(int i=0;i<9;i++){
                float a=2*PI*i/9;
                RectAt(b.x+Cos(a)*(.25f+frac*1.22f),1.78f+Sin(a)*frac+frac*(1-frac),.245f,.07f,A(Cream,1-frac),a*Rad2Deg);
            }
        }else if(b.window>0){
            RectAt(b.x,-1.17f,2.35f,.17f,Ink);
            RectAt(b.x-1.11f*(1-b.window/3),-1.17f,2.22f*b.window/3,.095f,Gold);
        }
    }
    void SteamVent(Battle b,int i){
        float x=b.Vents[i];
        bool active=b.Valve==i,hot=!b.Available(i)&&!active,here=b.OnGround&&p.y<.05f&&b.NearestVent(p.x)==i;
        bool ok=here&&b.SweetSpot&&b.Available(i)&&b.Aligned(i),first=i==0&&!b.second&&b.SteamRound==1;
        var light=g.won?C(0x69788B):active?Gold:hot?Fire:ok?Cream:Mint;
        if(!g.won&&(here||first||active||b.OverheatFlash>0&&!hot)){
            Halo(x,.1f,2.5f,A(light,.65f+.18f*Sin(t*8)));
        }
        float pose=g.won?.91f:active?(b.Jet?.61f:.19f+.14f*(b.Age/5)):hot?.73f:.01f;
        piece=stage?"meowl-vent-"+(char)('A'+i):null;
        ArtAt("meowlVent",x,-.35f,.51f,2.12f,pose);
        piece=null;
        if(g.won)return;
        string suffix=active?b.Jet?"喷气":"蓄压":hot?"过热":ok?"按 E":here?"就位":"";
        if(b.window>0&&Abs(x-b.x)<.5f){Tag(x,-.70f,"J   "+b.window.ToString("0.0")+" s",Gold);return;}
        Tag(x,-.77f,((char)('A'+i)).ToString()+(suffix.Length>0?"   "+suffix:""),light);
        if(active&&b.WarnJetOpen)
            WarnBox("steam",x,0,1.40002f,2,Clamp01(b.Age/(float)Battle.Pressure),b.Age>=10,b.Jet);
        if(active&&b.Jet){
            if(!effects)Strip("meowlJet",x,1.055f,1.53f,2.13f,(b.Age-Battle.Pressure)*.02f);
        }else if(active){
            if(effects)Vfx(353,b.Age*.02f,x,0);
            RectAt(x,.19f,1.4f,.1f,Ink);
            RectAt(x,.19f,1.4f*b.Age/15,.09f,Gold);
        }else if(hot){
            RectAt(x,.39f,.54f,.54f,Ink,45);
            RectAt(x,.39f,.55f,.092f,Fire,45);RectAt(x,.39f,.55f,.092f,Fire,-45);
        }else if(first&&!b.Tracking&&!b.Locked){
            for(int j=0;j<5;j++){
                float v=Repeat(t*.85f+j*.2f,1),w=.08f+.16f*v;
                RectAt(x+.22f*Sin(j*5+v*3),.15f+v*.77f,w,w,A(Cream,.7f*(1-v)));
            }
        }
    }
}
}
