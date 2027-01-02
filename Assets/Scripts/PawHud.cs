using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class Adventure {
    // The approved 240 x 174 design scales around the bottom of the F key.
    const float PawScale=2f/3f, PawY=709-55*PawScale;
    static readonly string[] PawIds={"hudSkill0","hudSkill1","hudSkill2","hudSkill3"};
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
        float hx=heroScreen.x,hy=heroScreen.y-layer.OffsetY;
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
            if(glow>0)MoonGlow(x,y,radius+12,radius+12,Gold,opacity*glow);
            if(over)MoonStamp(radius>28?MoonBit.HoverPower:MoonBit.HoverSkill,x-50,y-50,opacity);
            return opacity;
        }
        float Lift(string id)=>hoverId!=id?0:pressedId==id?1:-2*PawScale;
        void Cap(string id,string key,float x,float y,KeyCode code,float opacity){
            bool main=key=="F";
            float w=(main?34:24)*PawScale,h=(main?24:23)*PawScale;
            Hit(id,x,y,w,h,code);
            y+=Lift(id);
            float cx=x+w*.5f,cy=y+h*.5f;
            if(main)MoonStamp(charged?MoonBit.PowerKeyLit:MoonBit.PowerKey,cx-12,cy-12,opacity);
            else MoonStamp(MoonBit.SkillKey,cx-10,cy-10,opacity);
            if(main&&charged)layer.Text(key,x,y,w,h,11,Col(0x202532,opacity),-1,true);
            else HudLabel(key,x,y,w,h,11,main?MoonGilt:MoonIvory,-1,opacity);
        }

        const float k=PawScale;
        const string powerId="hudPower";
        KeyCode transformKey=charged&&!powered?KeyCode.F:KeyCode.None;
        float alpha=Face(powerId,640,PawY,50*k,transformKey,charged?.34f+.18f*Cos(now*2*PI/1.65f):0);
        float orbY=PawY+Lift(powerId);
        MoonStamp(charged?MoonBit.PawLit:MoonBit.Paw,522,596,alpha);
        MoonStamp(MoonBit.OrbBase,605,orbY-35,alpha);
        paw.Fill(layer,orbY,alpha,charged,fraction,now,fresh);
        MoonStamp(charged?MoonBit.OrbLit:MoonBit.Orb,600,orbY-40,alpha);
        if(charged)MoonStamp(MoonBit.OrbShine,600,orbY-40,alpha*(.73f+.25f*Cos(now*2*PI/1.65f)));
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
            MoonStamp(locked||low||cd>0?MoonBit.Skill4:MoonBit.Skill0+i,x-27,cy-27,a);
            HudArt(PawIcons[i],x-21*k,cy-21*k,42*k,42*k,a*(locked||low?.27f:cd>0?.74f:1));
            if(locked)MoonStamp(MoonBit.Locked,x-12,cy-12,a);
            else if(cd>0||gliding){
                if(cd>0)paw.Sector(layer,slot,x,cy,a,cd/slot.duration);
                string count=gliding?g.glide.ToString("0.0"):CeilToInt(cd).ToString();
                HudLabel(count,x-16,cy-10,32,20,14,0xffffff,-1,a);
            }
            Cap(id,PawKeys[i],x+(i<2?-34:10)*k,y+11*k,key,a);
        }
        paw.costMod=costMod;paw.powered=powered;paw.time=now;paw.run=r;
    }

    // Only the liquid and the skill cooldown wedges change during play.
    // Convert the preview's cubic wave to a table of normalized offsets.
    sealed class PawMasks {
        const int Lens=128, Dial=54;
        readonly float[] wave=new float[Lens];
        readonly int[] leftEdge=new int[Lens];
        readonly int[] angles=new int[Dial*Dial];
        readonly Surface water=new Surface(Lens);
        public readonly Surface[] slots={new Surface(Dial),new Surface(Dial),new Surface(Dial),new Surface(Dial)};
        public Run run;
        public bool powered;
        public float time,costMod;
        float height;

        public PawMasks(){
            for(int i=0;i<angles.Length;i++){
                float x=i%Dial+.5f-Dial/2,y=i/Dial+.5f-Dial/2;
                angles[i]=x*x+y*y>Dial*Dial/4?-1:FloorToInt(Repeat(Atan2(x,y)/(2*PI),1)*256);
            }
            for(int x=0;x<Lens;x++){
                float u=(x+.5f)/Lens;
                wave[x]=3*u*(1-u)*(1-2*u);
                float v=x+.5f-Lens*.5f;
                leftEdge[x]=RoundToInt(Lens*.5f-Sqrt(Lens*Lens*.25f-v*v));
            }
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
                    name="Moon Trace HUD mask",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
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
            water.Release();
            foreach(var slot in slots)slot.Release();
        }
        public void Fill(HudLayer layer,float y,float alpha,bool charged,float fraction,float now,bool fresh){
            height=fresh?fraction:MoveTowards(height,fraction,4*(now-time));
            int h=RoundToInt(Clamp01(height)*Lens);
            if(h==0)return;
            int phase=RoundToInt(Sin(now*1.8f)*12);
            int state=(charged?8192:0)+h*32+phase;
            if(state!=water.state){
                water.state=state;
                Color32 top=Col(charged?0xaa622f:0x359891);
                Color32 mid=Col(charged?0x5c3028:0x153a50);
                Color32 bottom=Col(charged?0xba6a33:0x14706d);
                Color32 rim=Col(charged?0xffda8c:0x86e9db);
                System.Array.Clear(water.pixels,0,water.pixels.Length);
                for(int row=0;row<Min(Lens,h+4);row++){
                    float f=2f*(h-row)/Max(49,h+5);
                    var fill=f<1?Color32.Lerp(top,mid,f):Color32.Lerp(mid,bottom,f-1);
                    for(int x=leftEdge[row];x<Lens-leftEdge[row];x++){
                        float depth=h-row-.5f-wave[x]*phase*.5f;
                        water.pixels[row*Lens+x]=depth<-1?default:depth<1?rim:fill;
                    }
                }
                water.Upload();
            }
            const float k=(PawScale*100-4)/Lens;
            layer.Stamp(water.sprite,640,y,k,k,new Color(1,1,1,alpha));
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
