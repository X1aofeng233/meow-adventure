using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
// The seven workshop / city pipes were painted along their original arcs.
// Resample those arcs into a second set of UVs, never into gameplay positions.
// Moving a mouth, the travelling bulge and editor selection all keep working.
internal sealed class PipeFinish {
    const float Pixels = 720f / 10.8f;
    readonly PipePath source;
    readonly Vector2 origin, scale;
    readonly Texture2D idle, live;

    PipeFinish(string key, float x1, float y1, float x2, float y2, bool hasIdle = true) {
        source = new PipePath(new Node { x=x1, y=y1 }, new Node { x=x2, y=y2 });
        origin = new Vector2(Min(x1,x2)-.5f, Max(y1,y2)+PipePath.Lip);
        live = Resources.Load<Texture2D>("PipeSoft/"+key+"On");
        if (hasIdle) idle = Resources.Load<Texture2D>("PipeSoft/"+key+"Off");
        var image = live ? live : idle;
        if (image) scale = new Vector2(Pixels/image.width, Pixels/image.height);
    }

    // The stable entry ID distinguishes the real workshop from the lesson
    // and the satellite cabin even when all three share a letter.
    internal static PipeFinish For(PipePath path) {
        switch (path.switchEnd?.a?.id) {
            case "L3-main-v2-v20": return new PipeFinish("WorksA",31.43f,6.2f,38.5f,14.5f);
            case "L3-main-v2-v65": return new PipeFinish("WorksB",65.3f,0,70.7f,6.2f);
            case "L3-main-v2-v54": return new PipeFinish("WorksC",37.15f,0,61.23f,13,false);
            case "L4-main-v2-v32": return new PipeFinish("NeonA",41.5f,12.6f,53.4f,4.2f);
            case "L4-main-v2-v50": return new PipeFinish("NeonB",66.2f,4.2f,66.2f,12.6f);
            case "L4-main-v2-v77": return new PipeFinish("NeonC",107.3f,10.5f,112.35f,0);
            case "L4-main-v2-v92": return new PipeFinish("NeonD",146.5162f,.9f,164.3f,7.6f);
            default: return null;
        }
    }

    internal void UV(Vector2[] uv, int i, float fraction) {
        source.Sample(fraction*source.Length,out float x,out float y,out float nx,out float ny);
        var mid = new Vector2((x-origin.x)*scale.x, 1+(y-origin.y)*scale.y);
        var edge = new Vector2(nx*scale.x,ny*scale.y)*PipePath.Radius;
        uv[i]=mid+edge;
        uv[i+1]=mid-edge;
    }

    internal static void Bind(Material material, PipeFinish finish, bool powered) {
        var image = finish == null ? null : (powered ? finish.live : finish.idle);
        material.SetTexture("_PipeFinish",image);
        if (image) material.EnableKeyword("PAWS_PIPE_FINISH");
        else material.DisableKeyword("PAWS_PIPE_FINISH");
    }
}

// Keep the two vertical mouth sections separate from the buried span. They
// meet exactly at the platform planes, with a single arc-length UV throughout.
internal static class PipeSkinGeometry {
    internal static PipeFinish Build(PipePath path, Mesh buried, Mesh mouths) {
        var finish=PipeFinish.For(path);
        float lip=PipePath.Lip;
        Fill(buried,path,lip,path.Length-2*lip,1,finish);
        Fill(mouths,path,0,lip,2,finish);
        return finish;
    }
    static void Fill(Mesh mesh, PipePath path, float from, float length, int strips, PipeFinish finish) {
        int steps=Clamp(CeilToInt(length*24),1,32760/strips);
        int count=(steps+1)*2*strips;
        var vertices=new Vector3[count];
        var uv=new Vector2[count];
        var normals=new Vector2[count];
        var paint=finish==null?null:new Vector2[count];
        var indices=new int[6*steps*strips];
        for(int strip=0;strip<strips;strip++){
            float start=strip==0?from:path.Length-length;
            for(int i=0;i<=steps;i++){
                float s=start+length*((float)i/steps);
                path.Sample(s,out float x,out float y,out float nx,out float ny);
                var normal=new Vector2(nx,ny);
                int a=2*(strip*(steps+1)+i);
                vertices[a]=new Vector2(x,y)+normal*PipePath.Radius;
                vertices[a+1]=new Vector2(x,y)-normal*PipePath.Radius;
                normals[a]=normal;normals[a+1]=-normal;
                uv[a]=new Vector2(s,0);uv[a+1]=new Vector2(s,1);
                finish?.UV(paint,a,s/path.Length);
                if(i==steps)break;
                int j=6*(strip*steps+i);
                indices[j]=a;indices[j+1]=a+1;indices[j+2]=a+2;
                indices[j+3]=a+2;indices[j+4]=a+1;indices[j+5]=a+3;
            }
        }
        mesh.Clear();mesh.vertices=vertices;mesh.uv=uv;mesh.uv2=normals;mesh.triangles=indices;
        if(paint!=null)mesh.uv3=paint;
        var bounds=mesh.bounds;bounds.Expand(.32f);mesh.bounds=bounds;
    }
}

public sealed partial class WorldView {
    // The same arc-length coordinates drive the skin, paw and tracking camera.
    sealed class Tube {
        public PipePath path;
        public MeshRenderer renderer, mouths;
        public Mesh mesh, necks;
        public Material material;
        public float frequency;
        public PipeFinish finish;
        public bool? powered;
    }
    readonly List<Tube> tubes=new List<Tube>();
    Sprite socket,flange,indicator,paw;
    Material cut;
    // Only the buried run and its travelling marker sit behind level scenery.
    const int PipeBaseOrder=-1900;

    void LoadFittings(){
        if(socket)return;
        var tex=Resources.Load<Texture2D>("PipeAtlas");
        Sprite Cell(int x,int y,int w,int h)=>Sprite.Create(tex,new Rect(x,128-h-y,w,h),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        socket=Cell(0,86,80,32);flange=Cell(0,52,80,32);
        indicator=Cell(88,92,32,12);paw=Cell(92,54,24,24);
        cut=new Material(Resources.Load<Shader>("PipeCut"));
    }
    void ResetPipeDraw(){
        foreach(var tube in tubes)tube.renderer.enabled=tube.mouths.enabled=false;
    }
    void DisposePipes(){
        foreach(var tube in tubes){
            Destroy(tube.renderer.gameObject);Destroy(tube.mesh);Destroy(tube.necks);Destroy(tube.material);
        }
        if(socket){Destroy(socket);Destroy(flange);Destroy(indicator);Destroy(paw);Destroy(cut);}
    }
    Tube BuildTube(PipePath path,int index){
        Tube tube;
        if(index==tubes.Count){
            var go=new GameObject("Pipe skin "+index);
            go.transform.SetParent(transform,false);
            tube=new Tube{renderer=go.AddComponent<MeshRenderer>(),mesh=new Mesh{name="Rounded pipe"},
                material=new Material(Resources.Load<Shader>("PipeSkin")){mainTexture=socket.texture}};
            go.AddComponent<MeshFilter>().sharedMesh=tube.mesh;
            var upper=new GameObject("Pipe mouths");
            upper.transform.SetParent(go.transform,false);
            tube.necks=new Mesh{name="Pipe mouths"};
            upper.AddComponent<MeshFilter>().sharedMesh=tube.necks;
            tube.mouths=upper.AddComponent<MeshRenderer>();
            tube.renderer.sharedMaterial=tube.mouths.sharedMaterial=tube.material;
            tubes.Add(tube);
        }else tube=tubes[index];
        // Whole repeats prevent a cut joint at either socket.
        tube.frequency=Max(1,RoundToInt(path.Length/2.26f))/path.Length;
        tube.path=path;
        tube.finish=PipeSkinGeometry.Build(path,tube.mesh,tube.necks);
        tube.powered=null;
        return tube;
    }
    void Pipes(Device nearest=null){
        if(g.pipes.Count==0||g.b!=null&&(g.room!=2||g.won))return;
        LoadFittings();
        var ride=g.trip;
        for(int i=0;i<g.pipes.Count;i++){
            var path=g.pipes[i];
            var tube=i<tubes.Count&&tubes[i].path==path?tubes[i]:BuildTube(path,i);
            bool live=path.switchEnd==null||g.Powered(path.switchEnd);
            if(tube.powered!=live){
                PipeFinish.Bind(tube.material,tube.finish,live);
                tube.powered=live;
            }
            bool active=ride!=null&&ride.path==path;
            float s=active?ride.Distance:-3;
            float amount=active?SmoothStep(0,1,Min(s,path.Length-s)/.74f):0;
            tube.renderer.sortingOrder=PipeBaseOrder+4*i;
            tube.mouths.sortingOrder=drawOrder++;
            tube.renderer.enabled=tube.mouths.enabled=true;
            Color tint=live?Color.white:C(0x788095);
            tube.material.SetColor("_Tint",tint);
            tube.material.SetVector("_Pulse",new Vector4(s,amount,tube.frequency,0));
            for(int end=0;end<2;end++){
                var a=end==0?path.left:path.right;
                if(!Seen(a.x,a.y))continue;
                bool mouth=active&&(a==ride.from?ride.tick<=PipeTrip.Dive+5:ride.Remaining<=PipeTrip.Emerge+5);
                float y=a.y+PipePath.Lip;
                if(live){
                    int front=drawOrder;
                    drawOrder=tube.renderer.sortingOrder+1;
                    Halo(a.x,y,1.74f,A(Mint,mouth?.54f:.16f));
                    drawOrder=front;
                }
                Paint(socket,a.x,y,1.46f,1.46f,tint);
                PipeFront(a,path,live);
                if(g.b==null&&ride==null){
                    char letter=(char)('A'+path.pair);
                    bool near=nearest?.a==a;
                    bool lesson=path.left.id=="lesson-a1";
                    if(!lesson||g.IsPractice)
                        Tag(a.x,a.y+1.16f,(near?"E  ":"")+letter+" 管"+(live?(lesson?" →":" ↔"):g.L==4?" · 先取片":" · 断电"),live?Doors[path.pair]:GreyPipe);
                }
                if(!live)ArtAt("lock",a.x,a.y+.18f,.34f);
            }
            if(amount>0){
                int front=drawOrder;
                drawOrder=tube.renderer.sortingOrder+2;
                path.Sample(s,out float x,out float y,out _,out _);
                Halo(x,y,1.64f,A(Gold,amount*.65f));
                float scale=1.52f*(.78f+.22f*amount);
                Paint(paw,x,y,scale,scale,A(Color.white,amount));
                drawOrder=front;
            }
        }
    }
    static readonly Color GreyPipe=C(0xB2B4C6);
    void PipeFront(Node n,PipePath path,bool live){
        var y=n.y+PipePath.Lip;
        Paint(flange,n.x,y,1.46f,1.46f,live?Color.white:C(0x788095));
        Paint(indicator,n.x,y-.145f,1.46f,1.46f,live?Doors[path.pair]:GreyPipe);
    }
    void PipeHero(){
        var ride=g.trip;
        bool enter=ride.tick<=PipeTrip.Dive+5;
        bool leave=ride.Remaining<=PipeTrip.Emerge+5;
        if(!enter&&!leave)return;
        var n=enter?ride.from:ride.to;
        bool inFront=false;
        float x=n.x,y=n.y,height=.74f,clock;
        string clip;
        if(enter){
            float u=Clamp01((float)ride.tick/PipeTrip.Dive);
            float hop=Clamp01(u/.61f);
            float dive=SmoothStep(0,1,InverseLerp(.61f,1,u));
            x=SmoothStep(ride.startX,n.x,hop);
            y=Lerp(ride.startY,n.y+.83f,hop)+.44f*Sin(PI*hop)-1.07f*dive;
            inFront=u<.49f;
            clip=u<.11f?"enter":u<.49f?"jump":"enter";
            clock=u<.11f?0:u<.49f?Min(.19f,(u-.11f)*.52f):Lerp(.065f,.197f,Clamp01((u-.49f)*3.5f));
            height-=.18f*dive;
        }else{
            float u=Clamp01(1-ride.Remaining/(float)PipeTrip.Emerge);
            float pop=Clamp01(u/.40f),land=Clamp01((u-.40f)/.6f);
            y=n.y-.42f+1.35f*(1-(1-pop)*(1-pop))-.93f*land*land;
            inFront=u>.46f;
            clip=u<.62f?"exit":u<.93f?"fall":"land";
            clock=u<.62f?Min(.194f,u*.31f):u<.93f?u*.2f:0;
            height-=.18f*(1-pop);
        }
        if(!ride.Inside){
            if(g.r.power>0)clip="super"+char.ToUpperInvariant(clip[0])+clip.Substring(1);
            int begin=used;
            DrawDressed(clip,x,y,clock,p.face,Color.white,false,height);
            if(!inFront){
                // Clip the cat and its outfit at the rim as they enter or emerge.
                cut.SetFloat("_RimY",n.y+PipePath.Lip);
                for(int i=begin;i<used;i++)UseLayerMaterial(pool[i],cut);
            }
        }
    }
    // Track long routes at normal gameplay scale, easing back into Follow at the exit.
    void PipeCamera(){
        if(g.trip==null||g.b!=null){tracking=null;return;}
        var ride=g.trip;
        if(tracking!=ride){pipeOrigin=new Vector2(cx,cy);tracking=ride;}
        var path=ride.path;
        path.Sample(ride.Distance,out float x,out float y,out _,out _);
        float a=SmoothStep(0,1,InverseLerp(.06f,.45f,(float)ride.tick/ride.Duration));
        float z=SmoothStep(0,1,InverseLerp(.44f,.07f,(float)ride.Remaining/ride.Duration));
        var dest=new Vector2(Clamp(ride.to.x+look,g.left+hw-1.6f,g.right-hw+1.6f),
            Clamp(ride.to.y+1.35f,g.bottom+1.1f,g.top+1.5f));
        float trackY=Clamp(y+.46f,g.bottom+1.1f,g.top+1.5f);
        var center=Vector2.Lerp(Vector2.Lerp(pipeOrigin,new Vector2(x,trackY),a),dest,z);
        cx=center.x;cy=center.y;
    }
    Vector2 pipeOrigin;
    PipeTrip tracking;
}
}
