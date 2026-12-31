using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    // The same arc-length coordinates drive the skin, paw and tracking camera.
    sealed class Tube {
        public PipePath path;
        public MeshRenderer renderer;
        public Mesh mesh;
        public Material material;
        public float frequency;
    }
    readonly List<Tube> tubes=new List<Tube>();
    Sprite socket,flange,indicator,paw;
    Material cut,spriteDefault;
    readonly List<SpriteRenderer> diving=new List<SpriteRenderer>(6);

    void LoadFittings(){
        if(socket)return;
        var tex=Resources.Load<Texture2D>("PipeAtlas");
        Sprite Cell(int x,int y,int w,int h)=>Sprite.Create(tex,new Rect(x,128-h-y,w,h),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        socket=Cell(0,86,80,32);flange=Cell(0,52,80,32);
        indicator=Cell(88,92,32,12);paw=Cell(92,54,24,24);
        cut=new Material(Resources.Load<Shader>("PipeCut"));
    }
    void ResetPipeDraw(){
        foreach(var r in diving)r.sharedMaterial=spriteDefault;
        diving.Clear();
        foreach(var tube in tubes)tube.renderer.enabled=false;
    }
    void DisposePipes(){
        foreach(var tube in tubes){
            Destroy(tube.renderer.gameObject);Destroy(tube.mesh);Destroy(tube.material);
        }
        if(socket){Destroy(socket);Destroy(flange);Destroy(indicator);Destroy(paw);Destroy(cut);}
    }
    Tube BuildTube(PipePath path,int index){
        LoadFittings();
        Tube tube;
        if(index==tubes.Count){
            var go=new GameObject("Pipe skin "+index);
            go.transform.SetParent(transform,false);
            tube=new Tube{renderer=go.AddComponent<MeshRenderer>(),mesh=new Mesh{name="Rounded pipe"},
                material=new Material(Resources.Load<Shader>("PipeSkin")){mainTexture=socket.texture}};
            go.AddComponent<MeshFilter>().sharedMesh=tube.mesh;
            tube.renderer.sharedMaterial=tube.material;tubes.Add(tube);
        }else tube=tubes[index];
        // Whole repeats prevent a cut joint at either socket.
        tube.frequency=Max(1,RoundToInt(path.Length/2.26f))/path.Length;
        tube.path=path;
        int n=CeilToInt(path.Length*24);
        var v=new Vector3[2*n+2];
        var uv=new Vector2[v.Length];
        var normals=new Vector2[v.Length];
        var indices=new int[n*6];
        for(int i=0;i<=n;i++){
            float s=path.Length*i/n;
            path.Sample(s,out float x,out float y,out float nx,out float ny);
            var normal=new Vector2(nx,ny);
            int a=i*2;
            v[a]=new Vector2(x,y)+normal*PipePath.Radius;
            v[a+1]=new Vector2(x,y)-normal*PipePath.Radius;
            normals[a]=normal;normals[a+1]=-normal;
            uv[a]=new Vector2(s,0);uv[a+1]=new Vector2(s,1);
            if(i==n)break;
            int j=i*6;
            indices[j]=a;indices[j+1]=a+1;indices[j+2]=a+2;
            indices[j+3]=a+2;indices[j+4]=a+1;indices[j+5]=a+3;
        }
        var m=tube.mesh;
        m.Clear();m.vertices=v;m.uv=uv;m.uv2=normals;m.triangles=indices;m.RecalculateBounds();
        var bounds=m.bounds;bounds.Expand(.32f);m.bounds=bounds;
        return tube;
    }
    void Pipes(Device nearest=null){
        if(g.b!=null&&(g.room!=2||g.won))return;
        var ride=g.trip;
        for(int i=0;i<g.pipes.Count;i++){
            var path=g.pipes[i];
            var tube=i<tubes.Count&&tubes[i].path==path?tubes[i]:BuildTube(path,i);
            bool live=path.switchEnd==null||g.Powered(path.switchEnd);
            bool active=ride!=null&&ride.path==path;
            float s=active?ride.Distance:-3;
            float amount=active?SmoothStep(0,1,Min(s,path.Length-s)/.74f):0;
            tube.renderer.sortingOrder=drawOrder++;
            tube.renderer.enabled=true;
            Color tint=live?Color.white:C(0x788095);
            tube.material.SetColor("_Tint",tint);
            tube.material.SetVector("_Pulse",new Vector4(s,amount,tube.frequency,0));
            for(int end=0;end<2;end++){
                var a=end==0?path.left:path.right;
                if(!Seen(a.x,a.y))continue;
                bool mouth=active&&(a==ride.from?ride.tick<=PipeTrip.Dive+5:ride.Remaining<=PipeTrip.Emerge+5);
                float y=a.y+PipePath.Lip;
                if(live)Halo(a.x,y,1.74f,A(Mint,mouth?.54f:.16f));
                Paint(socket,a.x,y,1.46f,1.46f,tint);
                if(!mouth)PipeFront(a,path,live);
                if(g.b==null&&ride==null){
                    char letter=(char)('A'+path.pair);
                    bool near=nearest?.a==a;
                    Tag(a.x,a.y+1.16f,(near?"E  ":"")+letter+" 管"+(live?" ↔":g.L==4?" · 先取片":" · 断电"),live?Doors[path.pair]:GreyPipe);
                }
                if(!live)ArtAt("lock",a.x,a.y+.18f,.34f);
            }
            if(amount>0){
                path.Sample(s,out float x,out float y,out _,out _);
                Halo(x,y,1.64f,A(Gold,amount*.65f));
                float scale=1.52f*(.78f+.22f*amount);
                Paint(paw,x,y,scale,scale,A(Color.white,amount));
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
        if(inFront)PipeFront(n,ride.path,true);
        if(!ride.Inside){
            if(g.r.power>0)clip="super"+char.ToUpperInvariant(clip[0])+clip.Substring(1);
            int begin=used;
            DrawDressed(clip,x,y,clock,p.face,Color.white,false,height);
            if(!inFront){
                cut.SetFloat("_RimY",n.y+PipePath.Lip-.022f);
                for(int i=begin;i<used;i++){
                    var r=pool[i];
                    if(!spriteDefault)spriteDefault=r.sharedMaterial;
                    r.sharedMaterial=cut;diving.Add(r);
                }
            }
        }
        if(!inFront)PipeFront(n,ride.path,true);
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
