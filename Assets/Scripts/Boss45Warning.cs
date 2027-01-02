using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    // The two rooftop archers wind up independently. Keep each reticle on
    // its sampled ray after the 22nd tick, even if the player jumps away.
    Battle neonSightOwner;
    readonly float[] neonDistance=new float[2];
    readonly int[] neonLastWind={-1,-1};
    readonly Vector2[] novaRushSamples=new Vector2[23];
    void WarnNeonGuard(Battle b,int i,float dx,float dy){
        if(neonSightOwner!=b){
            neonSightOwner=b;
            neonLastWind[0]=neonLastWind[1]=-1;
        }
        int wind=b.GuardWind(i);
        float x=b.NeonShooterX(i),y=b.NeonShooterY(i)+.4f;
        float ex=x,ey=y;
        // Match FlyWaves' last visible sample. One-way shelves don't stop sound.
        for(float life=16f/6;life>0;){
            float step=Min(life,Motor.Dt);
            if(ey+6*dy*step<0)break;
            ex+=6*dx*step;ey+=6*dy*step;life-=step;
        }
        bool locked=wind>=22;
        if(!locked||neonLastWind[i]<22||neonLastWind[i]>wind)
            neonDistance[i]=Clamp((p.x-x)*dx+(p.y+.30f-y)*dy,0,Sqrt((ex-x)*(ex-x)+(ey-y)*(ey-y)));
        neonLastWind[i]=wind;
        WarnRay(x,y,ex,ey,wind/35f,locked,neonDistance[i],"guard");
    }

    // Scatter uses a discrete range and culls each wave separately. A cabin
    // can have a non-zero deck height and a horizontally shifted centre.
    void WarnNovaLane(Battle b,float dx,float dy,bool second){
        int delay=second?19:0,age=b.Beat-delay;
        float ex=b.x,ey=b.y;
        for(int step=1;step<Battle.Interval-Battle.FireAt-delay;step++){
            float x=b.x+dx*(step*.151f),y=b.y+dy*(step*.151f);
            if(Abs(x-b.Center)>9||y<b.Deck-.13f)break;
            ex=x;ey=y;
        }
        WarnRay(b.x,b.y,ex,ey,age/(float)Battle.FireAt,Battle.FireAt-age<=13,-1,second?"second":"star");
        if(effects)Vfx(521,age*Motor.Dt,b.x+dx*1.21f,b.y+dy*1.21f,1,1,1,Atan2(dy,dx)*Rad2Deg);
    }

    // Only the grounded finale produces zone marks. A tell's last tick
    // sometimes survives a change of state, so take the live flag from m.
    bool WarnLateBoss(Battle.Mark m){
        var b=g.b;
        if(g.L!=5||!b.landed||m.kind!="zone")return false;
        bool live=m.phase==2;
        if(!b.WarnZoneOpen){
            if(effects||live)BossZone(m);
            return true;
        }
        if(m.text=="1"||m.text=="2"){
            float q=live?1:Clamp01((b.Elapsed-(m.text=="2"?.65f:0))/.85f);
            WarnBox("area",m.x,m.y,m.w,m.h,q,q>=.68f,live);
            Tag(m.x,m.y+m.h+.32f,m.text,live?Fire:Gold);
        }else if(m.text=="←"||m.text=="→"){
            // The moving 1.45-wide contact starts one tick into the rush.
            // Its swept span differs from the thinner Echo that follows it.
            float q=b.step=="RushMove"?1:b.Progress;
            float elapsed=0;
            for(int n=0;n<novaRushSamples.Length;n++){
                elapsed+=Motor.Dt;
                novaRushSamples[n]=new Vector2(Lerp(b.x,b.TargetX,elapsed/.45f),m.y);
            }
            WarnPath(novaRushSamples,1.45f,m.h,q,b.remaining<=.5f);
        }else if(m.w<=1.451f&&m.h>.80f){
            int face=b.step=="Echo"?(b.NovaFirstAnchor>b.x?-1:1):b.Facing;
            WarnBox("dash",m.x,m.y,m.w,m.h,1,true,true,face);
        }else{
            bool echo=m.w<12;
            float q=live?1:echo?Clamp01(b.Elapsed/.75f):b.Progress;
            WarnBox("wave",m.x,m.y,m.w,m.h,q,q>=.68f,live,echo&&b.NovaFirstAnchor>b.x?1:-1);
        }
        if(effects||live)BossZone(m);
        return true;
    }
}
}
