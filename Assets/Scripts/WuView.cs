using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    static readonly Color WuBlue=C(0x64E4FF),WuFrost=C(0xDAFFFF),WuDeep=C(0x213262);
    Sprite wuShell,wuLeft,wuRight;

    // Bake the glass and the two halves of the crest once. The lower rim is
    // open at the feet. Only the outer facets have any appreciable opacity.
    Sprite WuSprite(int w,int h,Color32[] data,string label){
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){
            name=label,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
        };
        tex.SetPixels32(data);tex.Apply(false,true);
        return Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,26,0,SpriteMeshType.FullRect);
    }
    void WuGlass(){
        const int w=86,h=72;
        var data=new Color32[w*h];
        for(int j=0;j<h;j++)for(int i=0;i<w;i++){
            float x=i-42.5f,y=j-35.5f;
            if(y< -23)continue;
            float u=x/41f,v=y/34f;
            float d=Sqrt(u*u+v*v);
            if(d>1.02f)continue;
            float rim=34*(1-d),edge=Clamp01((y+24)/7);
            float sheen=Clamp01(1-rim/11);
            Color c=C(0x40AFFF,.062f+.31f*sheen*sheen);
            if(rim<0)c=WuDeep;
            else if(rim<1.2f)c=WuFrost;
            else if(rim<2.55f)c=C(0x38D5FF);
            else if(rim<3.55f)c=C(0x3479EF,.88f);
            else if(rim<4.6f&&Abs(x)>26)c=C(0x80F1FF,.88f);
            else if(rim>6&&rim<7&&Abs(y+5)<13)c=C(0xABFFFF,.54f);
            else if(rim<8&&rim>5&&y>13&&x< -9)c=C(0xBDFFFF,.65f);
            else if(rim<9&&y>14&&x>12)c=C(0x8FDAFF,.37f);
            else if(y>13&&x<0&&x-.65f*y< -30)c=C(0xB1EEFF,.23f);
            c.a*=edge;
            data[i+j*w]=c;
        }
        wuShell=WuSprite(w,h,data,"Old Wu • glass");
        var left=new Color32[21*21];
        var right=new Color32[21*21];
        for(int j=0;j<21;j++)for(int i=0;i<21;i++){
            int x=Abs(i-10);
            int inset=Min(9-x,Min(j-Max(0,x-1)-Max(0,x-6),19-j-x/3));
            if(inset<0)continue;
            Color c=inset==0?WuDeep:inset==1?WuFrost:inset==2?WuBlue:i<10?C(0x3479EF):C(0x2256AD);
            if(x+Abs(j-10)*.65f<=2.6f)c=WuFrost;
            int crack=j>12?11:j>9?10:j>6?12:10;
            (i<crack?left:right)[i+j*21]=c;
        }
        wuLeft=WuSprite(21,21,left,"Old Wu • crest L");
        wuRight=WuSprite(21,21,right,"Old Wu • crest R");
    }
    void ReleaseWu(){
        void Drop(Sprite s){if(s){Destroy(s.texture);Destroy(s);}}
        Drop(wuShell);Drop(wuLeft);Drop(wuRight);
    }
    void WuFlare(float x,float y,float size,Color c){
        RectAt(x,y,size,.045f,c);
        RectAt(x,y,.045f,size*1.36f,c);
        RectAt(x,y,.09f,.09f,c,45);
    }
    void WuArmor(Battle b){
        WuGuard(b);
        if(b.WuPush)WuFlight(b);
    }
    void WuGuard(Battle b){
        if(!b.WuShield&&b.WuSeconds<=0&&b.WuBreak<=0)return;
        if(!wuShell)WuGlass();
        float x=b.x,y=b.y+.9f,beat=.5f+.5f*Sin(t*4.2f);
        if(b.WuShield){
            float flash=Clamp01(b.WuBlock/.24f);
            float s=1+.01f*beat+.055f*Sin(PI*flash);
            Paint(wuShell,x,y,s,s,A(Color.white,.88f+.12f*beat));
            for(int side=-1;side<=1;side+=2){
                float a=.39f+.28f*Sin(t*2.3f+side*1.8f);
                float px=x+side*1.54f*s*Cos(a),py=y+1.28f*s*Sin(a);
                Halo(px,py,1.28f,A(WuBlue,.55f));
                WuFlare(px,py,.18f+.12f*beat,WuFrost);
            }
            float top=y+1.34f*s;
            Halo(x,top,1.8f,A(WuBlue,.72f));
            Paint(wuLeft,x,top,s,s,Color.white);
            Paint(wuRight,x,top,s,s,Color.white);
            if(flash>0){
                Paint(wuShell,x,y,s+.08f,s+.08f,A(Color.white,flash*.86f));
                float side=p.x<x?-1:1,px=x+side*1.52f,py=y-.12f;
                Halo(px,py,2.4f,A(WuFrost,flash));
                WuFlare(px,py,.31f+.6f*flash,A(Color.white,flash));
                for(int i=-2;i<=2;i++){
                    float a=i*.69f,r=.24f+.52f*(1-flash);
                    RectAt(px+side*r*Cos(a),py+r*Sin(a),.34f*flash,.065f,WuFrost,side*a*Rad2Deg);
                }
            }
            return;
        }
        if(b.WuBreak>0){
            float u=1-Clamp01(b.WuBreak/.5f),fade=1-u*u;
            if(u<.32f)Paint(wuShell,x,y,1+u,1+u,A(Color.white,1-u/.32f));
            for(int i=0;i<14;i++){
                float a=(i+.5f)*PI/7,r=1.32f+u*(1.22f+.31f*(i%3));
                float px=x+r*Cos(a),py=y+.77f*r*Sin(a)+u*(1.57f-2.03f*u);
                if(py<b.y+.03f)continue;
                float size=(i%2==0?.25f:.18f)*fade,angle=a*Rad2Deg+u*213;
                RectAt(px,py,size,.52f*size,WuBlue,angle);
                RectAt(px,py,size*.72f,.23f*size,WuFrost,angle);
            }
        }
        if(b.WuSeconds<=0)return;
        float remain=Clamp01(b.WuSeconds/5),crest=b.y+1.94f;
        float gap=.08f+.15f*Clamp01(b.WuBreak/.5f);
        Paint(wuLeft,x-gap,crest,.76f,.76f,Color.white,false,16);
        Paint(wuRight,x+gap,crest-.04f,.76f,.76f,Color.white,false,-16);
        RectAt(x,crest+.43f,1.91f,.15f,Ink);
        RectAt(x-.905f*(1-remain),crest+.43f,1.81f*remain,.079f,remain<.2f?Fire:Gold);
        Tag(x,crest+.85f,"J  "+(CeilToInt(b.WuSeconds*10-.001f)*.1f).ToString("0.0")+" s",Gold);
    }
    void WuDud(float x,float y){
        float v=y+.90f+.045f*Sin(t*5);
        Line(x,v,x-.115f,v+.11f,.055f,Mint);
        Line(x,v,x+.115f,v+.11f,.055f,Mint);
        Tag(x,y+1.39f,"K  追踪弹",Mint);
    }
    void WuFlight(Battle b){
        // Brackets close over the moving target on launch. Leave its face clear.
        float tx=b.WuTargetX,ty=b.WuTargetY;
        float r=.73f+.22f*Clamp01(1-b.WuTrailCount/5f)+.024f*Sin(18*t);
        Color lockColor=C(0xFFF07D);
        foreach(int sx in signsLR)foreach(int sy in signsLR){
            float x=tx+sx*r,y=ty+sy*r;
            RectAt(x-sx*.127f,y,.39f,.132f,Ink);
            RectAt(x,y-sy*.127f,.132f,.39f,Ink);
            RectAt(x-sx*.127f,y,.318f,.068f,lockColor);
            RectAt(x,y-sy*.127f,.068f,.318f,lockColor);
        }
        foreach(int s in signsLR){
            RectAt(tx+s*r,ty,.36f,.126f,Ink);
            RectAt(tx,ty+s*r,.126f,.36f,Ink);
            RectAt(tx+s*r,ty,.28f,.06f,lockColor);
            RectAt(tx,ty+s*r,.06f,.28f,lockColor);
        }
        foreach(var m in b.marks){
            if(m.kind!="dud")continue;
            float x=m.x,y=m.y+.355f;
            // Walk from the oldest sample to the actual centre. The wake follows
            // turns and vertical launches even when the player changes direction.
            Color violet=C(0x9C59FF),pink=C(0xFF93EB);
            for(int i=b.WuTrailCount-1;i>=0;i--){
                float ax=b.WuTrailX(i),ay=b.WuTrailY(i);
                float bx=i==0?x:b.WuTrailX(i-1),by=i==0?y:b.WuTrailY(i-1);
                float dx=bx-ax,dy=by-ay,len=Sqrt(dx*dx+dy*dy);
                if(len<.001f)continue;
                float power=1-i/8f,angle=Atan2(dy,dx)*Rad2Deg;
                float cx=(ax+bx)*.5f,cy=(ay+by)*.5f;
                Color tint=Color.Lerp(violet,pink,power);
                Halo(cx,cy,1.52f*power,A(tint,.64f));
                RectAt(cx,cy,len+.042f,.48f*power,A(violet,.23f+.51f*power),angle);
                RectAt(cx,cy,len+.025f,.28f*power,A(tint,.44f+.56f*power),angle);
                RectAt(cx,cy,len+.015f,.125f*power,A(WuFrost,.34f+.66f*power),angle);
                float spread=(i%2==0?1:-1)*(.24f+.20f*Sin(22*t+i*1.7f));
                float px=cx-dy/len*spread,py=cy+dx/len*spread;
                RectAt(px,py,.092f*power+.035f,.092f*power+.035f,i%3==0?WuFrost:pink,45);
            }
            Halo(x,y,1.9f,pink);
            ArtAt("armed",x,m.y,m.h);
            float vx=b.WuTrailCount>0?x-b.WuTrailX(0):tx-x;
            float vy=b.WuTrailCount>0?y-b.WuTrailY(0):ty-y;
            float speed=Sqrt(vx*vx+vy*vy);
            if(speed>.001f){
                vx/=speed;vy/=speed;
                foreach(int s in signsLR){
                    float qx=x-.32f*vx,qy=y-.32f*vy;
                    Line(qx,qy,qx-.21f*vx-s*.18f*vy,qy-.21f*vy+s*.18f*vx,.066f,WuFrost);
                }
            }
            break;
        }
    }
}
}
