using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    Sprite neonSky;
    Sprite fanLayer;
    Color32[] fanPixels;
    int fanStamp=-1;
    Battle fanSource;
    bool fanInked;
    Battle fadingFan;
    static readonly Color PoolBlue=C(0x49DBFF), Rose=C(0xFA7ACC), Shock=C(0x64FFEC);
    void ReleaseNeon(){
        if(neonSky){Destroy(neonSky.texture);Destroy(neonSky);neonSky=null;}
        if(fanLayer){Destroy(fanLayer.texture);Destroy(fanLayer);fanLayer=null;}
        fanPixels=null;fanSource=null;fadingFan=null;fanStamp=-1;
    }

    // One small background texture for all the static art. Twenty texels per
    // world unit gives exact 3x pixels on a 720p screen. Origin is the roof.
    Sprite Midnight(){
        const int W=448,H=240,mid=224,floor=67;
        var pix=new Color32[W*H];
        var rng=new System.Random(4073);
        void Box(int x,int y,int w,int h,int rgb){
            Color32 c=C(rgb);
            for(int v=Max(0,y);v<Min(H,y+h);v++)
                for(int u=Max(0,x);u<Min(W,x+w);u++)pix[v*W+u]=c;
        }
        void Glow(int x,int y,int radius,int rgb,float strength){
            Color c=C(rgb);
            for(int v=Max(0,y-radius);v<Min(H,y+radius);v++)
                for(int u=Max(0,x-radius);u<Min(W,x+radius);u++){
                    float f=Clamp01(1-Sqrt((x-u)*(x-u)+(y-v)*(y-v))/radius);
                    int n=v*W+u;pix[n]=Color.Lerp(pix[n],c,f*f*strength);
                }
        }
        // Stepped violet twilight, moonlit cirrus and a thin blue crescent.
        int[] sky={0x8C578A,0x835387,0x714C86,0x644886,0x564281,0x493E7C,
                   0x3A3977,0x31356E,0x2A3169,0x232D5F,0x1E2755,0x18214B,0x131C41,0x101A39,0x101731};
        for(int j=0;j<H;j++)Box(0,j,W,1,sky[Clamp((j-91)/11,0,sky.Length-1)]);
        for(int i=0;i<145;i++){
            int x=rng.Next(W),y=rng.Next(129,H);
            Box(x,y,1,1,i%4==0?0x9D91C4:0x5D669B);
            if(i%16==0){Box(x-1,y,3,1,0x9C8BB6);Box(x,y-1,1,3,0xADA8C6);Box(x,y,1,1,0xF6F0C4);}
        }
        const int mx=130,my=182;
        Glow(mx,my,44,0x8AD0FA,.44f);
        for(int j=-16;j<=16;j++)for(int i=-16;i<=16;i++){
            if(i*i+j*j>266||(i-7)*(i-7)+(j-4)*(j-4)<255)continue;
            Box(mx+i,my+j,1,1,j<-9?0x9DBFE9:j<-4?0xBBD8EE:0xE0E7F7);
        }
        for(int n=0;n<14;n++){
            int x=rng.Next(-30,W),y=rng.Next(135,181),w=rng.Next(12,44);
            int hi=y<152?0x665082:0x464B82,lo=y<152?0x625086:0x44477D;
            Box(x,y,w,1,hi);Box(x+4,y-1,w+8,1,lo);Box(x+w-5,y+1,13,1,lo);
            Box(x-8,y-2,6,1,hi);Box(x+6,y+1,w/3,1,lo);
        }

        // Two planes of roofs. Most lit windows stop above the combat lane.
        for(int layer=0;layer<2;layer++){
            int shade=layer==0?0x433D70:0x292E57;
            for(int x=-8;x<W;){
                int w=rng.Next(10,21)+layer*5;
                int y=rng.Next(111,151)-layer*19+RoundToInt(Abs(x-mid)*.067f);
                int side=layer==0?0x534576:0x383962;
                Box(x,floor,w,y-floor,shade);Box(x+1,floor,w/4,y-floor,side);
                Box(x+2,y,w/2,3,shade);Box(x+w/2,y,1,rng.Next(3,13),shade);
                if(rng.Next(3)==0)Box(x-1,y,w+2,1,layer==0?0x925A91:0x6F5383);
                for(int j=y-4;j>floor+11;j-=4)for(int k=2;k<w-2;k+=4){
                    int lit=rng.Next(16);if(lit>6)continue;
                    int color=lit==0?0xB58894:lit==1?0x6E84A4:lit<4?0x605780:0x494C79;
                    Box(x+k,j,2,1,color);
                }
                x+=w+rng.Next(1,5);
            }
        }
        // Blade-topped broadcast spire with a pair of rings offset against the skyline.
        const int tower=319;
        Box(tower-5,floor,11,104,0x28315B);Box(tower-2,150,5,41,0x24294D);
        Box(tower,181,1,24,0x161F3F);Box(tower,204,1,2,0xF795CA);
        for(int j=0;j<3;j++){
            int x=tower-9+2*j,y=160+6*j,w=19-4*j;
            Box(x,y,w,5,0x202648);Box(x+1,y+2,w-2,1,0xB16BA3);Box(x-1,y,w+2,1,0x182242);
        }
        Box(tower-3,134,1,25,0x6A538B);Box(tower+3,145,1,14,0x526FA4);
        Glow(tower,168,24,0xFA72D4,.22f);

        // Vertical hotel signs and radio masts frame the playable silhouette.
        void Block(int x,int w,int top,int tone,int glowColor){
            Box(x,floor,w,top-floor,0x131D3A);
            Box(x+2,top,w-4,4,0x172342);Box(x+6,top+4,w-14,5,0x1D294B);
            Box(x+4,top,2,15,0x122142);Box(x+4,top+15,2,1,glowColor);
            Box(x-1,top-2,w+2,2,0x273A5B);Box(x+1,top-1,w-2,1,tone);
            for(int j=top-8;j>floor+8;j-=8){
                Box(x+3,j-1,w-6,5,0x101936);
                for(int k=4;k<w-4;k+=5){
                    int n=rng.Next(10);
                    Box(x+k,j,3,2,n==0?glowColor:n<3?tone:0x243454);
                }
            }
            Box(x+1,floor,1,top-floor-2,tone);
        }
        Block(7,35,166,0x46588B,0x667DB1);
        Block(45,24,143,0x473F72,0x8E5988);
        Block(377,31,140,0x3B4473,0x5D7E9E);
        Block(411,32,175,0x504376,0xAC638A);
        Block(84,23,119,0x3A4169,0x6B6B96);
        Block(347,19,111,0x373965,0x945D8A);
        // Neon signs use small hand-set pixel masks, no font atlas.
        void Signboard(int x,int y,string[] pattern,int rgb,int under){
            int w=pattern[0].Length,h=pattern.Length;
            Box(x-4,y-4,w+8,h+8,0x111831);Box(x-3,y-3,w+6,h+6,under);
            Box(x-2,y-2,w+4,h+4,0x1E2247);
            Glow(x+w/2,y+h/2,24,rgb,.27f);
            for(int j=0;j<h;j++)for(int i=0;i<pattern[j].Length;i++)
                if(pattern[j][i]=='#')Box(x+i,y+h-j-1,1,1,rgb);
        }
        Signboard(28,161,new[]{
            "    ## ##    ",
            "   ### ###   ",
            "##  ## ##  ##",
            "##         ##",
            " ##  ###  ## ",
            "    #####    ",
            "   #######   ",
            "  #########  ",
            "  ###   ###  "
        },0xC578B9,0x84518D);
        Signboard(405,159,new[]{
            "##         ##",
            "# #       # #",
            "#  #######  #",
            "#           #",
            "#  #     #  #",
            "#  #     #  #",
            "#     #     #",
            " #   # #   # ",
            "  #########  "
        },0x67BACE,0x39738D);

        // Dark parapet and rooftop fascia keep orange and cream silhouettes legible.
        for(int j=0;j<35;j++){
            float v=1-j/35f;
            for(int x=0;x<W;x++){
                int k=(floor+j)*W+x;
                pix[k]=Color.Lerp(pix[k],C(0x152141),.82f*v*v);
            }
        }
        Box(0,67,W,6,0x121A34);Box(0,72,W,1,0x27345A);
        for(int x=4;x<W;x+=20){Box(x,72,2,12,0x141D39);Box(x,72,1,10,0x24304E);}
        Box(0,81,W,2,0x151E3C);Box(0,83,W,1,0x374364);
        Box(0,0,W,floor,0x0B1024);
        for(int x=24;x<424;x+=40){
            Box(x+1,7,38,53,0x141E37);Box(x+2,9,36,48,0x19253F);
            Box(x+3,20,34,25,0x10192E);
            for(int j=0;j<5;j++)Box(x+5,22+j*5,30,2,0x273250);
            Box(x+3,54,3,1,0x4B5675);Box(x+34,54,3,1,0x4B5675);
        }
        Box(24,58,400,4,0x263654);Box(25,59,398,1,0x435274);
        Box(24,46,400,2,0x0A1024);
        for(int x=25;x<424;x+=40)Box(x+3,48,31,1,x<224?0x4B6388:0x6F4776);
        for(int x=23;x<=424;x+=400){
            Box(x-2,0,5,67,0x0C1328);Box(x,0,1,65,0x384365);
        }
        var tex=new Texture2D(W,H,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        tex.SetPixels32(pix);tex.Apply(false,true);
        return Sprite.Create(tex,new Rect(0,0,W,H),Vector2.one*.5f,20,0,SpriteMeshType.FullRect);
    }

    void NeonRoof(Battle b){
        if(!neonSky)neonSky=Midnight();
        drawOrder=-700;
        Paint(neonSky,0,2.65f,1,1,Color.white);
        if(effects){
            Halo(-9.45f,4.92f,3.2f,A(Rose,.21f+.04f*Sin(2.8f*t)));
            Halo(9.38f,4.83f,3.2f,A(PoolBlue,.23f+.04f*Sin(2.9f*t)));
            for(int j=0;j<20;j++){
                float x=Repeat(3.159f*j,20)-10,y=5.2f+Repeat(1.593f*j,2.18f);
                float glow=Max(0,Sin(1.4f*t+j*3.75f));
                RectAt(x,y,.049f,.049f,A(Cream,glow*.77f));
                if(glow>.84f)Halo(x,y,.43f,A(Ice,.38f));
            }
            float x0=4.78f;
            Halo(x0,6.94f,.72f,A(Rose,.55f+.4f*Sin(3*t)));
        }
        drawOrder=100;
        foreach(var a in g.tiles)NeonLedge(a);
        for(int i=0;i<2;i++)NeonBoard(b,i);
    }

    void NeonLedge(Tile a){
        float x=(a.x+a.x2)*.5f,w=a.x2-a.x,h=a.h,y=a.y;
        var rim=C(0x0A1025);
        RectAt(x,y-h*.5f-.036f,w+.064f,h+.096f,rim);
        RectAt(x,y-h*.5f,w,h,a.one?C(0x966137):C(0x7888A8));
        RectAt(x,y-h*.31f,w,h*.62f,a.one?C(0xFFBF53):C(0xE1DEDE));
        RectAt(x,y-.035f,w,.07f,a.one?C(0xFFF4B5):C(0xFFFAE6));
        if(a.one){
            for(float l=a.x+.35f;l<a.x2-.2f;l+=.4f)
                RectAt(l,y-h*.4f,.21f,.053f,C(0x99502F));
            RectAt(x,y-h*.86f,w-.12f,h*.13f,C(0xD27448));
        }else{
            for(int j=-9;j<10;j++)RectAt(j,y-.176f,.024f,.156f,C(0xA2A7BA));
        }
        foreach(int s in signsLR){
            float edge=x+s*(w*.5f-.09f);
            RectAt(edge,y-h*.52f,.16f,h*.95f,C(0x56668B));
            RectAt(edge,y-h*.39f,.11f,h*.54f,C(0xC6CED8));
            RectAt(edge,y-.091f,.072f,.056f,rim);
            if(a.one)RectAt(edge-s*.13f,y-h-.015f,.29f,.038f,s<0?PoolBlue:Rose);
        }
    }
    void NeonBoard(Battle b,int i){
        float x=b.NeonPlateX(i);
        int n=g.won?0:b.Plate(i);
        bool ready=n==1, warn=n==2, hot=n==3, help=ready&&b.NeonMisses>=2;
        Color light=ready?PoolBlue:warn?Gold:hot?Shock:C(0x6A7894);
        float left=b.PlateTime(i), pulse=.5f+.5f*Sin(8*t);
        RectAt(x,-.18f,3.05f,.48f,C(0x09132A));
        RectAt(x,-.19f,2.99f,.35f,C(0x273451));
        RectAt(x,-.2f,2.94f,.25f,C(0x121D34));
        for(int j=-6;j<=6;j++){
            float drift=warn?Sign(j)*Repeat(left*1.2f,.215f):0;
            if(j==0||Abs(j*.211f+drift)<1.41f)
                RectAt(x+j*.211f+drift,-.2f,.175f,.078f,light,j<=0?55:-55);
        }
        RectAt(x,-.014f,3,.064f,light);
        for(int s=-1;s<=1;s+=2){
            float edge=x+s*1.45f;
            RectAt(edge,-.169f,.13f,.34f,Ink);
            RectAt(edge,-.108f,.073f,.19f,light);
        }
        if(n==0)return;
        if(ready){
            for(int j=-1;j<=1;j++)Halo(x+j,.055f,help?2.15f:1.14f,A(light,(help?.42f:.15f)+pulse*.18f));
            if(help)for(int j=-1;j<=1;j++){
                float y=.33f+pulse*.14f;
                Line(x+j-.13f,y,x+j,y-.12f,.056f,Cream);
                Line(x+j+.13f,y,x+j,y-.12f,.056f,Cream);
            }
        }
        if(warn||hot)
            WarnBox("plate",x,b.NeonPlateY(i),3,.5f,Clamp01(b.PlateFrame/45f),b.PlateFrame>=35,hot);
        if(warn){
            RectAt(x,-.36f,3*Clamp01(1-left/.9f),.06f,Cream);
            if(effects)Halo(x,.06f,3.6f,A(Gold,.23f+.11f*pulse));
        }
        bool authored=effects&&(warn||hot)&&Vfx(502,b.PlateFrame*.02f,x,b.NeonPlateY(i));
        if(hot){
            if(!authored){
                float prev=.05f;
                for(int j=1;j<=18;j++){
                    float y=j%3==0?.07f:.17f+.29f*Repeat(Sin(Floor(t*22)+j*13.93f)*93,1);
                    Line(x-1.5f+(j-1)/6f,prev,x-1.5f+j/6f,y,.049f,C(0xF0FFFF));
                    prev=y;
                }
            }
        }
        if(hot)RectAt(x,-.36f,3*Clamp01(left/1.1f),.06f,Shock);
        string status=ready?"感应就绪":(warn?"蓄电 ":"放电 ")+(Ceil(left*10)*.1f).ToString("0.0")+" s";
        Tag(x,-.81f,status,light);
    }

    void NeonCast(Battle b){
        string state=b.NeonState;
        float seconds=b.NeonFrame*.02f,x=b.x,y=b.y;
        bool fan=state=="Breath"&&b.second;
        if(state=="Breath"&&!fan)NeonBreath(b);
        // Residues are visual only. Neither reinstates the live fill or rim.
        if(fan&&b.NeonFanLive)fadingFan=b;
        bool tail=effects&&state=="Ready"&&fadingFan==b&&b.NeonFrame<12;
        if(tail)NeonFan(b,true);
        if(!fan&&!tail){fanStamp=-1;fadingFan=null;}
        if(effects&&state=="Guards"&&b.NeonCueBeat>=230&&b.NeonCueBeat<242){
            float edge=10*b.BreathDir;
            Vfx(508,(50+b.NeonCueBeat-230)*.02f,(x+edge)*.5f,.34f,b.BreathDir,Abs(edge-x)/10);
        }
        if(state=="Aim"||state=="Leap"){
            float tx=b.TargetX;
            bool locked=b.NeonLocked;
            int frame=b.NeonFrame+(state=="Leap"?Battle.JumpTakeoffFrame:0);
            WarnBox("area",tx,b.TargetY,2.5f,.86f,Clamp01(frame*Motor.Dt/1.91f),locked);
            if(effects){
                Vfx(504,frame*.02f,tx,b.TargetY);
                if(state=="Leap")Vfx(503,seconds,x,y+.93f,b.BreathDir);
            }
        }
        if(state=="Recover"&&b.NeonFrame<23&&(!b.second||b.Shielded)){
            // A successful electrical counter goes to Open and has no impact hitbox.
            if(b.NeonFrame==0)WarnBox("area",b.TargetX,b.TargetY,2.5f,.86f,1,true,true);
            if((!effects||!Vfx(505,seconds,b.TargetX,b.TargetY+.25f))&&seconds<.23f)
                Strip("fx/slam",b.TargetX,.49f,3.05f,2.48f,1.39f+seconds);
            if(seconds<.23f)RectAt(b.TargetX,.075f,2.5f,.15f,A(Fire,Clamp01(1-seconds/.23f)));
        }
        float ground=1-Clamp01(y/4);
        Paint(glow,x,.02f,2.2f*ground,.23f,A(Ink,.94f));
        int face=p.x<x?-1:1;
        string key="B04";
        float anim=t;
        bool stunned=b.window>0;
        if(stunned){
            // The prone sprite itself is the interaction cue. A hit changes
            // its tint, never the silhouette, throughout the whole opening.
            key="B04weak";anim=Min(seconds,2.698f);
            Halo(x,y+.65f,4.4f,A(Gold,.69f));
        }else if(state=="Breath"){
            key="B04alt";face=b.BreathDir;anim=seconds;
            if(fan){
                face=Cos(b.FanAngle)<0?-1:1;
                // Keep the cheek inflation in the wind-up frames of the sheet.
                // The final seven frames contain a short horizontal puff.
                anim=b.NeonFanLive&&Abs(Sin(b.FanAngle))<.42f
                    ?.80f+Clamp01((b.NeonFrame-58)/7f)*.347f
                    :Min(.798f,seconds*.684f);
            }
        }else if(state=="Aim"||state=="Leap"||state=="Drop"){
            key="B04attack";face=b.BreathDir;
            // The attack sheet starts its airborne frames at the 1 s mark.
            anim=state=="Aim"?b.JumpWindup:state=="Leap"?1+b.JumpFlightTime:1.47f;
        }else if(state=="Shift"){
            key="B04shift";anim=Min(.797f,seconds);
            Halo(x,y+.75f,4.6f,A(PoolBlue,.68f*Sin(PI*seconds/.8f)));
        }else if(state=="Recover"){
            face=x>0?-1:1;
            if(seconds<.15f){key="B04attack";anim=1.45f+seconds;}
        }
        if(b.Shielded){
            Halo(x,y+.97f,4.38f,C(0x2C92FF,.75f));
            if(!effects)ArtAt("fx/barrier",x,y-.19f,2.56f,2.56f,t);
            float u=g.Since("neonBlock")/.21f;
            if(u<1)Halo(x,y+.96f,3.9f+u*.62f,A(Ice,.84f*(1-u)));
        }
        // A steep downward sector can fit entirely inside the boss's silhouette.
        // Keep that short tell above the body but below the player and hit sparks.
        bool downward=fan&&Sin(b.FanAngle)<-.61f;
        if(fan&&!downward)NeonFan(b);
        ArtAt(key,x,y,1.77f,0,anim,face,g.Since("bossHit")<.09f?C(0xFFAE90):Color.white,true);
        if(downward)NeonFan(b);
        if(effects&&state=="Open"&&b.second&&b.Breaks>0&&b.NeonFrame<23){
            // Contract the electric flash to the floor so the prone body
            // and the first usable frame of the counter remain visible.
            float release=Clamp01((seconds-.06f)/.11f);
            Vfx(506,seconds,x,y+.15f,sy:.48f,alpha:Lerp(.65f,.18f,release));
        }
        if(b.Shielded){
            if(effects)LightAt(GlowKey.KNeonShield,x,y+1.09f,.94f+.06f*Sin(t*7),angle:t*6);
            else for(int j=0;j<4;j++){
                float a=t*1.35f+j*PI*.5f;
                RectAt(x+1.25f*Cos(a),y+1.09f+1.25f*Sin(a),.122f,.122f,Ice,45);
            }
        }
        if(stunned){
            float v=Clamp01(b.window/b.NeonDuration);
            Halo(x,2.01f,1.74f,A(Gold,.86f));
            ArtAt("fx/paw",x,1.70f+.052f*Sin(t*8),.68f,0,t);
            Tag(x,2.82f,"J  "+b.window.ToString("0.0")+" s",Gold);
            RectAt(x,1.61f,1.81f,.131f,Ink);
            RectAt(x-.86f*(1-v),1.61f,1.72f*v,.067f,Gold);
        }
        if(!b.second)for(int i=0;i<2;i++)NeonGuard(b,i);
        foreach(var cue in g.cues){
            float age=g.visualTime-cue.at;
            // The low-effects pass keeps only the shared directional cracks.
            if(cue.id=="neonOut"&&age<.38f){
                ArtAt("E17retreat",cue.x,0,1.03f,0,age*1.84f,-cue.dir,A(Color.white,Clamp01(1.4f-age*4)),true);
                FoeOverlay("foe/vanish",cue.x,cue.y,1.4f,Min(.23f,age));
            }
        }
    }
    void NeonGuard(Battle b,int i){
        float hp=b.GuardHP(i);
        if(hp<=0)return;
        float x=b.NeonShooterX(i);
        int wind=b.GuardWind(i);
        bool charging=wind>=0,locked=wind>=22;
        float a=b.GuardAim(i),dx=Cos(a),dy=Sin(a);
        int dir=charging?(dx<0?-1:1):p.x<x?-1:1;
        float hurt=100;
        for(int n=g.cues.Count-1;n>=0;n--){
            var c=g.cues[n];
            if(c.id=="neonHit"&&Abs(c.x-x)<.05f){hurt=g.visualTime-c.at;break;}
        }
        if(charging){
            WarnNeonGuard(b,i,dx,dy);
            var light=locked?C(0xFF715C):Gold;
            if(effects)Halo(x,.57f,1.82f,A(light,.24f+.16f*wind/35));
            if(!effects||!Vfx(500,wind*.02f,x+.44f*dx,b.NeonShooterY(i)+.49f))
                WarnStamp(3,x+.44f*dx,b.NeonShooterY(i)+.4f+.44f*dy,.54f,.45f,wind/35f);
        }else neonLastWind[i]=-1;
        Paint(glow,x,0,1.37f,.17f,Ink);
        string key=charging?"E17attack":hurt<.29f?"E17hurt":"E17";
        float clock=charging?wind*.0231f:hurt<.29f?hurt:t+.29f*i;
        ArtAt(key,x,0,1.04f,0,clock,dir,hurt<.13f?Fire:Color.white,true);
        if(!effects&&hurt<.18f)FoeOverlay("foe/hit",x,.5f,.96f,hurt);
        RectAt(x,1.189f,1.14f,.169f,Ink);
        Discovery(x,1.95f,b.GuardAlertAge(i));
        for(int j=0;j<4;j++){
            float fill=Clamp01(hp-j),q=x-.39f+.26f*j;
            RectAt(q,1.19f,.226f,.096f,C(0x4D3D6C));
            RectAt(q-.113f*(1-fill),1.19f,.226f*fill,.096f,locked?Fire:Rose);
        }
    }
    // The unified fan owns the outline and fill in both graphics modes.
    // Composite only the artist's F509 brush inside that exact projection.
    void NeonFan(Battle b,bool residual=false){
        if(!residual&&b.WarnZoneOpen)
            WarnFan(b.NeonFanX,b.NeonFanY,b.FanRange,b.FanAngle,b.FanHalf,
                    Clamp01(b.NeonFrame/58f),b.FanLocked,b.NeonFanLive);
        if(!effects)return;
        const int ppu=20,w=20*ppu,h=9*ppu;
        if(!fanLayer){
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){
                name="04B breath ink",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Point
            };
            fanLayer=Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,ppu,0,SpriteMeshType.FullRect);
            fanPixels=new Color32[w*h];
        }
        int frame=b.NeonFrame+(residual?66:0);
        if(fanSource!=b||frame!=fanStamp){
            fanSource=b;fanStamp=frame;fanInked=false;
            // Antialias the wind-up brush only. Keep the attack and its fading artwork unchanged.
            bool smoothTell=SmoothBossWarnings && !b.NeonFanLive && !residual;
            fanLayer.texture.filterMode=smoothTell?FilterMode.Bilinear:FilterMode.Point;
            float dx=Cos(b.FanAngle),dy=Sin(b.FanAngle);
            float sn=Sin(b.FanHalf),cs=Cos(b.FanHalf),range2=b.FanRange*b.FanRange;
            System.Array.Clear(fanPixels,0,fanPixels.Length);
            for(int j=0;j<h;j++){
                float y=(j+.5f)/ppu-b.NeonFanY;
                for(int i=0;i<w;i++){
                    float x=(i+.5f)/ppu-10-b.NeonFanX;
                    float along=x*dx+y*dy,across=y*dx-x*dy;
                    if(along<0||along*sn<Abs(across)*cs||x*x+y*y>range2)continue;
                    var ink=b.NeonFanLive||residual?SectorInk(along-6,across):
                        VfxSample(509,frame*Motor.Dt,along-6,across);
                    if(residual)ink.a=(byte)(ink.a*Clamp01((78-frame)/12f));
                    if(ink.a==0)continue;
                    if(smoothTell){
                        float inside=Min(along*sn-Abs(across)*cs,b.FanRange-Sqrt(x*x+y*y));
                        ink.a=(byte)RoundToInt(ink.a*SmoothStep(0,1,inside*ppu*.6f));
                    }
                    fanInked=true;
                    fanPixels[j*w+i]=ink;
                }
            }
            fanLayer.texture.SetPixels32(fanPixels);
            fanLayer.texture.Apply(false,false);
        }
        if(!fanInked)return;
        Paint(fanLayer,0,4.5f,1,1,A(Color.white,residual||b.NeonFanLive?1:.72f));
        TraceInk(509,frame,b.NeonFanX,b.NeonFanY,1,1,1,b.FanAngle*Rad2Deg);
    }
    void NeonBreath(Battle b){
        int dir=b.BreathDir;
        float w=Abs(10*dir-b.x),x=b.x+.5f*dir*w;
        bool live=b.NeonFrame>=40;
        if(b.WarnZoneOpen)WarnBox("wave",x,0,w,.53f,Clamp01(b.NeonFrame/40f),b.NeonFrame>=30,live,dir);
        bool painted=effects&&Vfx(508,b.NeonFrame*.02f,x,.34f,dir,w/10);
        if(live&&!painted)Strip("fx/breath",x,.29f,w*1.05f,1.54f,b.NeonFrame*.02f,dir);
    }
    void NeonForeground(Battle b){
        foreach(var wave in b.Waves){
            float x=wave.x,y=wave.y,a=Atan2(wave.dy,wave.dx);
            float dx=Cos(a),dy=Sin(a);
            if(!Seen(x,y,.7f))continue;
            if(effects&&Vfx(501,0,x,y,1,1,1,a*Rad2Deg))continue;
            Halo(x,y,1.38f,A(Rose,.76f));
            for(int j=0;j<3;j++){
                float q=.27f+.105f*j;
                RectAt(x-q*dx,y-q*dy,.055f,.27f-j*.06f,A(j==0?Ice:Rose,.78f-j*.14f),a*Rad2Deg);
            }
            var sprite=Art.Get("E17shot");
            var ink=Art.Bounds(sprite);
            float scale=.46f/ink.height;
            Paint(sprite,x-scale*(ink.center.x*dx-ink.center.y*dy),
                y-scale*(ink.center.x*dy+ink.center.y*dx),scale,scale,Color.white,false,a*Rad2Deg);
        }
        if(b.NeonState!="Aim"&&b.NeonState!="Leap")return;
        if(b.NeonState=="Leap"&&b.NeonFrame>=17)return;
        int frame=b.NeonFrame+(b.NeonState=="Leap"?Battle.JumpTakeoffFrame:0);
        float progress=Clamp01(frame*Motor.Dt/1.91f),tip=b.TargetY+1.13f+.10f*(1-progress);
        WarnStamp(2,b.TargetX,tip,.69f,.58f,progress,b.NeonLocked?1:.79f);
        if(b.NeonLocked)WarnStamp(3,b.TargetX,tip,.32f,.27f,progress);
    }
    void NeonRewards(){
        if(!effects)return;
        for(int i=0;i<28;i++){
            float u=Repeat(.1756f*i+t*(.13f+.023f*(i%4)),1);
            float x=Repeat(i*7.223f,20)-10+.25f*Sin(PI*u*3+i);
            RectAt(x,6.6f-u*6.4f,.083f,.044f,A(i%3==0?Ice:i%3==1?Gold:Rose,.77f*Sin(PI*u)),i*31+t*177);
        }
        if(g.wormhole)Halo(g.ExitX,1.17f,4.72f,A(Rose,.61f));
        else if(g.token&&!g.NeedShard)Halo(g.RewardX,.86f,4.22f,A(Mint,.45f));
    }
}
}
