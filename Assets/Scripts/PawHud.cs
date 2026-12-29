using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class Adventure {
    // The approved 240 x 174 design scales around the bottom of the F key.
    const float PawScale=2f/3f, PawY=709-55*PawScale;
    static readonly string[] PawIds={"hudSkill0","hudSkill1","hudSkill2","hudSkill3"};
    static readonly string[] PawRings={"dash","slam","glide","hiss"};
    static readonly string[] PawIcons={"skill_1","skill_2","skill_3","skill_4"};
    static readonly string[] PawKeys={"1","2","3","4"};
    PawMasks paw;

    void ReleasePawHud(){
        paw?.Release();
        paw=null;
    }

    void PawHud(){
        if(paw==null)paw=new PawMasks();
        var r=g.r;
        var feet=world.Cam.WorldToViewportPoint(new Vector3(g.p.x,g.p.y,0));
        float hx=640+(feet.x-.5f)*layer.Width,hy=360-(feet.y-.5f)*layer.Height-layer.OffsetY;
        float now=g.visualTime;
        bool fresh=paw.run!=r||now<paw.time;
        bool powered=r.power>0,charged=powered||r.energy>=100;
        float fraction=powered?r.power/(r.Suit==5?20:15):r.energy/100f;
        // Keep hit areas fixed during the small hover and press animations.
        float Face(string id,float x,float y,float radius,KeyCode key,float glow){
            HitDisc(id,x,y,radius,key);
            bool over=hoverId==id;
            float dx=Max(0,Abs(hx-x)-36),dy=Max(0,Abs(hy-y)-24);
            float opacity=!over&&dx*dx+dy*dy<radius*radius?.38f:1;
            paw.Disc(layer,x,y+2,radius+1,Col(0x060c1c,.6f*opacity));
            if(over||glow>0)paw.Disc(layer,x,y,radius+2,Col(over?Paper:Gold,opacity*(over?.62f:glow)));
            return opacity;
        }
        float Lift(string id)=>hoverId!=id?0:pressedId==id?1:-2*PawScale;
        void Cap(string id,string key,float x,float y,KeyCode code,float opacity){
            bool main=key=="F";
            float w=(main?34:24)*PawScale,h=(main?24:23)*PawScale;
            Hit(id,x,y,w,h,code);
            y+=Lift(id);
            HudArt(main?"powerkey":"key",x,y,w,h,opacity);
            HudLabel(key,x,y,w,h,11,main?0xffe4a0:0xfff4d8,-1,opacity);
        }

        const float k=PawScale;
        const string powerId="hudPower";
        KeyCode transformKey=charged&&!powered?KeyCode.F:KeyCode.None;
        float alpha=Face(powerId,640,PawY,50*k,transformKey,charged?.34f+.18f*Cos(now*2*PI/1.65f):0);
        float orbY=PawY+Lift(powerId);
        HudArt("medallion",640-50*k,orbY-50*k,100*k,100*k,alpha);
        paw.Fill(layer,orbY,alpha,charged,fraction,now,fresh);
        HudArt("refraction",640-43*k,orbY-43*k,86*k,86*k,alpha);
        HudLabel(powered?CeilToInt(r.power)+"s":r.energy+"%",609,orbY-13*k,62,31*k,17,0xfffbea,-1,alpha);
        Cap(powerId,"F",640-17*k,PawY+31*k,transformKey,alpha);

        // Run.Cost/Cool include equipment and transformation modifiers. Retain the
        // original cast duration even if the transformation ends during cooldown.
        float costMod=r.Mod(5,0);
        for(int i=0;i<4;i++){
            var slot=paw.slots[i];
            if(fresh||costMod!=paw.costMod||powered!=paw.powered)slot.cost=r.Cost(i);
            bool locked=i>=r.unlocked,trial=g.won&&g.token&&!g.tried&&!g.wormhole&&g.L==i+1;
            bool gliding=i==2&&g.glide>0;
            bool low=!trial&&!gliding&&r.energy<slot.cost;
            float cd=locked||trial?0:r.cd[i];
            if(fresh)slot.readyAt=-1;
            if(cd>0&&(fresh||cd>slot.previous))slot.duration=Max(cd,r.Cool(i));
            if(!fresh&&cd==0&&slot.previous>0)slot.readyAt=now;
            slot.previous=cd;

            bool outer=i==0||i==3;
            float x=640+(i<2?-1:1)*(outer?84:38)*k;
            float y=PawY-(outer?10:75)*k;
            string id=PawIds[i];
            var key=locked?KeyCode.None:KeyCode.Alpha1+i;
            float glow=trial?.5f:locked||low||cd>0?0:.64f*Clamp01(1-(now-slot.readyAt)/.52f);
            float a=Face(id,x,y,32*k,key,glow);
            float cy=y+Lift(id);
            HudArt(locked||low?"dim":PawRings[i],x-32*k,cy-32*k,64*k,64*k,a);
            HudArt(PawIcons[i],x-21*k,cy-21*k,42*k,42*k,a*(locked||low?.43f:cd>0?.74f:1));
            if(locked)HudArt("lock",x-12*k,cy-12*k,24*k,24*k,a);
            else if(cd>0||gliding){
                if(cd>0)paw.Sector(layer,slot,x,cy,a,cd/slot.duration);
                string count=gliding?g.glide.ToString("0.0"):CeilToInt(cd).ToString();
                HudLabel(count,x-16,cy-10,32,20,14,0xffffff,-1,a);
            }
            Cap(id,PawKeys[i],x+(i<2?-34:10)*k,y+11*k,key,a);
        }
        paw.costMod=costMod;paw.powered=powered;paw.time=now;paw.run=r;
    }

    // Point-sampled dynamic masks. Reuse the pixel buffers and upload only on a
    // change of liquid height, wave phase or cooldown angle.
    sealed class PawMasks {
        const int Lens=86, Dial=54;
        readonly Color32[] tide=Pixels("tide"),sun=Pixels("sun"),lens;
        readonly Sprite disc;
        readonly int[] angles=new int[Dial*Dial];
        readonly Surface water=new Surface(Lens);
        public readonly Surface[] slots={new Surface(Dial),new Surface(Dial),new Surface(Dial),new Surface(Dial)};
        public Run run;
        public bool powered;
        public float time,costMod;
        float height;
        static Color32[] Pixels(string name)=>Resources.Load<Texture2D>("PlayHUD/"+name).GetPixels32();

        public PawMasks(){
            for(int i=0;i<angles.Length;i++){
                float x=i%Dial+.5f-Dial/2,y=i/Dial+.5f-Dial/2;
                angles[i]=x*x+y*y>Dial*Dial/4?-1:FloorToInt(Repeat(Atan2(x,y)/(2*PI),1)*256);
            }
            var aperture=Resources.Load<Texture2D>("PlayHUD/lens");
            lens=aperture.GetPixels32();
            disc=Sprite.Create(aperture,new Rect(0,0,Lens,Lens),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
        }

        public sealed class Surface {
            public readonly Color32[] pixels;
            public readonly Sprite sprite;
            readonly Texture2D texture;
            public int state=-1,cost;
            public float duration,previous,readyAt;
            public Surface(int size){
                pixels=new Color32[size*size];
                texture=new Texture2D(size,size,TextureFormat.RGBA32,false){
                    name="Paw HUD mask",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Point};
                sprite=Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
            }
            public void Upload(){texture.SetPixels32(pixels);texture.Apply(false,false);}
            public void Release(){Free(sprite);Free(texture);}
        }
        static void Free(Object obj){
            if(!obj)return;
            if(Application.isPlaying)Object.Destroy(obj);else Object.DestroyImmediate(obj);
        }
        public void Release(){
            water.Release();Free(disc);
            foreach(var slot in slots)slot.Release();
        }
        public void Disc(HudLayer layer,float x,float y,float radius,Color color){
            float k=radius*2/Lens;
            layer.Stamp(disc,x,y,k,k,color);
        }
        public void Fill(HudLayer layer,float y,float alpha,bool charged,float fraction,float now,bool fresh){
            height=fresh?fraction:MoveTowards(height,fraction,4*(now-time));
            int h=RoundToInt(Clamp01(height)*Lens);
            if(h==0)return;
            int phase=FloorToInt(now*10)%32;
            int state=(charged?4096:0)+h*32+phase;
            if(state!=water.state){
                water.state=state;
                var source=charged?sun:tide;
                for(int row=0,i=0;row<Lens;row++){
                    int start=(88-h+row)*118+phase;
                    for(int col=0;col<Lens;col++,i++)
                        water.pixels[i]=row<h&&lens[i].a!=0?source[start+col]:default;
                }
                water.Upload();
            }
            layer.Stamp(water.sprite,640,y,PawScale,PawScale,new Color(1,1,1,alpha));
        }
        public void Sector(HudLayer layer,Surface s,float x,float y,float alpha,float fraction){
            int step=CeilToInt(Clamp01(fraction)*256);
            if(step!=s.state){
                s.state=step;
                var ink=new Color32(5,14,34,201);
                var edge=new Color32(171,247,255,255);
                for(int i=0;i<angles.Length;i++){
                    int n=angles[i];
                    s.pixels[i]=n<0||n>step?default:n==step?edge:ink;
                }
                s.Upload();
            }
            layer.Stamp(s.sprite,x,y,PawScale,PawScale,new Color(1,1,1,alpha));
        }
    }
}
}
