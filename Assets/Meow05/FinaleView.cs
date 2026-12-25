using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Meow05
{
    public sealed partial class StarFinale
    {
        static readonly Color Ice=new Color(.26f,.98f,1), Honey=new Color(1,.75f,.27f),
            Rose=new Color(1,.32f,.5f), White=Color.white, Ink=new Color(.035f,.06f,.14f,.94f);
        readonly Dictionary<string,Sprite> shapes=new Dictionary<string,Sprite>();
        readonly Dictionary<string,Sprite[]> clips=new Dictionary<string,Sprite[]>();
        readonly Dictionary<string,AudioClip> sounds=new Dictionary<string,AudioClip>();
        readonly List<SpriteRenderer> fx=new List<SpriteRenderer>();
        Transform pool;
        AudioSource audioOut;
        Font font;
        int count;
        BoxCollider2D[] edges=new BoxCollider2D[2];
        SpriteRenderer ImageAt(Transform parent,string id,float x,float y,float width,float height,int order,Color color)
        {
            var r=new GameObject(id).AddComponent<SpriteRenderer>();
            r.transform.SetParent(parent,false);
            Set(r,shapes[id],x,y,width,height,order,color);
            return r;
        }
        void Set(SpriteRenderer r,Sprite s,float x,float y,float w,float h,int order,Color color,bool flip=false,float angle=0)
        {
            r.sprite=s;r.sortingOrder=order;r.color=color;r.flipX=flip;r.enabled=true;
            r.transform.localPosition=new Vector3(x,y,0);
            r.transform.localRotation=Quaternion.Euler(0,0,angle);
            r.transform.localScale=new Vector3(w/s.bounds.size.x,h/s.bounds.size.y,1);
        }
        void Draw(string key,float x,float y,float w,float h,int order,Color tint,float progress=0,bool flip=false,float angle=0)
        {
            if(w<=0||h<=0)return;
            if(count==fx.Count)fx.Add(ImageAt(transform,"bar",0,0,1,1,0,White));
            Sprite s;
            if(clips.TryGetValue(key,out var seq))s=seq[Mathf.Clamp((int)(progress*seq.Length),0,seq.Length-1)];
            else s=shapes[key];
            Set(fx[count++],s,Centre+x,y,w,h,order,tint,flip,angle);
        }
        void Bar(float x,float y,float w,float h,Color c,int layer=4)=>Draw("bar",x,y,w,h,layer,c);
        void Ray(Vector2 a,Vector2 b,float width,Color c){
            Vector2 mid=(a+b)*.5f,d=b-a;
            Draw("bar",mid.x,mid.y,d.magnitude,width,5,c,0,false,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
        }
        void Halo(float x,float y,float radius,Color color,int sides=32)
        {
            var prev=new Vector2(x,y+radius);
            for(int i=1;i<=sides;i++){
                float a=i*2*Mathf.PI/sides;
                var next=new Vector2(x+radius*Mathf.Sin(a),y+radius*Mathf.Cos(a));
                Ray(prev,next,.044f,color);prev=next;
            }
        }
        BoxCollider2D Box(Transform parent,string label,float x,float y,float w,float h)
        {
            var c=new GameObject(label).AddComponent<BoxCollider2D>();
            c.transform.SetParent(parent,false);c.transform.localPosition=new Vector3(x,y,0);
            c.gameObject.layer=6;c.size=new Vector2(w,h);return c;
        }
        SignalTarget Target(string label,float w,float h,bool latch)
        {
            var col=Box(transform,label,0,0,w,h);col.gameObject.layer=7;col.isTrigger=true;
            var m=col.gameObject.AddComponent<SignalTarget>();m.fight=this;m.isClasp=latch;
            return m;
        }
        static readonly Color[] Tones={Ice,Honey,new Color(.41f,1,.64f),new Color(.85f,.59f,1)};
        Transform platforms;
        void SetPlatforms(bool visible){
            platforms.gameObject.SetActive(visible);
            for(int i=0;i<2;i++)edges[i].transform.localPosition=new Vector3((2*i-1)*(visible?9.5f:8.5f),5,0);
        }
        void Ledge(Transform root,Vector2 p,Color hue){
            var c=Box(root,"单向平台",p.x,p.y-.14f,3.16f,.28f);
            var e=c.gameObject.AddComponent<PlatformEffector2D>();
            e.useOneWay=true;e.useColliderMask=false;e.surfaceArc=175;c.usedByEffector=true;
            ImageAt(root,"deck",p.x,p.y-.16f,3.16f,.32f,1,White);
            ImageAt(root,"base",p.x,p.y-.38f,1.68f,.42f,0,hue);
            ImageAt(root,"bar",p.x,p.y,3.16f,.06f,2,hue);
        }
        void Chamber(int room)
        {
            Transform root=new GameObject(room==0?"主厅":GateNames[room-1]+"舱").transform;
            root.SetParent(transform,false);root.position=Vector3.right*(Hall+Offset*room);
            Color hue=room==0?new Color(.61f,.7f,1):Tones[room-1];
            Box(root,"Floor",0,-.5f,18,1);
            for(int i=-1;i<=1;i+=2){
                var wall=Box(root,"Boundary",i*9.5f,5,1,12);
                if(room==0)edges[(i+1)/2]=wall;
                ImageAt(root,"pillar",i*9,3.65f,1,7.7f,-4,White);
                ImageAt(root,"base",i*9,7.25f,1.68f,.72f,-3,hue);
                ImageAt(root,"gem",i*9,-.5f,1.64f,3.6f,-2,hue);
                ImageAt(root,"rail",i*6,.43f,5.5f,.92f,-6,new Color(.7f,.76f,1,.86f));
                ImageAt(root,"dock",i*8.2f,1,9,10.6f,-32,new Color(.45f,.55f,.83f,.83f));
            }
            for(int j=-2;j<=2;j++){
                ImageAt(root,"floorTop",j*3.6f,-1,3.62f,1.8f,-2,White);
                ImageAt(root,"tile",j*3.6f,-2.82f,3.62f,1.86f,-3,new Color(.74f,.76f,1));
                ImageAt(root,"deck",j*3.6f,-.2f,3.62f,.4f,0,White);
                ImageAt(root,"beam",j*3.6f,-1.6f,3.62f,.25f,0,hue);
                ImageAt(root,"arch",j*3.6f,-3.67f,3.64f,3.62f,1,new Color(.6f,.65f,.95f));
                ImageAt(root,"glass",j*3.6f,-2.82f,1.42f,1.42f,-1,hue);
            }
            ImageAt(root,"bar",0,.005f,18,.045f,1,hue);
            ImageAt(root,"arch",0,3.32f,10.2f,6.8f,-20,new Color(.54f,.63f,.89f));
            if(room==0){
                platforms=new GameObject("四角星门").transform;platforms.SetParent(root,false);
                for(int i=0;i<GateCount;i++)Ledge(platforms,Gates[i],Tones[i]);
                for(int i=-1;i<=1;i+=2)Ledge(platforms,new Vector2(i*3.45f,4.16f),hue);
            }else if(room>=3){
                for(int i=0;i<room-1;i++)Ledge(root,Relay(room,i),hue);
            }else if(room==2){
                Box(root,"Pipe partition",3.7f,3.45f,.68f,7.2f);
                ImageAt(root,"base",3.7f,6.9f,1.38f,.53f,2,Honey);
                ImageAt(root,"pillar",3.7f,3.45f,.74f,7.2f,1,Honey);
                ImageAt(root,"bar",3.7f,3.45f,.05f,7.1f,2,Honey);
            }
        }
        void Build()
        {
            foreach(var s in Resources.LoadAll<Sprite>("B05"))shapes[s.name]=s;
            shapes["bar"]=route.guns.sight.sprite;
            foreach(var group in shapes.Values.Where(s=>s.name.Contains("_")).GroupBy(s=>s.name.Split('_')[0]))
                clips[group.Key]=group.OrderBy(s=>s.name).ToArray();
            foreach(var a in Resources.LoadAll<AudioClip>("B05"))sounds[a.name]=a;
            audioOut=gameObject.AddComponent<AudioSource>();audioOut.playOnAwake=false;audioOut.volume=.42f;
            font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},26);
            pool=new GameObject("待机").transform;pool.SetParent(transform,false);pool.gameObject.SetActive(false);
            for(int r=0;r<=GateCount;r++)Chamber(r);
            boss=Target("外星小猫 · 破绽",1.4f,1.32f,false);
            clasp=Target("供能锁扣",.82f,1.13f,true);
        }
        void Sound(string key){audioOut.PlayOneShot(sounds[key]);}
        float LatchX=>Room==1?3.4f:Room==2?7.15f:Room==3?6.4f:-6.4f;
        float Loop=>Mathf.Repeat(elapsed,1);
        void Gate(int i)
        {
            var p=Gates[i];float x=p.x,y=p.y+1;
            bool live=i==Locks&&Accepting,cleared=i<Locks;
            Color c=Tones[i];
            Draw("frame",x,y,2.14f,2.14f,-1,live?White:Color.Lerp(c,Ink,.55f));
            if(live){
                Draw(i%2==0?"cyan":"gold",x,y,2,2,0,i<2?White:c,Loop);
                Halo(x,y,1.04f+Loop*.37f,new Color(c.r,c.g,c.b,1-Loop));
                Halo(x,y,.94f,c,i==0?4:i==1?28:i==2?6:8);
                Bar(x,p.y+.035f,2.55f,.07f,c);
            }else if(cleared){
                Ray(new Vector2(x-.37f,y),new Vector2(x-.1f,y-.24f),.092f,c);
                Ray(new Vector2(x-.1f,y-.24f),new Vector2(x+.39f,y+.29f),.092f,c);
            }else{
                Draw("clasp",x,y,1.48f,1.48f,0,i==Locks?c:Color.gray);
            }
        }
        void DisplayRoom()
        {
            if(Room==0){
                bool closed=Locks==GateCount;
                if(closed){
                    for(int d=-1;d<=1;d+=2)Draw("pillar",d*8.45f,3.67f,1,7.5f,1,White);
                }else for(int i=0;i<GateCount;i++)Gate(i);
                float cy=closed?1.45f:4.85f;
                Draw("coreFrame",0,cy,2.2f,2.91f,-8,White);
                Draw("core",0,cy,.96f,1.02f,-7,White,Loop);
                if(!closed)for(int i=0;i<GateCount;i++){
                    float x=(i-1.5f)*.62f;
                    Halo(x,cy+1.76f,.2f,i<=Locks?Tones[i]:Color.gray,4);
                    if(i<Locks)Bar(x,cy+1.76f,.14f,.14f,Tones[i]);
                }
                return;
            }
            if(Room>=3){
                for(int i=0;i<RelayCount;i++){
                    var p=Relay(Room,i);
                    Draw(i<Relays?"pressed":"button",p.x,p.y+.18f,1.55f,.45f,3,i<=Relays?White:Color.gray);
                    if(i==Relays)Halo(p.x,p.y+.69f,.55f+.12f*Loop,Tones[Room-1],6);
                }
            }else DisplayBell();
            Draw("base",LatchX,.29f,1.48f,.72f,1,White);
            Draw("clasp",LatchX,.92f,2.16f,2.16f,3,Open?White:Color.gray,Open?Loop:0);
            if(Open)Halo(LatchX,.92f,.69f+.08f*Loop,Honey);
        }
        void DisplayBell(){
            Draw("bell",-3.9f,1.04f,1.08f,1.12f,-1,lure>0?Honey:White,0,false,lure>0?Mathf.Sin(elapsed*19)*18:0);
            if(lure>0)Halo(-3.9f,.75f,.6f+Loop,new Color(1,.86f,.34f,1-Loop));
            if(Room==1){
                Draw(Open?"pressed":"button",0,.18f,1.55f,.45f,1,White);
                if(Open)Draw("paw",0,1.85f,1.16f,1.16f,5,White,Loop);
            }else{
                Draw("lever",-2.05f,.38f,.78f,.82f,1,White);
                bool down=drop>0;
                if(!Open&&reload==0){
                    float y=4.5f-3.9f*Mathf.Pow(Mathf.Clamp01(1-drop/.35f),2);
                    if(!down)y=4.5f;
                    Draw("base",0,7.12f,1.28f,.53f,1,Honey);
                    Draw("wire",0,(y+7)/2,.23f,7-y,1,White);
                    Draw("barrel",0,y,1.45f,1.63f,6,White);
                    Bar(0,.05f,2.32f,.1f,down?Rose:Honey);
                }
                foreach(float x in pipeEnds)Draw("tube",x,.52f,1.13f,1.08f,1,Open?White:Color.gray);
                Bar(3.7f,-.93f,2.96f,.12f,Open?Honey:Color.gray);
            }
        }
        static readonly float[] pipeEnds={2.25f,5.15f};
        void Circle(float x,float age)
        {
            if(age<0||age>1.05f)return;
            if(age<.85f){
                Halo(x,.06f,1.1f,Rose);Halo(x,.06f,1.1f*(1-age/.85f),Honey);
            }else{
                for(int j=0;j<=5;j++)Halo(x,.06f,1.1f-.18f*j,j==0?White:Rose);
            }
        }
        void DisplayAction()
        {
            float q=duration>0?Mathf.Clamp01(t/duration):0;
            if(transit>0)Halo(X,Foot+.67f,.36f+transit*4,Ice);
            if(Phase==Step.Fault)Draw("shock",X,.65f,3,3,13,White,q);
            if(Room!=0)return;
            if(Locks<GateCount||Phase==Step.Return){
                bool shield=Phase==Step.Shield;
                Draw(shield?"hover":"wave",0,1.39f+.08f*Mathf.Sin(elapsed*3),4.35f,3.14f,7,flash>0?Rose:White,Loop);
                if(shield){
                    var c=Tones[Locks];Halo(0,1.28f,1.45f+.035f*Mathf.Sin(elapsed*5),c,24);
                    for(int i=0;i<Required;i++)Bar((i-(Required-1)*.5f)*.35f,2.97f,.29f,.1f,i<Charge?c:Color.gray,8);
                }
                return;
            }
            if(Phase==Step.Land){Draw("land",4.06f,1.47f+3.8f*(1-Mathf.SmoothStep(0,1,q*1.32f)),5.23f,3.46f,6,White,q);return;}
            string anim="idle";float f=Loop;
            if(Phase==Step.Line){
                anim="line";f=q;
            }else if(Phase==Step.Stars){
                anim="stars";f=q;Circle(star1,t);if(secondMarked)Circle(star2,t-.65f);
            }else if(Phase==Step.Rush){
                anim="rush";f=q;
                float end=DashEnd;
                Color c=t<.45f?Honey:Rose;
                if(t<1.49f)Ray(new Vector2(origin,.48f),new Vector2(end,.48f),.064f,c);
                if(t<1.49f)for(int j=-1;j<=1;j+=2)Ray(new Vector2(end,.48f),new Vector2(end-face*.56f,.48f+j*.33f),.1f,c);
                if(t<.95f&&Mathf.Repeat(t,.475f)<.24f)Halo(enemyX-face*.64f,.78f,.33f,Honey,4);
            }else if(Phase==Step.Opening){
                anim=last==Step.Line?"low":last==Step.Stars?"pant":"skid";f=q;
                Draw("paw",enemyX,1.98f,1.13f,1.13f,8,White,Loop);
                Bar(enemyX,1.57f,1.45f*(1-q),.061f,Ice);
            }else if(Phase==Step.Bow){anim="bow";f=q;}
            else if((int)Phase>=(int)Step.Reward){
                anim="peace";f=Phase==Step.Reward?0:Phase==Step.End?1:q;
                if(!healed)Draw("mint",-2.65f,.56f,1.12f,1.12f,3,White);
                if(!Token)Draw("token",2.65f,.79f+.11f*Mathf.Sin(elapsed*5),1.6f,1.6f,5,White,Loop);
                if((int)Phase>=(int)Step.Share){
                    Draw("purr",-.84f,.59f,1.79f,1.34f,8,White,Phase==Step.End?1:q);
                    Draw("rays",0,2.72f,16,5.25f,4,White,Phase==Step.End?.72f:q);
                }
            }
            Draw(anim,enemyX,1.01f,2.94f,2.35f,7,flash>0?Rose:White,f,face>0&&(int)Phase<(int)Step.Bow);
        }
        void LateUpdate()
        {
            var cam=route.cam;
            bool high=Room==0&&Locks<GateCount||Room>=3;
            cam.orthographicSize=Mathf.Max(high?6.6f:5.7f,9.65f/cam.aspect);
            cam.transform.position=new Vector3(Centre,high?4.04f:2.45f,-10);
            count=0;DisplayRoom();DisplayAction();Patterns(true);
            for(int i=count;i<fx.Count;i++)fx[i].enabled=false;
        }
    }
}
