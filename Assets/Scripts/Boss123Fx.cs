using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    // A single stroke in b123.cjs always has a local anchor. Sprite offsets
    // and facing are applied by Vfx after the art has been trimmed.
    void BossInk(Battle b,int layer){
        var h=b.ink;
        if(!effects||h==null||b.won||b.level>3)return;
        foreach(var s in h.stamps){
            if(s.id==0||h.tick>=s.end)continue;
            int n=h.tick-s.first;
            if(s.id==325){
                LightAt(GlowKey.KWaveOrigin,s.x,s.y,BellCurve(n/23f,.19f),layer:layer);
                // Both banks strike simultaneously, even across the valley.
                foreach(int side in signsLR){
                    float length=s.sx-side*s.x;
                    if(length>0)Vfx(325,n*.02f,s.x+side*length*.5f,s.y,side,length/13f,layer:layer);
                }
            }else if(s.id==337||s.id==338){
                // Let the broken edges read first, then keep the landing low.
                // The opening remains actionable while both cels are playing.
                float u=Clamp01((n-3)/5f);
                float alpha=s.id==337?Lerp(.68f,.17f,u):Lerp(.62f,.24f,u);
                Vfx(s.id,n*.02f,s.x,s.y,s.face,s.sx,s.id==338?.66f:1,s.angle,alpha,layer);
            }else Vfx(s.id,n*.02f,s.x,s.y,s.face,s.sx,1,s.angle,layer:layer);
            if(layer==0&&(s.id==303||s.id==304)){
                bool again=s.id==304;
                WakeInk(h,Min(n+1,8),-s.face*.23f,.57f,.27f,
                  again?0xF54059:0xFF623B,again?0xFF9442:0xFFBD48,Clamp01((23-n)/7f));
            }
        }
        string k=b.step;
        int d=b.Facing;
        float age=b.Elapsed;
        if(b.level==1){
            if(layer==0){
                foreach(var m in b.marks){
                    if(m.kind=="enemy"&&m.phase==1&&h.shotStart!=h.tick)
                        Vfx(311,b.AimClock,m.x,m.y+.4f,angle:Atan2(p.y+.2f-(m.y+.4f),p.x-m.x)*Rad2Deg);
                    if(m.kind!="zone"||m.phase!=1)continue;
                    if(m.h<.5f)Vfx(309,k=="Swipe"?.80f:age,b.x,b.y,d);
                    else {
                        bool chase=b.FollowUp;
                        float wind=k=="Jump"?(chase?.86f:1):age;
                        Vfx(chase?301:300,wind,b.x,b.y,d);
                        if(m.text=="锁定")Vfx(302,k=="Jump"?.50f:.50f-b.remaining,m.x,m.y);
                    }
                }
            }
            return;
        }
        if(b.level==2){
            switch(k){
                case "TrackA":case "TrackB":
                    Vfx(k=="TrackA"?320:321,age,b.x,b.y,d,layer:layer);
                    if(layer==0)WakeInk(h,Min(h.count,6),-.27f*d,.62f,.11f,0x22B783,0xA5F36A,.56f);
                    break;
                case "WaveTell": Vfx(322,age,b.x,b.y,d,layer:layer);break;
                case "AmbushTell":case "Ambush":
                    foreach(var m in b.marks)if(m.kind=="bush"&&m.phase==1)
                        // Center the eyes without stretching their authored leaf animation.
                        Vfx(326,k=="Ambush"?1.06f:age,m.x,m.y+(m.h-.68f)*.5f,layer:layer);
                    break;
                case "VineTell":case "VineSwipe":
                    if(k=="VineTell"||age==0)Vfx(328,k=="VineTell"?age:1.16f,b.x,b.y,b.Side,layer:layer);
                    if(layer==0)WakeInk(h,Min(h.count,k=="VineTell"?7:12),-.43f*b.Side,.61f,.39f,
                        0x22B783,0xA5F36A,k=="VineTell"?.37f:.44f+.55f*Sin(PI*b.Progress));
                    break;
                case "PlungeAim": Vfx(330,age,b.x,b.y,layer:layer);break;
                case "Plunge":case "ImpactHold":
                    if(k=="Plunge"||age==0){
                        Vfx(331,k=="Plunge"?age:.30f,b.x,b.y,layer:layer);
                        if(layer==0)WakeInk(h,Min(h.count,8),0,.63f,.27f,0x93C644,0xFFDE58,1);
                    }
                    break;
            }
            return;
        }
        if(layer!=0)return;
        int sf=b.SteamFrame;
        if(b.Tracking)
            Vfx(b.Feint?348:347,b.Feint?age:b.Progress*1.2f,b.x,b.y);
        else if(b.Locked&&sf<13)Vfx(349,age,b.x,b.y);
        else if(b.Locked&&sf<50||k=="SteamLift"&&sf<=44){
            bool lift=k=="SteamLift";
            int count=lift?sf:sf-13;
            Vfx(lift?351:350,count*.02f,b.x,b.y);
            float power=Clamp01(count/7f)*Clamp01(((lift?44:37)-count)/8f);
            WakeInk(h,Min(11,count),0,.85f,.32f,lift?0x9651ED:0xC631AA,lift?0xE6A3FF:0xFF8CD2,power);
        }
    }
    // Actual fixed-step positions, including retargeting, elevated ledges,
    // interrupted dives and pendulum arcs. No sampled path from the preview.
    void WakeInk(Battle.InkHistory h,int count,float x,float y,float width,int baseColor,int rim,float alpha){
        count=Min(h.tick-1,count);
        if(count<=0||alpha<=0)return;
        for(int j=0;j<3;j++){
            float tailX=0,tailY=0;
            for(int k=count;k>=0;k--){
                int index=(h.tick-k)&15;
                float u=1-k/(float)count;
                float xx=h.x[index]+x+(j-1)*.14f*(1+.65f*Sin(.4f*h.tick-k*.13f));
                float yy=h.y[index]+y+(j-1)*.32f+.13f*Sin(h.tick*.22f+k*.45f+j*1.7f)*(1-u);
                if(k<count){
                    float w=Max(.021f,width*u*(j==1?1:.37f));
                    Line(tailX,tailY,xx,yy,w,C(j==1?baseColor:rim,u*.73f*alpha));
                    if(j==1)Line(tailX,tailY,xx,yy,Max(.021f,w*.29f),C(0xFFFFE8,u*u*alpha));
                }
                tailX=xx;tailY=yy;
            }
        }
    }
    bool MarketDart(Battle b,Battle.Mark m){
        var h=b.ink;
        return effects&&b.level==1&&h!=null&&h.shotLast==h.tick&&
            Vfx(313,(h.tick-h.shotStart)*.02f,m.x,m.y,angle:h.shotAngle);
    }
}
}
