using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws
{
    // Rendering is a one-way projection of the simulation. No scene object moves
    // a collider. The same world units are used during tests and ordinary play.
    public sealed partial class WorldView : MonoBehaviour
    {
        public Camera Cam { get; private set; }
        readonly List<SpriteRenderer> pool = new List<SpriteRenderer>(400);
        // A pooled layer can draw unrelated art on the next frame.
        readonly List<SpriteRenderer> materialOverrides=new List<SpriteRenderer>(8);
        Material spriteDefault;
        void UseLayerMaterial(SpriteRenderer layer,Material material){
            if(!spriteDefault)spriteDefault=layer.sharedMaterial;
            layer.sharedMaterial=material;
            materialOverrides.Add(layer);
        }
        readonly List<Sign> signs = new List<Sign>(24);
        struct Sign { public float x, y; public string text; public Color color; }

        public StageLayout inScene;
        StageLayout stage;
        string piece;
        int drawOrder,shown=-1,roomVersion=-1;
        int used, previous, version = -1;
        // The four satellite rooms keep their own editable copy of 05B
        // one order behind the main preview plate. In play each room has
        // a dedicated full-resolution sky from OrbitWindow.
        internal static bool IsPreviewBackdrop(SpriteRenderer r,int index)=>
            r.sortingOrder==-2000||(index==9&&r.sortingOrder==-2001&&r.sprite&&r.sprite.name=="05B");
        void Stage(bool title,bool snap){
            int next=title?-1:2*(g.L-1)+(g.b==null?0:1);
            if(shown!=next){
                if(stage){
                    stage.gameObject.SetActive(false);
                    if(stage!=inScene){initialized.Remove(stage);Destroy(stage.gameObject);}
                }
                stage=null;shown=next;roomVersion=-1;
                if(next>=0){
                    if(inScene&&inScene.index==next)stage=inScene;
                    else {
                        var original=StageLayout.Template(next);
                        if(original)stage=Instantiate(original,transform,false);
                    }
                    if(stage){
                        stage.gameObject.SetActive(true);
                        if(!initialized.Contains(stage)){
                            stage.Prepare(g.map);initialized.Add(stage);
                            // Only replace DistantViews. Preserve authored buildings and all gameplay layers.
                            foreach(var r in stage.GetComponentsInChildren<SpriteRenderer>(true))
                                if(IsPreviewBackdrop(r,next))r.enabled=false;
                        }
                    }
                }
            }
            if(!stage)return;
            if(snap||roomVersion!=g.version){stage.SyncRoom(g);roomVersion=g.version;}
            stage.Begin(g);
        }
        readonly HashSet<StageLayout> initialized=new HashSet<StageLayout>();
        float cx, cy, hw, hh, t, focus, look, lastTime;
        bool effects;
        Game g;
        Motor p;
        Sprite white, glow;
        Texture2D halo;


        static Color C(int rgb, float alpha = 1) => new Color32((byte)(rgb >> 16),(byte)(rgb >> 8),(byte)rgb,(byte)(alpha * 255));
        static Color A(Color c, float a) { c.a=a; return c; }
        static readonly Color Ink=C(0x111C33), Cream=C(0xFFF1D0), Gold=C(0xFFCC56), Mint=C(0x72FFCD), Fire=C(0xFF634B), Ice=C(0x81E8FF);
        static readonly Color[] Themes={Ink,C(0xEF7358),C(0x69DE92),C(0xFFA15E),C(0xFD7BD8),C(0xA591FF)};
        static readonly Color[] Doors={Ice,Gold,Mint,C(0xFF8DA4),C(0xCA9CFF),C(0xFF9969),C(0x8DBDFF)};
        Color accent;
        void Awake()
        {
            Cam=new GameObject("Route camera").AddComponent<Camera>();
            Cam.transform.SetParent(transform,false);
            Cam.transform.position=new Vector3(0,0,-10);
            Cam.orthographic=true;
            Cam.orthographicSize=5.4f;
            Cam.clearFlags=CameraClearFlags.SolidColor;
            Cam.backgroundColor=new Color32(34,42,56,255);
            Cam.allowHDR=false;
            Cam.allowMSAA=false;
            Cam.depth=8;
            var tex=Texture2D.whiteTexture;
            white=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,tex.width,0,SpriteMeshType.FullRect);
            CreateGlow();
        }
        void CreateGlow(){
            halo=new Texture2D(64,64,TextureFormat.RGBA32,false);
            halo.wrapMode=TextureWrapMode.Clamp;
            var pixels=new Color32[4096];
            for (int i=0;i<pixels.Length;i++){
                float r=Clamp01(1-new Vector2(i%64-31.5f,i/64-31.5f).magnitude/32);
                pixels[i]=new Color32(255,255,255,(byte)(r*r*255));
            }
            halo.SetPixels32(pixels);halo.Apply(false,true);
            glow=Sprite.Create(halo,new Rect(0,0,64,64),Vector2.one*.5f,64,0,SpriteMeshType.FullRect);
        }
        void OnDestroy()
        {
            TrimLight(true);
            DisposePipes();
            DisposePracticeScenery();
            DisposeScenery();
            ReleaseEntranceEffects();
            ReleaseEntranceArt();
            DisposeFightGuide();
            ReleaseGate();
            ReleaseCombatInk();
            ReleaseTerrainFeedback();
            ReleaseWarnings();
            if(white)Destroy(white);
            if(glow)Destroy(glow);
            if(halo)Destroy(halo);
            ReleaseNeon();
            ReleaseWu();
            if(woods){Destroy(woods.texture);Destroy(woods);}

        }
        bool Seen(float x,float y,float margin=2) => Abs(x-cx)<hw+margin&&Abs(y-cy)<hh+margin;
        void Paint(Sprite s,float x,float y,float sx,float sy,Color color,bool flip=false,float angle=0)
        {
            if(!s||sx<=0||sy<=0||color.a<=0)return;
#if UNITY_EDITOR
            if(lessonPreview!=null){
                lessonPreview(s,x,y,sx,sy,color,flip,angle);
                return;
            }
#endif
            if(used==pool.Count){
                var sr=new GameObject("Layer "+used).AddComponent<SpriteRenderer>();
                sr.transform.SetParent(transform,false);
                sr.sortingOrder=used;
                pool.Add(sr);
            }
            var r=pool[used++];r.sortingOrder=drawOrder++;
            if(!r.enabled)r.enabled=true;
            if(r.sprite!=s)r.sprite=s;
            r.color=color;r.flipX=flip;
            var tr=r.transform;
            tr.SetPositionAndRotation(new Vector3(x,y,0),angle==0?Quaternion.identity:Quaternion.Euler(0,0,angle));
            tr.localScale=new Vector3(sx,sy,1);
        }
        void RectAt(float x,float y,float w,float h,Color color,float angle=0)=>Paint(white,x,y,w,h,color,false,angle);
        void Halo(float x,float y,float radius,Color color)
        {
            if(effects)Paint(glow,x,y,radius,radius,color);
        }
        void Line(float x,float y,float x2,float y2,float width,Color color,bool dashed=false)
        {
            float dx=x2-x,dy=y2-y,len=Sqrt(dx*dx+dy*dy),angle=Atan2(dy,dx)*Rad2Deg;
            int n=dashed?Max(1,CeilToInt(len/.34f)):1;
            for(int i=0;i<n;i++){
                float u=(i+.5f)/n;
                RectAt(x+dx*u,y+dy*u,len/n*(dashed?.62f:1),width,color,angle);
            }
        }
        // Powered sheets share their base motion, reference box and exposures.
        // Keep the new aura, but omit the old streaks baked into both sheets.
        string CombatPose(string key){
            if(!effects)return key;
            switch(key){
                case "dash":case "superDash":return "clean/dash";
                case "j1":case "superJ1":return "clean/j1";
                case "j2":case "superJ2":return "clean/j2";
                case "j3":case "superJ3":return "clean/j3";
                default:return key;
            }
        }
        // x is the centre of the ink rectangle. y is its lower edge.
        void ArtAt(string key,float x,float y,float h,float w=0,float clock=0,int face=1,Color? tint=null,bool actor=false,Material material=null)
        {
            var s=Art.Get(CombatPose(key),clock);
            if(!s)return;
            Rect b=actor?Art.Reference(s):Art.Bounds(s);
            float sy=h/b.height,sx=w>0?w/b.width:sy;
            float ax=x-b.center.x*sx*face,ay=y-b.yMin*sy;
            if(actor&&g.Introducing&&entryBlend>0&&key.StartsWith("B0",System.StringComparison.Ordinal)){
                // Draw this body only once, in the moving portrait layer.
                var bounds=Art.Bounds(s);
                var source=CombatPose(key);
                entryBody=new Portrait(source,Art.IndexAt(source,clock),ax+bounds.center.x*sx*face,
                    ay+bounds.yMin*sy,bounds.height*sy,face<0);
                return;
            }
            if(stage&&stage.Draw(piece,key,s,ax,ay,sx,sy,tint??Color.white,face<0,drawOrder,material)){drawOrder++;return;}
            int index=used;
            Paint(s,ax,ay,sx,sy,tint??Color.white,face<0);
            if(material&&index<used)UseLayerMaterial(pool[index],material);
        }
        void Tag(float x,float y,string text,Color c)
        {
            if(!string.IsNullOrEmpty(text)&&Seen(x,y,0)) signs.Add(new Sign{x=x,y=y,text=text,color=c});
        }
        // At 1280x720 the forest cutouts use the approved 64 px per unit.
        float SceneryX(float x)=>Clamp(x,g.left+hw-(g.L==2?2.1f:1.6f),g.right-hw+(g.L==2?2.15f:1.6f));
        void Follow(bool snap)
        {
            bool arena=g.b!=null;
            float aspect=Max(.5f,Cam.aspect),dt=Min(.06f,Time.unscaledDeltaTime);
            hh=arena?Max(5.45f,(g.right-g.left+1.2f)/(2*aspect)):Max(g.L==2?5.625f:5.4f,6.1f/aspect);
            hw=hh*aspect;
            if(UpdateScopeCamera())return;
            float x,y;
            if(arena){
                x=(g.left+g.right)*.5f;
                y=g.bottom+(g.L==3?3.6f:g.L==5?3.1f:g.L==4?2.85f:2.6f);
            }else{
                if(snap) {focus=p.y;look=p.face*1.65f;}
                if(p.floor!=null||p.vine!=null||g.glide>0)focus=p.y;
                else focus=Clamp(focus,p.y-1.45f,p.y+1.65f);
                look=Lerp(look,p.face*1.65f,1-Exp(-3.6f*dt));
                x=SceneryX(p.x+look);
                y=Clamp(focus+1.35f,g.bottom+1.1f,g.top+1.5f);
            }
            if(snap||arena||Abs(x-cx)>hw*.85f||Abs(y-cy)>hh){
                cx=x;cy=y;
            }else{
                cx=Lerp(cx,x,1-Exp(-8*dt));
                cy=Lerp(cy,y,1-Exp(-6*dt));
            }
            if(g.L==3&&arena){hh=Max(7.65f,13.6f/aspect);hw=hh*aspect;cy=3.6f;}
            if(g.L==4&&arena){
                // At 1280x720 the roof sits on row 519, clear of both HUD bands.
                hh=Max(6f,10.666667f/aspect);hw=hh*aspect;cx=0;cy=2.65f;
            }
            Cam.backgroundColor=C(0x222A38);
            if(g.L==5&&arena){hh=Max(6.2f,10.15f/aspect);hw=hh*aspect;cy=g.bottom+3.58f;Cam.backgroundColor=C(0x11192A);}
            PipeCamera();
            Cam.orthographicSize=hh;
            Cam.transform.position=new Vector3(cx,cy,-10);
        }
        void Platform(Tile a)
        {
            if(a.x2<cx-hw-.2f||a.x>cx+hw+.2f||a.y<cy-hh||a.y-a.h>cy+hh)return;
            float x=(a.x2+a.x)*.5f,w=a.x2-a.x,h=a.h,y=a.y,b=y-h;
            bool one=a.one;
            Color face=a.noDrop?C(0x94E5D5):one?C(0xFFCB47):C(0xF6EBD5);
            RectAt(x+.035f,y-h*.5f-.09f,w+.06f,h+.06f,C(0x071023,.62f));
            RectAt(x,y-h*.5f,w,h,Ink);
            RectAt(x,y-h*.42f,w-.055f,h*.81f,a.noDrop?C(0x087F79):one?C(0x985227):C(0x9B9CAE));
            RectAt(x,y-h*.34f,w-.065f,h*.67f,face);
            RectAt(x,y-.032f,w-.04f,.065f,a.noDrop?C(0xDFFFF8):one?C(0xFFF293):C(0xFFFEF6));
            if(a.noDrop)return;
            if(one){
                int n=Max(2,FloorToInt(w/.44f));
                for(int i=0;i<n;i++)RectAt(a.x+w*(i+.5f)/n,y-h*.42f,w/n*.6f,.044f,C(0x8D5520));
                return;
            }
            if(h>.6f){
                RectAt(x,y-h*.52f,w-.08f,h-.14f,C(0xCBC9C5));
                RectAt(x,y-.12f,w-.045f,.16f,Cream);
                RectAt(x,b+.135f,w-.07f,.105f,C(0x7B8192));
                if(w>.43f)for(float k=y-.4f;k>b+.22f;k-=.39f)
                    RectAt(x,k,w-.24f,.035f,C(0x8C94A1));
            }else{
                for(float k=a.x+1.55f;k<a.x2-.19f;k+=1.55f){
                    if(k<cx-hw||k>cx+hw)continue;
                    RectAt(k,y-h*.375f,.03f,h*.55f,C(0xD2C7B7));
                }
            }
            foreach(int side in signsLR){
                if(w<.42f)break;
                float k=x+side*(w*.5f-.13f);
                RectAt(k,y-.132f,.15f,.11f,accent);
                RectAt(k,y-.132f,.048f,.048f,Ink);
            }
        }
        static readonly int[] signsLR={-1,1};
        void Zone(float x,float y,float w,float h,bool live,bool locked=false)
        {
            if(w<.02f||h<.02f)return;
            float a=x-w*.5f,b=x+w*.5f;
            Color color=live?Fire:locked?C(0xFF9861):Gold;
            RectAt(x,y+h*.5f,w,h,A(color,live?.34f:locked?.16f:.085f));
            bool dashed=!live&&!locked;
            Line(a,y,b,y,.06f,color,dashed);
            Line(a,y+h,b,y+h,.038f,color,dashed);
            if(w<11){
                Line(a,y,a,y+h,.04f,color,dashed);
                Line(b,y,b,y+h,.04f,color,dashed);
            }
            if(live)
                for(float u=a+.1f;u<b-.1f;u+=.28f)
                    RectAt(u,y+.105f,.075f,.16f,C(0xFFF1A5,.65f),-32);
        }
        void Trap(Device d)
        {
            float x=d.x,y=d.y,w=d.w,h=d.h,a=Max(0,d.t-d.safe-d.warn);
            bool warn=d.phase==1,hot=d.phase==2,locked=warn&&d.t>d.safe+d.warn-.18f;
            Color color=hot?Fire:warn?Gold:C(0x7192A9);
            if(d.key=="pulse"){
                if(warn||hot){
                    RectAt(x,y,.065f,.065f,color);
                    for(int i=0;i<36;i++){
                        float angle=i*10*Deg2Rad;
                        RectAt(x+2*Cos(angle),y+2*Sin(angle),hot||locked?.38f:.205f,.052f,color,90+i*10);
                    }
                    Halo(x,y,4.6f,A(color,.75f));
                }
                Strip("fx/pulse",x,y,4.42f,4.42f,d.t);
                return;
            }
            if(d.key=="gear"){
                float range=d.a.travel>0?d.a.travel:3;
                Line(d.a.x-range,y+.7f,d.a.x+range,y+.7f,.06f,color,true);
                if(warn)Zone(d.a.x,y,range*2+w,h,false,locked);
                if(hot)Zone(x,y,w,h,true);
                ArtAt("gear",x,y,h,w,hot?a:0,1,hot?Color.white:color);
                return;
            }
            // The plate checks the foot centre with a 0.18 margin on both sides.
            bool plate=g.L==4&&d.key=="electric";
            bool press=d.pressBlock!=null;
            float footprint=plate||press?2*d.HitHalfWidth:w;
            if(press&&warn)h=Device.PressHeight;
            if(warn||hot&&!press)Zone(x,y,footprint,h,hot,locked);
            if(press&&hot)color=Mint;
            switch(d.key){
                case "press":
                    ArtAt("dropStripe",x,y+.02f,.11f,w);
                    float head=d.a.y;
                    if(hot)head=y;
                    else if(d.phase==3)head=Lerp(y,d.a.y,a-d.active<=0?0:(a-d.active)/d.reset);
                    else if(warn){
                        float drop=Clamp01((d.t-d.safe-d.warn+.12f)/.12f);
                        head=Lerp(head-.07f*(1+Sin(t*32)),y,drop*drop);
                    }
                    float headX=hot?x:d.phase==3?Lerp(x,d.a.x,(a-d.active)/d.reset):d.a.x;
                    RectAt(d.a.x,d.a.y+.9f,w*.8f,.15f,Ink);
                    Line(d.a.x,d.a.y+.91f,headX,head+.46f,.23f,C(0x8699AF));
                    Line(d.a.x-.045f,d.a.y+.91f,headX-.045f,head+.46f,.065f,Cream);
                    ArtAt("press"+g.L,headX,head,Device.PressHeight,w);
                    RectAt(headX,head+.53f,.38f,.09f,color);
                    break;
                case "laser":
                    Strip("fx/laser",x,y+.49f,w*1.16f,1.41f,d.t);
                    break;
                case "spikes":
                    Strip("fx/spikes"+g.L,x,y+.44f,w*1.52f,1.26f,d.t);
                    break;
                case "steam":{
                    // The grille sits in the floor. Only the plume uses the
                    // trap's hazard dimensions, including in the workshop lesson.
                    float charge=Clamp01((d.t-d.safe)/d.warn);
                    float pose=warn?.19f+.40f*charge:hot?.61f:d.phase==3?.73f:.01f;
                    ArtAt("meowlVent",x,y-.35f,.51f,2.12f,pose);
                    if(hot){
                        float age=Clamp01(a/d.active)*(Art.Duration("meowlJet")-.001f);
                        Strip("meowlJet",x,y+.5f*h+.055f,w*1.09f,h*1.065f,age);
                    }
                    break;
                }
                case "electric":
                    Strip("fx/electric",x,y+.51f,w*1.07f,1.22f,d.t);
                    break;
                default:
                    if(hot)ArtAt(d.key,x,y,h,w,a);
                    else{
                        RectAt(x,y+.074f,w,.15f,Ink);
                        RectAt(x,y+.085f,w-.05f,.105f,C(0x718296));
                        for(float k=x-w*.5f+.14f;k<x+w*.5f;k+=.25f)
                            RectAt(k,y+.085f,.12f,.063f,color);
                    }
                    break;
            }
            if(plate&&(warn||hot)){
                // Neighbouring plates can be half a cycle apart. Give each its own clock.
                float progress=warn?Clamp01((d.t-d.safe)/d.warn):1-Clamp01(a/d.active);
                float barY=y+.69f;
                RectAt(x,barY,w,.105f,Ink);
                if(progress>.001f)RectAt(x-.5f*w*(1-progress),barY,w*progress,.075f,color);
                for(int side=-1;side<=1;side+=2)
                    RectAt(x+side*d.HitHalfWidth,y+.25f,.055f,.5f,color);
            }
            if(warn&&Abs(p.x-x)<5)Tag(x,y+h+.23f,d.a.name,Gold);
        }
        void Pickup(string name,float x,float y,Color c,float size=.55f)
        {
            y+=.16f+.072f*Sin(3.6f*t+x);
            Halo(x,y+size*.5f,size*3.4f,A(c,.55f));
            ArtAt(name,x,y,size,0,t);
            if(effects){
                float u=Repeat(t*.74f+x,.92f);
                RectAt(x+.22f*Cos(t*3+x),y+size*.5f+u,.058f,.058f,A(c,1-u),45);
            }
        }
        void Bucket(float x,float y,float h,bool falling=false)
        {
            if(!falling){
                ArtAt("rope"+g.L,x,y+h-.16f,.56f,.072f);
                ArtAt("hook"+g.L,x,y+h+.19f,.36f);
            }
            ArtAt("barrel"+g.L,x,y,h,1.43f,0,1,falling?C(0xFFBA90):Color.white);
        }
        // The practice rig is created by SetupWorks, outside the authored StageLayout.
        void LessonCable(Node a)
        {
            var wire=Art.Get("bellWire");
            if(!wire)return;
            float start=a.y+1.05f,end=a.by+.67f,top=end+.88f;
            void Span(float x,float y,float length,float angle){
                int count=Max(1,CeilToInt(length*56/32));
                float step=length/count;
                for(int i=0;i<count;i++){
                    float offset=(i+.5f)*step;
                    Paint(wire,x+(angle==0?offset:0),y+(angle==0?0:offset),
                        (step+.006f)/wire.bounds.size.x,8f/56/wire.bounds.size.y,Color.white,false,angle);
                }
            }
            Span(a.x,start,top-start,90);
            Span(a.x,top,a.bx-a.x,0);
            Span(a.bx,end,top-end,90);
            ArtAt("bellPlug",a.x,start-.14f,.28f);
            ArtAt("bellPlug",a.bx,end-.14f,.28f);
        }
        void BellSwitch(float x,float y,bool pressed)
        {
            ArtAt("cord"+g.L,x,y+.61f,.44f,.085f);
            ArtAt((pressed?"callDown":"call")+g.L,x,y+.045f,.68f);
        }
        void Chime(float x,float y,float swing)
        {
            float clock=swing>0?Min(.936f,1-swing):0;
            Strip("fx/bell"+g.L,x,y+.19f,1.81f,1.55f,clock);
            if(swing>0)Halo(x,y,1.65f,A(Gold,.55f*swing));
        }
        void Pull(float x,float y,bool spent)
        {
            bool ring=g.L==4;
            float h=ring?(spent?1.45f:1.28f):.83f;
            ArtAt((spent?"releaseDown":"release")+g.L,x,y+(ring?1.44f-h:.035f),h,ring?.435f:0);
        }
        void Gate(float x,float y,bool ready)
        {
            if(DrawGate(x,y,ready))return;
            // Retain the old marker if a resource is missing from a custom build.
            var col=ready?Mint:Fire;
            Halo(x,y+.75f,2.8f,A(col,.44f));
            ArtAt("fx/gate",x,y-.07f,1.91f,1.85f,ready?Min(.766f,g.Since("gate")):0,1,ready?Color.white:C(0xAFAEC0));
            if(!ready||g.Since("gate")>.56f)ArtAt(ready?"open":"lock",x,y+.47f,.53f);
        }
        int BucketGoal(Device bucket){
            return 1;
        }
        void RouteMarks(Tile a){
            if(a.x2<cx-hw||a.x>cx+hw||Abs(a.y-cy)>hh)return;
            float x=(a.x+a.x2)*.5f,y=a.y;
            switch(a.id){
                case "market-v2-step":
                    RectAt(x,y-.12f,Min(a.x2-a.x,1.8f),.105f,C(0x13887C));
                    break;
                case "market-v2-arena-left":
                    if(Abs(p.x-x)<4)Tag(x,y+.85f,"Shift  ↗",Mint);
                    break;
                case "L4-main-v2-v2":
                    if(Abs(p.x-a.x2)<4&&p.y<y+1.5f)Tag(a.x2-.7f,y+.95f,"↗ 回到主路",Mint);
                    break;
                case "L4-main-v2-v67":
                    foreach(var press in g.devices){
                        if(press.a.id!="L4-main-v2-press-2")continue;
                        float lo=Max(a.x,press.x-press.w*.5f),hi=Min(a.x2,press.x+press.w*.5f);
                        if(hi<=lo)break;
                        RectAt((lo+hi)*.5f,y-.125f,hi-lo,.17f,C(0xEA7134));
                        if(hi+.8f<a.x2&&Abs(p.y-y)<2.5f)Tag((hi+a.x2)*.5f,y+.5f,"S  ↓",Gold);
                        break;
                    }
                    break;
                case "L5-main-v2-v42":
                    Tag(x,y+.78f,"起跳后按 3 滑翔",Mint);
                    break;
            }
        }
        void DeviceView(Device d,bool nearest)
        {
            float x=d.x,y=d.y;
            if(d.used&&d.key!="rope")return;
            if(g.L==4&&d.key=="rope"&&d.used){
                var bucket=g.devices.Find(v=>v.a.id==d.a.link&&v.key=="barrel");
                if(bucket!=null&&Seen(bucket.a.x,bucket.a.y))
                    ArtAt("hook4",bucket.a.x,bucket.a.y+1.23f,.36f);
            }
            if(d.a.id=="lesson-cord"&&Seen(x,y,5))LessonCable(d.a);
            if(d.key=="bell"&&Seen(d.a.bx,d.a.by))Chime(d.a.bx,d.a.by,Max(0,d.cd)/Game.BellSeconds);
            if(!Seen(x,y,Max(4,d.a.h))&&!(d.key=="barrel"&&Seen(d.a.x,d.a.y)))return;
            if(d.Period>0){Trap(d);return;}
            string label=null;
            float tagY=y+1.16f;
            Color col=nearest?Mint:Cream;
            string n=d.a.name;
            switch(d.key){
                case "guide":
                    ArtAt("guide",x,y,.96f,0,t,-1);
                    if(nearest&&g.page==Page.Play)Strip("fx/talk",x-.67f,y+1.02f,.72f,.72f,t);
                    label=nearest?"E  哈基米德":"哈基米德";tagY=y+1.40f;
                    break;
                case "shop":
                    ArtAt("shopBack",x,y,1.86f,2.1f,0,1,C(0xE1C8BC));
                    ArtAt(d.a.merchantId,x,y+.27f,1.03f,0,t,-1,null,true);
                    ArtAt("shop",x,y,.52f,1.92f);
                    col=nearest?Mint:Gold;
                    label=(nearest?"E  ":"")+n;tagY=y+2.12f;
                    break;
                case "flag":
                    if(g.L==5&&d.a.zone>0){
                        RectAt(x,y+.33f,.085f,.66f,C(0x88CFC6));
                        RectAt(x,y+.045f,.42f,.09f,C(0x508D89));
                        label=d.a.zone.ToString("00");tagY=y+.68f;col=Mint;
                    }else{
                        ArtAt("flag",x,y,.94f);
                        label=n;
                    }
                    break;
                case "door":
                    Gate(x,y,g.Ready);tagY=y+2.65f;
                    if(g.Crossing)return;
                    col=g.Ready?Mint:Gold;
                    label=g.Ready?(nearest?"E  首领门":"首领门"):!g.HasMap?"缺少碎片":"还差 "+g.RemainingTotal+" 只";
                    break;
                case "bell":
                    BellSwitch(x,y,d.cd>0);
                    col=nearest?Mint:Gold;label="拉铃 "+n.Substring(n.Length-1);tagY=y+1.36f;
                    if(d.cd>0||nearest)Halo(d.a.tx,d.a.ty+.28f,1.65f,Gold);
                    break;
                case "barrel":
                    float up=d.on?Clamp01(d.fall/.35f):1;
                    float px=Lerp(x,d.a.x,up),py=Lerp(y,d.a.y,up);
                    if(d.on)Zone(x,y,d.w,d.h,d.phase==2,true);
                    ArtAt("dropStripe",x,y+.02f,.11f,d.w);
                    Bucket(px,py,1.04f,up<1);
                    int goal=BucketGoal(d);
                    if(!d.on)Tag(px,py-.29f,n+"  "+d.inside+"/"+goal,d.inside>=goal?Mint:Ice);
                    break;
                case "rope":
                    Pull(x,y,d.used);col=d.used?C(0xA9B8C5):nearest?Mint:Ice;
                    label=(d.used?"已放 ":"放桶 ")+n.Substring(n.Length-1);
                    if(!d.used&&g.L==5){
                        foreach(var bucket in g.devices){
                            if(bucket.a.id!=d.a.link||bucket.key!="barrel")continue;
                            int needed=BucketGoal(bucket);
                            label+="  "+bucket.inside+"/"+needed;
                            col=bucket.inside>=needed?Mint:Ice;
                            break;
                        }
                    }
                    tagY=y+(g.L==4?1.78f:1.21f);
                    break;
                case "button":
                    Strip("fx/pad"+g.L,x,y+.17f,1.32f,.57f,d.on?.24f:Min(.209f,d.t*.7f));
                    col=d.on?Mint:Gold;label=d.on?"已接通":n;tagY=y+(g.IsPractice&&d.on?1.63f:.56f);
                    break;
                case "box":
                    ArtAt("dropStripe",d.a.tx,d.a.ty+.02f,.11f,2);
                    Strip("fx/crate",x,y+.39f,1.34f,1.2f,d.on?.32f+.479f*Clamp01(1-d.fall/.6f):0);
                    if(g.CanPushBox(d))label="K  推箱";
                    if(!d.on)Line(x-1.32f,y+.055f,x-.46f,y+.055f,.055f,Mint);
                    break;
                case "vine":
                    float h=d.a.h;
                    for(float offset=0;offset<h;offset+=.65f)
                        ArtAt(offset==0?"vineEnd":"vine",x,y+offset,Min(.69f,h-offset+.03f),.32f);
                    ArtAt("vineTop",x,y+h-.44f,.48f,.58f);
                    if(Abs(p.x-x)<1.5f&&p.vine==null){label="W  抓藤";tagY=y+.28f;}
                    break;
                case "portal":case "pipe":
                    if(d.key=="pipe"&&g.PipeAt(d.a)!=null)return;
                    bool tp=d.key=="portal",powered=g.Powered(d),ok=powered&&d.cd<=0;
                    int index=tp?n[n.Length-1]-'1':(n[0]>='A'&&n[0]<='G'?n[0]:n[n.Length-1])-'A';
                    col=Doors[Clamp(index,0,6)];
                    if(!ok)col=C(0xA7A7AE);
                    Halo(x,y+.7f,2,A(col,.55f));
                    if(tp&&g.L==5&&index>=0&&index<Doors.Length){
                        Strip(ScopeGates[index],x,y+.78f,1.64f,1.84f,t+scopeClock,1,ok?Color.white:col);
                        DrawScope(d,Doors[index]);
                    }
                    else if(tp)Strip("fx/paired",x,y+.78f,1.64f,1.84f,t,1,col);
                    else Pipe(x,y,.84f,.83f,ok,col);
                    if(!powered)ArtAt("lock",x,y+.32f,.36f);
                    label=tp?n:((char)('A'+index))+" 管"+(powered?" ↔":g.L==4?" · 先取片":" · 断电");
                    tagY=y+(tp?1.89f:1.13f);
                    break;
                case "shard":
                    if(g.Powered(d)){
                        Pickup("shard",x,y,Ice,.66f);label="九命碎片";col=Ice;
                    }else{
                        ArtAt("shard",x,y+.16f,.66f,0,t,1,C(0x8593A9));
                        ArtAt("lock",x,y+.22f,.48f);
                        label="先通过 B 管";col=Gold;
                    }
                    break;
                case "mint":Pickup("mint",x,y,Mint);break;
                case "yarn":
                    Pickup("yarn",x,y,C(0xFF6CD8),.44f);
                    if(Abs(x-p.x)<3){label="毛线球";col=Gold;}
                    break;
            }
            if(nearest&&d.key!="guide"&&d.key!="shop"&&d.key!="door"&&d.Usable)label="E  "+label;
            Tag(x,tagY,label,col);
        }
        void Exploration()
        {
            Device near=g.Closest();
            Pipes(near);
            foreach(var a in g.tiles)RouteMarks(a);
            foreach(var d in g.devices){piece=d.a.id;DeviceView(d,d==near);}
            foreach(var d in g.inactiveDevices){
                piece=d.a.id;DeviceView(d,false);
            }
            piece=null;
            foreach(var d in g.drops)if(!d.taken&&Seen(d.x,d.y)){
                if(d.shop==null)Pickup("mint",d.x,d.y,Mint);
                else{
                    Pickup("Q0"+d.shop.set[d.slot]+"-"+"HNT"[d.slot],d.x,d.y,Gold);
                    if(g.Near(d.x,d.y,1))Tag(d.x,d.y+1,"E  装备",Gold);
                }
            }
            foreach(var f in g.foes){piece=f.data.id;Enemy(f);}
            foreach(var f in g.inactiveFoes){piece=f.data.id;Enemy(f);}
            piece=null;
            DrawShots();
        }
        void Mark(Battle.Mark m)
        {
            if(g.L<=3 ? WarnEarlyBoss(m) : WarnLateBoss(m))return;
            float x=m.x,y=m.y,w=m.w,h=m.h;
            bool ready=m.phase==3;
            Color col=ready?Mint:m.phase==1?Gold:m.phase==2?Fire:C(0xB5BCCD);
            switch(m.kind){
                case "zone":
                    Zone(x,y,w,h,m.phase==2,m.text=="锁定");
                    BossZone(m);
                    break;
                case "enemy":
                    string actor="E"+((g.L-1)*5+(g.L==1?2:1)).ToString("00");
                    bool firing=g.L==1&&m.phase==1;
                    ArtAt(actor+(firing?"attack":ready?"walk":""),x,y,h,0,firing?g.b.AimClock:t,p.x<x?-1:1,ready?Mint:Color.white,true);
                    if(g.L==1){
                        // An energy pickup can occupy the same column as this archer.
                        bool supply=false;
                        foreach(var item in g.b.marks)
                            if(item.kind=="energy"&&Abs(item.x-x)<.5f&&Abs(item.y-y-h)<.6f){supply=true;break;}
                        if(firing)FoeOverlay("foe/lock",x+(supply?Sign(x)*.58f:0),y+h+.39f,
                            .57f,Clamp01(g.b.AimClock/.7f)*.448f);
                        Discovery(x,y+h+.70f,g.b.GuardAlertAge(m.guardIndex));
                    }
                    break;
                case "energy":Pickup("gem",x,y,Gold,.35f);break;
                case "shot":if(!MarketDart(g.b,m)){Halo(x,y,.87f,Fire);ArtAt("E02shot",x,y,h,w,t,g.b.ShotFacing);}break;
                case "pipe":Pipe(x,y,w,h,ready,col);break;
                case "bell":BellSwitch(x,y,!ready);h=1.08f;break;
                case "chime":Chime(x,y,ready?0:Max(0,1-g.Since("pull")));break;
                case "ring":Pull(x,y,string.IsNullOrEmpty(m.text));h=g.L==4?1.45f:.88f;break;
                case "bucket":Bucket(x,y,h,m.phase==1);break;
                case "branch":
                    if(ready)Halo(x,y,3.3f,A(Mint,.81f));
                    RectAt(x,y+.03f,w,h*.65f,ready?Mint:C(0x92745F));
                    Strip("fx/leaf",x,y-.42f,.74f,.74f,ready?.75f+Repeat(t,.99f):0);
                    break;
                case "pad":
                    if(ready)Halo(x,y+.1f,w*1.15f,A(Mint,.4f));
                    if(m.text=="踏钮")Strip("fx/pad"+g.L,x,y+.16f,w*1.1f,.55f,ready?.24f:0);
                    else{
                        RectAt(x,y+h*.5f,w,h,col);
                        RectAt(x,y+h-.035f,w*.94f,.048f,Cream);
                    }
                    break;
            }
            if(!string.IsNullOrEmpty(m.text))Tag(x,y+h+.31f,m.text,col);
        }
        void Arena()
        {
            var b=g.b;
            if(g.won){
                if(g.L==2)ForestArt(b);
                if(g.L==4)NeonRewards();
                if(!g.ShowingRewards)return;
                float rx=g.RewardX;
                if(g.trialTime>0&&g.showTrialTarget)ArtAt(g.L==4?"E17":"E01",g.trialX,g.trialY,.9f,0,t,g.trialFace,A(Ice,.5f),true);
                if(!g.healed){
                    Pickup("mintBig",g.HealX,g.HealY,Mint,.74f);
                    Tag(g.HealX,g.HealY+1.24f,"回复",Mint);
                }
                if(g.L<5&&!g.token){
                    Pickup("token"+g.L,g.TokenX,g.TokenY,Gold,.84f);
                    Tag(g.TokenX,g.TokenY+1.32f,g.L==3?"夜枭羽毛":"信物",Gold);
                }
                if(g.L==5){
                    StarCore(b,true);
                }else if(g.wormhole){
                    Gate(g.ExitX,0,true);
                    if(!g.Crossing)Tag(g.ExitX,2.65f,"E  进入虫洞",Ice);
                }else{
                    bool open=g.token&&!g.NeedShard;
                    Gate(rx,0,open);
                    if(!g.Crossing)Tag(rx,g.L==4?2.55f:2.65f,open?(g.L==4?"E  对话":"E  继续"):"出口",Cream);
                }
                return;
            }
            if(g.L==5&&!b.landed){NovaArena(b);return;}
            BossActor(b);
            if(g.L==4)return;
            foreach(var m in b.marks)Mark(m);
            if(g.L==5&&b.landed&&effects)NovaResidueFx(b);
            if(g.L==2&&b.visible&&b.second)WuArmor(b);
        }
        public void Labels(HudLayer layer)
        {
            foreach(var icon in discoveries)layer.ReserveAlert(Cam.WorldToViewportPoint(icon.center));
            foreach(var a in signs)layer.Label(Cam.WorldToViewportPoint(new Vector3(a.x,a.y,0)),a.text,a.color);
        }
        public void Draw(Game game,bool snap,bool effects,bool title=false)
        {
            foreach(var r in materialOverrides)r.sharedMaterial=spriteDefault;
            materialOverrides.Clear();
            ResetPipeDraw();
            if(game==null)return;
            gateFront=null;
            if(game!=g||game.sceneTime<lastTime)gateOpenedAt=-1;
            snap|=game!=g||version!=game.version||(!game.HasLesson&&game.sceneTime<lastTime);
            g=game;p=g.p;version=g.version;t=lastTime=g.sceneTime;
            this.effects=effects;accent=Themes[g.L];
            SelectInkRoute();
            if(effects&&brush.Count==0)ReadBrushes();
            used=0;signs.Clear();discoveries.Clear();
            ResetWarnings();
            Follow(snap);
            if(!title&&!g.Introducing)ImpactCamera(!snap);
            if(g.Introducing)EntranceCamera();
            // All arenas use the authored stage. Dynamic attacks and plate warnings render above it.
            bool neon=!title&&g.L==4&&g.b!=null;
            if(neon)Cam.backgroundColor=C(0x0B1024);
            else if(neonSky||fanLayer)ReleaseNeon();
            drawOrder=-100;piece=null;Stage(title,snap);
            if(!title)DrawScenery();
            if(!title&&g.Introducing){
                DrawEntrance();
                for(int i=used;i<previous;i++)pool[i].enabled=false;
                previous=used;return;
            }
            if(title||g.ending>0){
                if(!title){drawOrder=100;Finale();}
                for(int i=used;i<previous;i++)pool[i].enabled=false;
                previous=used;return;
            }
            PracticeScenery();
            drawOrder=100;
            if(g.L==3&&g.b!=null)SteamArena(g.b);
            if(!stage&&!g.IsPractice)foreach(var a in g.tiles)Platform(a);
            if(neon)for(int i=0;i<2;i++)NeonBoard(g.b,i);
            if(g.b==null)Exploration();else Arena();
            if(g.IsPractice)PracticeLandmarks();
            PeaceBehindPlayer();
            ShieldBehindPlayer();
            if(g.RidingPipe)PipeHero();
            else if(g.Crossing&&gateFront)DrawGateHero();else Player();
            if(gateFront)Paint(gateFront,gateX,gateY,GateSize,GateSize,effects?Color.white:A(Color.white,.55f));
            if(neon&&!g.won)NeonForeground(g.b);
            Sparks();
            DrawTerrainFeedback();
            DrawImpacts();
            DrawGuardFeedback();
            DrawDrop();
            DrawWarningTargets();
            if(g.b!=null)DrawFightGuide();
            DrawDiscoveries();
            for(int i=used;i<previous;i++)pool[i].enabled=false;
            previous=used;
        }
    }
}
