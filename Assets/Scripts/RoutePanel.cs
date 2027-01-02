using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using static UnityEngine.Mathf;
namespace Paws {
public sealed partial class Adventure {
    // The original screen and its controls stay available if the localized map pack is absent.
    RouteSheet routeSheet;
    void RoutePanel(){
        if(g.b==null){
            if(routeSheet==null)routeSheet=new RouteSheet();
            if(routeSheet.Paint(this)){
                if(g.L==4)Text(Tr("按 E 双向穿管 · 取片后接通 C 管","E: travel both ways · Shard unlocks C"),254,155,495,30,17,Aqua);
                return;
            }
        }
        OriginalRoutePanel();
    }
    void OnDestroy(){routeSheet?.Release();ReleasePlayHud();}

    // Gameplay is paused in route mode. Only rebuild geometry when opening or moving the lens.
    sealed class RouteSheet {
        const int X0=72,Y0=152,W=848,H=408;
        const int Hero=0,Enemy=1,Practice=2,Shop=3,Door=4,Shard=5,Portal=6,Extra=7;
        readonly Dictionary<string,Sprite> art=new Dictionary<string,Sprite>();
        readonly List<Pin> pins=new List<Pin>(128);
        readonly List<Pin> placed=new List<Pin>(128);
        readonly List<RectInt> taken=new List<RectInt>(128);
        readonly List<Vector2Int> hazards=new List<Vector2Int>();
        readonly List<RectInt> hazardLines=new List<RectInt>();
        readonly List<Vector2Int> hazardLights=new List<Vector2Int>();
        readonly Color32[] pixels=new Color32[W*H];
        Texture2D canvas;
        Sprite sheet,crop,mainOverview;
        RectInt cropRect;
        Vector2 cropCenter;
        float mainLeft,mainMid,artScale;
        int cropLevel,level,lastFrame=-100,focus=-1,version;
        float xmin,xmax,mid,floor,top,sx,zoom;
        Vector2? anchor;
        Game game;

        struct Pin {
            public string key;
            public int kind,type;
            public float x,y;
            public RectInt rect;
            public int tx,ty;
            public Sprite sprite;
            public bool detail,locked;
            public int LockSize=>locked?(detail?14:9):0;
            public bool Over(Vector2 p)=>p.x>=rect.x&&p.x<rect.xMax&&p.y>=rect.y&&p.y<rect.yMax;
        }
        struct Window {
            public float x0,y0,scale;
            public int l,r,t,b;
            public bool small;
            public int X(float x)=>R(x0+scale*x);
            public int Y(float y)=>R(y0-scale*y);
            public bool Inside(int x,int y)=>x>=l&&x<r&&y>=t&&y<b;
        }
        static int R(float f)=>FloorToInt(f+.5f);
        Sprite Get(string key){
            if(!art.TryGetValue(key,out var value)){
                value=Resources.Load<Sprite>("AdventureMap/"+key);
                art[key]=value;
                if(!value)Debug.LogWarning("Missing AdventureMap sprite: "+key);
            }
            return value;
        }
        static void DisposeTemporary(Object temporary){
            if(!temporary)return;
            if(Application.isPlaying)Object.Destroy(temporary);
            else Object.DestroyImmediate(temporary);
        }
        public void Release(){
            DisposeTemporary(sheet);
            DisposeTemporary(canvas);
            DisposeTemporary(crop);
            DisposeTemporary(mainOverview);
        }
        static void Stamp(Adventure owner,Sprite sprite,int x,int y,float alpha=1){
            if(sprite)owner.layer.Stamp(sprite,x+sprite.rect.width*.5f,y+sprite.rect.height*.5f,1,1,new Color(1,1,1,alpha));
        }
        void Add(string key,int kind,float x,float y,int type=-1,bool locked=false){
            pins.Add(new Pin{key=key,kind=kind,x=x,y=y,type=type,locked=locked});
        }
        void Collect(){
            floor=float.PositiveInfinity;top=float.NegativeInfinity;
            xmin=floor;xmax=top;
            foreach(var q in game.tiles){
                xmin=Min(xmin,q.x);xmax=Max(xmax,q.x2);
                floor=Min(floor,q.y-q.h);top=Max(top,q.y);
            }
            mid=(floor+top)*.5f;
            sx=809/(xmax-xmin);zoom=3*sx;
            // The art was baked before the left-hand approach was added.
            // Keep the original projection for its source pixel coordinates.
            mainLeft=xmin;mainMid=mid;artScale=1;
            if(game.LessonTiles.Count>0){
                var authored=game.tiles.Where(t=>!game.LessonTiles.Contains(t)).ToList();
                mainLeft=authored.Min(t=>t.x);
                mainMid=(authored.Min(t=>t.y-t.h)+authored.Max(t=>t.y))*.5f;
                artScale=sx*(xmax-mainLeft)/809;
            }
            pins.Clear();
            Add("hero",Hero,game.p.x,game.p.y);
            // Same priority and spawn order as the offline preview.
            foreach(var f in game.MapFoes.Where(v=>!v.Dead&&v.data.official)
                    .OrderBy(v=>v.data.x).ThenBy(v=>v.data.y).ThenBy(v=>v.data.id,System.StringComparer.Ordinal))
                Add("cat"+f.data.type,Enemy,f.x,f.y,f.data.type);
            foreach(var f in game.MapFoes.Where(v=>!v.Dead&&v.data.tutorial).OrderBy(v=>v.data.x))
                Add("cat5",Practice,f.x,f.y);
            foreach(var d in game.MapDevices){
                if(d.used)continue;
                if(d.key=="door")Add(game.Ready?"open":"door",Door,d.x,d.y);
                if(d.key=="shop")Add("shop",Shop,d.x,d.y);
                if(d.key=="shard"&&!game.HasMap)Add("shard",Shard,d.x,d.y,locked:!game.Powered(d));
            }
            foreach(var d in game.MapDevices){
                if(d.used||d.a.kind!="传送")continue;
                foreach(char c in d.a.name)if(c>='A'&&c<='D'||c>='1'&&c<='7'){
                    Add("p"+c,Portal,d.x,d.y,locked:!game.Powered(d));break;
                }
            }
            foreach(var d in game.MapDevices){
                if(d.used)continue;
                switch(d.key){
                    case "bell":case "rope":case "barrel":case "button":Add(d.key+level,Extra,d.x,d.y);break;
                    case "guide":case "box":case "mint":case "yarn":Add(d.key,Extra,d.x,d.y);break;
                }
            }
        }

        // Clip in screen coordinates and rasterize into one retained transparent overlay.
        void Fill(Window v,int x,int y,int w,int h,int rgb){
            int left=Max(v.l,x),right=Min(v.r,x+w),end=Min(v.b,y+h);
            if(right<=left)return;
            Color32 c=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            for(int j=Max(v.t,y);j<end;j++){
                int row=(H-1-(j-Y0))*W-X0;
                for(int i=left;i<right;i++)pixels[row+i]=c;
            }
        }
        void Terrain(Window v){
            void Box(int x,int y,int w,int h,int rgb)=>Fill(v,x,y,w,h,rgb);
            foreach(var tile in game.tiles){
                int x=v.X(tile.x),y=v.Y(tile.y),w=v.X(tile.x2)-x,h=v.Y(tile.y-tile.h)-y;
                if(x>=v.r||x+w<=v.l||y>=v.b||y+h<=v.t)continue;
                int lip=0xFFFAE1,body=0xE0D6BE,shade=0x999BB5,edge=0x61627E;
                if(tile.noDrop){lip=0xABFFF4;body=0x62EDDF;shade=0x27BFA8;edge=0x15776B;}
                else if(tile.one){lip=0xFFEEA7;body=0xFFC547;shade=0xDE8828;edge=0xB76329;}
                Box(x,y,w,h,h<3?body:shade);
                if(h>=3)Box(x,y+1,w,h<6?1:2,body);
                Box(x,y,w,1,h<3?body:lip);
                if(h>=4)Box(x,y+h-1,w,1,edge);
                if(h>10){
                    Box(x,y+1,1,h-2,body);
                    if(w>=4)Box(x+w-1,y+1,1,h-2,edge);
                    for(int k=9;w>3&&k<h-3;k+=10)Box(x+1,y+k,w-2,1,edge);
                }else if(tile.one&&h>=4)for(int k=3;k<w-4;k+=6)Box(x+k,y+1,3,1,edge);
            }
            foreach(var d in game.MapDevices){
                if(d.used||d.key!="vine")continue;
                int x=v.X(d.x),y=v.Y(d.y+d.a.h),h=v.Y(d.y)-y;
                Box(x-1,y,v.small?2:3,h,0x38CC95);Box(x-1,y,1,h,0x96FBB1);
                for(int j=y+3;j<y+h-3;j+=v.small?6:10)Box(x-2,j,4,2,0x82E192);
            }
        }
        bool Free(RectInt r){
            foreach(var a in taken)if(r.x<a.xMax+1&&r.xMax+1>a.x&&r.y<a.yMax+1&&r.yMax+1>a.y)return false;
            return true;
        }
        RectInt Avoid(Window v,int tx,int ty,int w,int h){
            RectInt Test(int dx,int dy)=>new RectInt(Clamp(tx-(w>>1)+dx,v.l,v.r-w),Clamp(ty-h-1+dy,v.t,v.b-h),w,h);
            var original=Test(0,0);
            if(Free(original))return original;
            for(int r=2;r<=90;r+=2)for(int z=0;z<=r;z+=2){
                var q=Test(-r,z);if(Free(q))return q;
                q=Test(r,z);if(Free(q))return q;
                q=Test(z,-r);if(Free(q))return q;
                q=Test(-z,-r);if(Free(q))return q;
                q=Test(-r,-z);if(Free(q))return q;
                q=Test(r,-z);if(Free(q))return q;
                q=Test(z,r);if(Free(q))return q;
                q=Test(-z,r);if(Free(q))return q;
            }
            return original;
        }
        void Project(Window v){
            Terrain(v);
            taken.Clear();hazards.Clear();
            foreach(var d in game.MapDevices){
                if(d.used||d.a.kind!="陷阱")continue;
                int x=v.X(d.x),y=v.Y(d.y);
                if(!v.Inside(x,y))continue;
                hazards.Add(new Vector2Int(x,y));
                int h=v.small?3:5;
                for(int k=0;k<2;k++){
                    int tip=x+(k==1?1:v.small?-2:-3);
                    Fill(v,tip,y-h,1,h,0xFFB575);Fill(v,tip-1,y-h+2,3,h-2,0xFF5946);
                }
            }
            foreach(var raw in pins){
                if(v.small&&raw.kind==Extra)continue;
                Pin a=raw;a.tx=v.X(a.x);a.ty=v.Y(a.y);
                if(!v.Inside(a.tx,a.ty))continue;
                a.detail=!v.small;
                a.sprite=Get(v.small?"tiny_"+a.key:a.key);
                if(!a.sprite)continue;
                // Reserve room for the game's padlock without covering the pipe letter.
                int w=R(a.sprite.rect.width),h=R(a.sprite.rect.height);
                var bounds=Avoid(v,a.tx,a.ty,Max(w,a.LockSize),h+a.LockSize);
                a.rect=new RectInt(bounds.x+(bounds.width-w)/2,bounds.y+a.LockSize,w,h);
                taken.Add(bounds);placed.Add(a);
                int x=a.rect.x+(a.rect.width>>1),y=a.rect.y+(a.rect.height>>1);
                if(Abs(x-a.tx)<=1&&Abs(a.rect.yMax-1-a.ty)<=2)continue;
                int dx=a.tx-x,dy=a.ty-1-y,n=Max(1,Max(Abs(dx),Abs(dy)));
                for(int i=0;i<=n;i++)Fill(v,R(x+dx*i/(float)n),R(y+dy*i/(float)n),1,1,0xA2BDD5);
                Fill(v,a.tx-1,a.ty-2,3,2,0xE0F2FF);
            }
            foreach(var a in hazards){
                foreach(var u in taken){
                    if(u.x>=a.x+3||u.xMax<=a.x-3||u.y>=a.y||u.yMax<=a.y-4)continue;
                    int left=Max(v.l,a.x-2),right=Min(v.r,a.x+3);
                    if(a.y>v.t)hazardLines.Add(new RectInt(left,a.y-1,right-left,1));
                    if(a.y>=v.t+2)hazardLights.Add(new Vector2Int(a.x,a.y-2));
                    break;
                }
            }
        }
        void MainOverview(Adventure owner,Sprite backdrop){
            if(game.LessonTiles.Count==0)return;
            if(!mainOverview||mainOverview.texture!=backdrop.texture){
                DisposeTemporary(mainOverview);
                mainOverview=Sprite.Create(backdrop.texture,new Rect(90,backdrop.texture.height-332,809,167),
                    Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
            }
            // Replace the fixed overview with its projection including the teaching area.
            owner.Ui("lens",67,159,857,396);
            float left=90+(mainLeft-xmin)*sx;
            float middle=262+(mid-mainMid)*sx;
            owner.layer.Stamp(mainOverview,left+404.5f*artScale,middle-13.5f*artScale,artScale,artScale,Color.white);
        }
        void Crop(float cx,float cy){
            var detail=Get("detail"+level);
            if(!detail)return;
            var tex=detail.texture;
            RectInt next;
            cropCenter=new Vector2(495,465);
            if(game.LessonTiles.Count==0){
                int px=Clamp(R(46+(cx-xmin)*zoom)-420,0,tex.width-840);
                int py=Clamp(R(390+(cy-mid)*zoom)-87,0,tex.height-174);
                next=new RectInt(px,py,840,174);
            }else{
                // Clip instead of clamping the centre, so entering the practice
                // area never drags the first main building across the gap.
                float u=46+(cx-mainLeft)*zoom/artScale,v=390+(cy-mainMid)*zoom/artScale;
                int x0=Max(46,CeilToInt(u-420/artScale)),x1=Min(tex.width,FloorToInt(u+420/artScale));
                int y0=Max(0,CeilToInt(v-87/artScale)),y1=Min(tex.height,FloorToInt(v+87/artScale));
                if(x1<=x0||y1<=y0){DisposeTemporary(crop);crop=null;return;}
                next=new RectInt(x0,y0,x1-x0,y1-y0);
                cropCenter.x+=((x0+x1)*.5f-u)*artScale;
                cropCenter.y-=((y0+y1)*.5f-v)*artScale;
            }
            if(crop&&cropLevel==level&&cropRect.Equals(next))return;
            DisposeTemporary(crop);
            crop=Sprite.Create(tex,new Rect(next.x,next.y,next.width,next.height),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
            crop.name="Route detail";cropLevel=level;cropRect=next;
        }
        void Refresh(){
            if(!canvas){
                canvas=new Texture2D(W,H,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,name="Live route"};
                sheet=Sprite.Create(canvas,new Rect(0,0,W,H),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
                sheet.name="Route terrain";
            }
            System.Array.Clear(pixels,0,pixels.Length);
            placed.Clear();hazardLines.Clear();hazardLights.Clear();
            float fw=840/zoom,fh=174/zoom;
            Vector2 center=anchor??new Vector2(game.p.x,game.p.y+fh*.18f);
            float cx=Clamp(center.x,xmin+fw/2-14/zoom,xmax-fw/2+14/zoom);
            float lo=floor+fh/2-11/zoom,hi=top-fh/2+31/zoom;
            float cy=lo>hi?(lo+hi)/2:Clamp(center.y,lo,hi);
            if(!anchor.HasValue)cy=Clamp(cy,game.p.y-44/zoom,game.p.y+78/zoom);
            Crop(cx,cy);
            var overview=new Window{x0=90-xmin*sx,y0=262+mid*sx,scale=sx,l=74,r=918,t=165,b=332,small=true};
            Project(overview);
            Project(new Window{x0=495-zoom*cx,y0=465+zoom*cy,scale=zoom,l=75,r=915,t=378,b=552});
            int x=overview.X(cx)-140,y=overview.Y(cy)-29;
            void Box(int a,int b,int w,int h,int c)=>Fill(overview,a,b,w,h,c);
            Box(x+3,y,274,1,0x4E9BA0);Box(x+3,y+57,274,1,0x4E9BA0);
            Box(x,y+3,1,52,0x4E9BA0);Box(x+279,y+3,1,52,0x4E9BA0);
            for(int i=0;i<2;i++)for(int j=0;j<2;j++){
                Box(x+i*270,y+j*56,10,2,0x88FFEB);Box(x+i*278,y+j*49,2,9,0x88FFEB);
            }
            canvas.SetPixels32(pixels);canvas.Apply(false,false);
        }
        static void Highlight(Adventure owner,RectInt r,int pad,int color=0xFFDB85){
            for(int i=0;i<2;i++)for(int j=0;j<2;j++){
                int x=i==0?r.x-pad:r.xMax+pad-2,y=j==0?r.y-pad:r.yMax+pad-2;
                int u=x-4*i,k=y-4*j;
                owner.RectFill(u-1,y-1,8,4,0x080E24);owner.RectFill(x-1,k-1,4,8,0x080E24);
                owner.RectFill(u,y,6,2,color);owner.RectFill(x,k,2,6,color);
            }
        }
        void Click(Vector2 p){
            if(p.x>=783&&p.x<=911&&p.y>=339&&p.y<=371){
                if(anchor.HasValue){anchor=null;Refresh();}
            }else if(p.x>=74&&p.x<=918&&p.y>188&&p.y<=332){
                anchor=new Vector2(xmin+(p.x-90)/sx,mid+(262-p.y)/sx);
                foreach(var v in placed)if(!v.detail&&v.Over(p)){anchor=new Vector2(v.x,v.y);break;}
                Refresh();
            }else{
                int row=FloorToInt((p.y-212)/59);
                if(p.x>=963&&p.x<=1208&&row>=0&&row<5&&p.y-212-row*59<=53)focus=focus==row?-1:row;
                else if(!placed.Any(v=>v.Over(p)))focus=-1;
            }
        }

        float sceneTime;
        int kills;
        bool hasMap;
        public bool Paint(Adventure owner){
            Game g=owner.g;
            string prefix=owner.english?"en_":"";
            var backdrop=UiArt.Get(prefix+"base"+g.L);
            if(!backdrop||!Get("detail"+g.L))return false;
            int frame=Time.frameCount;
            bool reset=game!=g||level!=g.L||frame>lastFrame+1;
            if(reset||g.version!=version||sceneTime!=g.sceneTime||g.kills!=kills||g.HasMap!=hasMap){
                if(reset){focus=-1;anchor=null;}
                game=g;level=g.L;version=g.version;sceneTime=g.sceneTime;kills=g.kills;hasMap=g.HasMap;
                Collect();Refresh();
            }
            var mouse=owner.lastPoint;
            if(lastFrame!=frame&&Application.isFocused&&Input.GetMouseButtonDown(0))Click(mouse);
            lastFrame=frame;
            owner.Hit("closeMap",1164,79,55,51,KeyCode.Escape);
            owner.Hit("routeFollow",783,339,128,32,KeyCode.None);
            owner.Hit("routeLens",74,188,844,144,KeyCode.None);
            for(int i=0;i<5;i++)owner.Hit("routeRow"+i,963,212+i*59,245,53,KeyCode.None);

            owner.Veil(.76f);
            owner.Frame(null,24,53,1232,604);
            owner.Rule(57,134,1166);
            owner.Ui("slot_blue",57,149,877,416);
            owner.Ui("slot_blue",949,149,274,416);
            owner.Ui("lens",67,159,857,396);
            owner.Rule(970,205,233);owner.Rule(970,508,233);
            for(int i=0;i<5;i++){
                int y=212+59*i;
                bool active=focus==i||owner.hoverId=="routeRow"+i;
                owner.Ui(active?"slot_gold":"slot_blue",963,y,245,53);
                if(active)owner.MoonHalo(1023,y+25,59,27,0xffe5ab,.09f);
            }
            // Localized title, enemy portraits and legend have transparent backgrounds.
            Stamp(owner,backdrop,0,0);
            string state=owner.State("closeMap");
            owner.Ui("tool_"+state,1166,80,52,50);
            owner.Ui("mini_close",1175,state=="down"?88:85,34,34);
            MainOverview(owner,backdrop);
            owner.MoonHalo(500,296,430,69,0x65b3d3,.07f);
            owner.MoonHalo(494,435,408,84,0x7462a7,.10f);
            if(crop)owner.layer.Stamp(crop,cropCenter.x,cropCenter.y,artScale,artScale,Color.white);
            Stamp(owner,sheet,X0,Y0);
            string pair=null;
            foreach(var a in placed)if(a.kind==Portal&&a.Over(mouse)){pair=a.key;break;}
            foreach(var a in placed){
                bool chosen=a.kind==Enemy&&a.type==focus;
                if(a.kind==Hero)owner.MoonHalo(a.rect.center.x,a.rect.center.y,a.rect.width*1.5f,a.rect.height*1.1f,0x89ffed,.4f);
                Stamp(owner,a.sprite,a.rect.x,a.rect.y,focus>=0&&a.kind==Enemy&&!chosen?.43f:1);
                if(a.locked)owner.Picture("lock",a.rect.x+(a.rect.width-a.LockSize)/2,a.rect.y-a.LockSize,a.LockSize,a.LockSize);
                if(chosen)Highlight(owner,a.rect,a.rect.width<=12?1:3);
                if(a.kind==Portal&&pair==a.key)Highlight(owner,a.rect,3,0x95FFED);
            }
            foreach(var line in hazardLines)owner.RectFill(line.x,line.y,line.width,1,0xFF5946);
            foreach(var tip in hazardLights)owner.RectFill(tip.x,tip.y,1,1,0xFFB575);
            int ruler=R(sx*10);
            owner.RectFill(73,334,845,1,0x64533C);owner.RectFill(73,335,845,1,0x09142C);
            owner.RectFill(858-ruler,176,ruler,1,0xA7BDDA);
            owner.RectFill(858-ruler,172,1,5,0xA7BDDA);owner.RectFill(858,172,1,5,0xA7BDDA);
            void Icon(string key,int x,int y)=>Stamp(owner,Get(prefix+key),x,y);
            Icon("total"+g.RemainingTotal,1105,160);
            for(int i=0;i<5;i++)Icon("rem"+g.Remaining(i),1115,213+59*i);
            Icon(g.HasMap?"shardYes":"shardNo",1101,514);
            Icon(g.Ready?"unlocked":"locked",949,583);
            Icon(g.RemainingTotal>0?"heading":"quotaTitle",972,159);
            Icon("fullName",81,158);Icon("zoomName",81,339);Icon("unitLabel",864,159);
            Icon(anchor.HasValue?"resumeFollow":"autoFollow",769,339);
            if(focus>=0)Highlight(owner,new RectInt(968,217+59*focus,235,42),4);
            return true;
        }
    }

    void OriginalRoutePanel(){
        Veil(.76f); Frame(Tr("冒险地图","Route map"),41,72,1198,574);
        Text("0"+g.L+"     "+Tr(g.map.name,HudAreas[g.L]),93,103,480,55,27,Gold,0,true);
        Tool("closeMap","mini_close",1149,103,KeyCode.Escape);
        Text(Tr("M 或 Esc 返回","M or Esc to resume"),804,105,324,46,20,Grey,1);
        Rule(80,166,1122);
        float scale=Min(1067/(g.right-g.left),279/Max(5,g.top-g.bottom));
        float X(float x)=>640+(x-(g.left+g.right)*.5f)*scale;
        float Y(float y)=>348-((y-(g.top+g.bottom)*.5f)*Min(27,Max(scale,Min(22,280/Max(5,g.top-g.bottom)))));
        foreach(var a in g.tiles){
            float height=a.h<=.5f?3:Max(3,Y(a.y-a.h)-Y(a.y));
            RectFill(X(a.x),Y(a.y),Max(1,(a.x2-a.x)*scale),height,a.noDrop?Aqua:a.one?Gold:Paper);
        }
        foreach(var d in g.MapDevices){
            if(d.used)continue;
            float x=X(d.x),y=Y(d.y);
            if(d.Period>0){RectFill(x-4,y-3,8,3,Red);continue;}
            if(d.key=="vine"){RectFill(x-1,Y(d.y+d.a.h),2,y-Y(d.y+d.a.h),Aqua);continue;}
            if(d.key=="shop"||d.key=="shard"||d.key=="door"||d.key=="bell"||d.key=="rope"||d.key=="mint")
                Picture(d.key=="bell"?"call"+g.L:d.key=="rope"?"release"+g.L:d.key,x-12,y-26,24,24);
            if(d.key=="shard"&&!g.Powered(d))Picture("lock",x-8,y-19,16,16);
            if(d.key=="pipe"||d.key=="portal"){
                string s=d.a.name;bool gate=d.key=="portal";
                string label=gate?s.Substring(2):s.StartsWith("管")?s.Substring(2):s.Substring(0,1);
                bool locked=!gate&&!g.Powered(d);
                RectFill(x-9,y-20,18,19,locked?0x785340:gate?0x7247CB:0x217675);
                Text(label,x-9,y-21,18,20,14,Paper,-1,true);
                if(locked)Picture("lock",x-7,y-35,14,14);
            }
        }
        foreach(var f in g.MapFoes)if(!f.Dead&&f.data.official)RectFill(X(f.x)-3,Y(f.y)-9,6,7,Red);
        float px=X(g.p.x),py=Y(g.p.y);
        Panel(px-16,py-46,32,32,Night,Aqua);Wardrobe.Preview(layer,g.r,px-13,py-44,26,28);
        RectFill(px-2,py-14,4,13,Aqua);
        Text(g.L==5&&g.b==null?Tr("红点  存活敌人      数字  配对门      黄台  可下穿","Red   Enemies     Numbers   Portals     Gold   Drop through"):
            Tr("红点  存活敌人      数字  配对门      字母  管道      黄台  可下穿","Red   Enemies     Numbers   Portals     Letters   Pipes     Gold   Drop through"),90,505,1100,36,17,Grey,-1);
        Rule(80,551,1122);
        string[] hint={"","从街尾高墙跳上条纹棚，向右登顶取片。过广场前从低棚二段跳，接 Shift 翻滚。","从箱子左侧按 K，避开黄台尖刺。松开方向键按 W 抓藤，在藤 2 左侧取片。","拉 1、4 号铃接通 A、B 管。也可从左侧跳入井内，右上取片。C 管连接西廊和仓顶。","齿轮右侧有薄荷。按 E 双向穿管。双塔右端下穿取片后，C 管两端开放。","按 E 穿同号门。先放 3 号桶削弱精英，经 TP6 登岛，再从 TP7 去终点。"};
        string[] guide={"","Climb the awnings to the roof. Double jump and roll from the low awning before the plaza.",
            "Push from the left with K. Watch for spikes on gold platforms. The shard is left of vine 2.",
            "Bells 1 and 4 power pipes A and B. Or jump in from the left for the upper-right shard. C links the west hall to the roof.",
            "E: travel both ways. Drop right of the towers for the shard to unlock C. Catnip is past the gear.",
            "Drop bucket 3 before taking TP6 to face the elite. Use TP7 to cross the last wall."};
        Text(Tr(hint[g.L],guide[g.L]),78,561,1120,56,20,Aqua,-1);
    }
}
}
