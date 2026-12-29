using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    void Jewel(float x,float y,float size,float angle,float clock,float opacity=1){
        var jewel=Art.Get("guardian",clock);
        float scale=size/.56f;
        Paint(jewel,x,y,scale,scale,A(Color.white,opacity),false,angle);
    }
    Vector2 DropPath(float u){
        float h=g.L==2?1.65f:g.L==3?1.25f:1.58f;
        // A low exit under the factory ledge before the upward glint.
        float progress=g.L==3?u+.50f*u*(1-u):u;
        float lift=g.L==3?SmoothStep(0,1,Clamp01(u/.53f)):1;
        return new Vector2(Lerp(g.StartX,g.ShardX,progress),
            Lerp(g.StartY,g.ShardY+.46f,u)+4*h*u*(1-u)*lift);
    }
    void DrawDrop(){
        if(!g.won || g.L>4 || g.page!=Page.Play)return;
        float a=g.DropAge, u=Clamp01((a-Game.Release)/(Game.Touchdown-Game.Release));
        float time=a-Game.Touchdown, x=g.ShardX,y=g.ShardY;
        float px=g.StartX,py=g.StartY;
        if(!g.NeedShard){
            float take=g.Since("guardianPickup");
            if(take<.56f){
                Halo(x,y+.58f,2.95f,A(Ice,.85f*(1-take/.56f)));
                Strip("collect",x,y+.64f,2.65f,2.65f,take);
            }
            return;
        }
        if(a<.24f)return;
        if(a<.72f){
            float b=(a-.24f)/.48f;
            Halo(px,py,2.6f,A(Ice,.92f*Sin(PI*b)));
            Strip("unseal",px,py,2.52f,2.52f,a-.24f);
        }
        if(a<Game.Release)return;
        float bob=0,angle=0,size=.94f*SmoothStep(.17f,1,Clamp01((a-Game.Release)/.14f));
        if(time>0){
            // One short rebound, then a slow hover, with a fixed foot anchor.
            bob=time<.30f?.37f*4*(time/.30f)*(1-time/.30f):
                SmoothStep(0,1,Clamp01((time-.30f)/.24f))*(.19f+.062f*Sin((time-.30f)*4.5f));
            angle=time<.30f?7*Sin(time/.30f*PI):3*Sin((time-.30f)*3.1f);
        }else angle=-18*Sin(u*2*PI)*Sign(x-px);
        if(time>-.22f){
            float appear=SmoothStep(0,1,Clamp01(1+time/.22f));
            Halo(x,y+.035f,1.48f,A(Ice,.42f*appear));
            if(time>=0 && time<.48f)Strip("landing",x,y+.276f,2.70f,1.35f,time);
        }
        if(effects && time<.24f){
            for(int i=16;i>0;i--){
                float f=(a-Game.Release-i*.018f)/(Game.Touchdown-Game.Release);
                if(f<=0 || f>1)continue;
                var trail=DropPath(f);
                float strength=1-i/17f;
                Halo(trail.x,trail.y,.68f+.71f*strength,A(Ice,.32f*strength));
                if(i%3==0)Strip("glint",trail.x+.19f*Sin(i*4.2f),trail.y+.21f*Cos(i),.36f,.36f,f*.36f+i*.115f);
                else if(i%2==1)Jewel(trail.x,trail.y,.48f*strength,angle,a,.52f*strength);
            }
        }
        var at=DropPath(u);
        float cyJewel=at.y+bob;
        Halo(at.x,cyJewel,2.7f,A(Ice,.81f+.12f*Sin(a*5)));
        Jewel(at.x,cyJewel,size,angle,a);
        if(time>.22f){
            for(int j=0;j<4;j++){
                float ph=time+j*.25f;
                float side=(j%2==0?1:-1)*(.43f+.09f*Cos(ph*5));
                float rise=Repeat(ph,1);
                float w=(.16f+.19f*Sin(PI*rise));
                Strip("glint",x+side,y+.24f+rise*.88f,w,w,rise*.48f);
            }
            Tag(x,y+1.53f,"九命碎片",Ice);
        }
    }
}

public sealed partial class Adventure {
    const float CounterTravel=.48f;
    float CounterAge=>g.Since("guardianPickup")-CounterTravel;
    int VisibleShards=>g.r.Count-(CounterAge<0?1:0);
    // A single gem flies into the existing counter. Gameplay already owns the bit.
    void CollectToHud(){
        if(g.b==null||!g.won||g.L>4)return;
        float t=g.Since("guardianPickup");
        if(t>=1.16f)return;
        const float tx=1027,ty=36;
        var from=world.Cam.WorldToViewportPoint(new Vector3(g.ShardX,g.ShardY+.68f,0));
        float ox=640+(from.x-.5f)*layer.Width,oy=360+( .5f-from.y)*layer.Height+hudInset;
        if(t<CounterTravel){
            for(int j=4;j>=0;j--){
                float u=(t-j*.026f)/CounterTravel;
                if(u<0)continue;
                float q=u*u*(2-u);
                float x=Lerp(ox,tx,q),y=Lerp(oy,ty,q)-Min(108,.46f*oy)*Sin(PI*u);
                float size=j==0?Lerp(55,26,q):20-j*2;
                layer.Stamp(Art.Get(j==0?"guardian":"glint",t+j*.04f),x,y,size/(j==0?.64f:.2f),size/(j==0?.64f:.2f),Color.white);
            }
        }else if(t<1.02f){
            layer.Stamp(Art.Get("collect",t-CounterTravel),tx,ty,70,70,Color.white);
        }
        if(t<.87f){
            float y=oy-61-42*t;
            layer.Floating(Tr("九命碎片  +1","Shard  +1"),ox-110,y,220,34,21,
                new Color(.63f,1f,1f,Clamp01((.87f-t)*6)),-1);
        }
    }
}
}
