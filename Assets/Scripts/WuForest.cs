using UnityEngine;
using static UnityEngine.Mathf;
namespace Paws {
public sealed partial class WorldView {
    Sprite woods;
    // A fixed low-contrast forest behind the original 02B floor and one-way
    // platforms. The backdrop has its own generator, never the encounter RNG.
    Sprite DrawForest(){
        const int W=640,H=360;
        var img=new Color32[W*H];
        var rng=new System.Random(2170);
        int Rand(int a,int b)=>rng.Next(a,b);
        void Box(int x,int y,int w,int h,Color32 c){
            for(int row=Max(0,y);row<Min(H,y+h);row++)
                for(int u=Max(0,x);u<Min(W,x+w);u++)img[row*W+u]=c;
        }
        void Oval(int x,int y,int rx,int ry,Color32 c){
            for(int j=-ry;j<=ry;j++){
                int d=(int)(rx*Sqrt(Max(0,1-j*j/(float)(ry*ry))));
                Box(x-d,y+j,d*2+1,1,c);
            }
        }
        void Branch(int x,int y,int x1,int y1,int w,int tip,Color32 c){
            int n=Max(1,Max(Abs(x1-x),Abs(y1-y)));
            for(int i=0;i<=n;i++){
                int size=w+(tip-w)*i/n;
                Box(x+(x1-x)*i/n-size/2,y+(y1-y)*i/n-size/2,size,size,c);
            }
        }
        void Crown(int x,int y,int size,int shade,int lit){
            var deep=C(shade);var edge=C(lit);
            for(int j=0;j<12;j++){
                int a=x+Rand(-size,size),b=y+Rand(-size/3,size/3),r=Rand(size/5,size/2+1);
                Oval(a,b,r,Max(2,r*6/10),deep);
                for(int k=0;k<5;k++){
                    int u=a+Rand(-r,r),v=b+Rand(0,r*2/3);
                    Oval(u,v,Rand(2,6),Rand(1,4),edge);
                    Box(u+Rand(-3,4),v+Rand(3,6),Rand(1,4),1,edge);
                }
            }
        }
        for(int y=0;y<H;y++)for(int x=0;x<W;x++){
            float d=Clamp01(1-Sqrt(Pow((x-333)/296f,2)+Pow((y-249)/167f,2)));
            Color sky=Color.Lerp(C(0x172A43),C(0x367780),Clamp01((y-52)/184f));
            img[y*W+x]=Color.Lerp(sky,C(0xAFD39E),Round(d*d*24)/24f);
        }
        for(int i=0;i<35;i++){
            int x=Rand(0,W),y=Rand(176,296);
            Box(x,y,Rand(6,56),Rand(1,3),Color.Lerp(img[y*W+x],C(0xFFECAE),.115f));
        }
        for(int k=0;k<4;k++){
            var mountain=C(new[]{0x498A86,0x337077,0x28556A,0x1A4055}[k]);
            for(int x=0;x<W;x++){
                int h=(int)(167-k*32+Abs(320-x)*.20f+15*Sin(x*.032f+k*4)+8*Cos(x*.053f+k)+6*Sin(x*.098f+k*8));
                Box(x,0,1,h,mountain);
                if(x%4==0){
                    int top=Rand(4,21);
                    for(int j=0;j<top;j++)Box(x-j/5,h+top-j,1+2*(j/5),1,mountain);
                }
            }
        }
        for(int i=0;i<27;i++){
            int x=Rand(-10,650);
            if(x>235&&x<405)continue;
            int v=Rand(152,347);
            var bark=C(0x254F59);
            Branch(x,52,x+10,v,Rand(7,16),4,bark);
            int side=i%2==0?1:-1;
            Branch(x+7,v-62,x+side*44,v-30,7,2,bark);
            Crown(x+side*44,v-24,26,0x27575B,0x2F6260);
            Crown(x,v,45,0x295760,0x306566);
        }
        for(int side=0;side<2;side++){
            int X(int a)=>side==0?a:639-a;
            int d=side*13;
            var bark=C(0x152F41);var shade=C(0x10263B);
            Branch(X(43),35,X(54+d),195,74,51,bark);
            Branch(X(54+d),195,X(3),334,51,39,bark);
            Branch(X(42+d),156,X(123),228+d,29,18,bark);
            Branch(X(123),228+d,X(149),308,19,8,bark);
            Branch(X(111),214,X(211),251+d,16,6,bark);
            Branch(X(46),225,X(173),325,29,14,bark);
            Branch(X(22),50,X(37+d),199,49,22,shade);
            Branch(X(37+d),199,X(0),329,25,20,shade);
            Branch(X(48+d),153,X(99),201+d,17,4,shade);
            for(int i=0;i<11;i++){
                int x=X(Rand(54,250)),y=Rand(191,293),len=Rand(18,85);
                Box(x,y-len,1,len,C(0x18404A));
                for(int j=0;j<len;j+=Rand(4,9))
                    Oval(x+Rand(-2,3),y-j,Rand(1,3),Rand(1,4),C(0x215054));
            }
            Crown(X(185),265+d,57,0x1A4149,0x265455);
            Crown(X(98),229+d,58,0x163B46,0x1F5051);
            for(int i=0;i<7;i++)
                Crown(X(i*46),Rand(290,326)+i*4,60,0x133642,0x1C4C4B);
            for(int i=0;i<5;i++)
                Crown(X(i*47),Rand(338,368),66,0x0F293B,0x133949);
            for(int i=0;i<8;i++)
                Crown(X(i*36),Rand(42,89)+(7-i)*6,39,0x133243,0x18414C);
        }
        for(int y=0;y<H;y++)for(int x=0;x<W;x++){
            int n=y*W+x;
            float sun=Repeat(x-y*.54f,105);
            if(x>120&&x<476&&(sun<14||sun>23&&sun<27))
                img[n]=Color.Lerp(img[n],C(0xC7E7AF),.068f*Clamp01((y-80)/172f));
            img[n]=Color.Lerp(img[n],C(0x0A172F),.13f+.62f*Clamp01((98-y)/93f));
        }
        var texture=new Texture2D(W,H,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        texture.SetPixels32(img);texture.Apply(false,true);
        return Sprite.Create(texture,new Rect(0,0,W,H),Vector2.one*.5f,W,0,SpriteMeshType.FullRect);
    }
    void WuGrove(){
        if(!woods)woods=DrawForest();
        drawOrder=-1800;
        Paint(woods,cx,cy,2*hw,2*hh*640/360,Color.white);
        if(effects)for(int i=0;i<41;i++){
            float x=Repeat(i*6.91f+Sin(.4f*t+i)*.21f,26)-13,y=Repeat(3.71f*i+.11f*t,9.5f)-1.6f;
            float a=.35f+.28f*Sin(i*13.45f+t*1.24f);
            Halo(x,y,.54f,A(Mint,a*.38f));RectAt(x,y,.045f,.047f,A(Cream,a));
        }
        foreach(var tile in g.tiles){
            if(tile.one||Abs(tile.y)>.01f)continue;
            float center=(tile.x+tile.x2)/2f,w=tile.x2-tile.x;
            RectAt(center,-.37f,w,.13f,C(0x162C38));
            RectAt(center,-.425f,w-.08f,.09f,C(0x32716A));
            int cols=CeilToInt(w/.53f);
            for(int j=0;j<cols;j++){
                float x=tile.x+w*(j+.5f)/cols;
                float h=.42f+Repeat(j*3.71f+center,.83f);
                RectAt(x,-.46f-h*.5f,w/cols+.01f,h,C(j%3==0?0x13263A:0x182C40));
                RectAt(x,-.46f-h*.2f,w/cols-.03f,h*.4f,C(0x213C4B));
                if(j%4!=1)RectAt(x,-.45f-h*.095f,.13f,.19f*h,C(0x2C625A));
            }
        }
        drawOrder=100;
    }
}
}
