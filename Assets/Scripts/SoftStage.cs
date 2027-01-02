using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    // Authored lights use the same 1280 by 720 coordinate system as the
    // painted backgrounds. Sprite art remains editable in StageLayouts.
    [System.Serializable] sealed class StageLights {
        public string[] slices=null;
        public Vector3[] rails=null;
        public Vector4[] cells=null,rooms=null;
        public int columns=0,rows=0,bossColumns=0,bossRows=0;
        public float ppu=0,bossPpu=0;
    }
    [System.Serializable] sealed class HarborLamp {
        public string key=null;
        public int sx=0,sy=0,w=0,h=0,x=0,y=0,screenWidth=0,screenHeight=0;
    }
    [System.Serializable] sealed class HarborMap { public HarborLamp[] items=null; }
    StageLights stageLights;
    Material stageLight;
    string bloomKey;
    HashSet<string> paintedNames;
    StageLayout litLayout;
    bool litBoss;
    readonly List<(SpriteRenderer renderer,HarborLamp lamp)> softLamps=new List<(SpriteRenderer,HarborLamp)>();
#if UNITY_EDITOR
    internal StageLayout softPreviewLayout;
    internal bool IsSoftCutout(Sprite s)=>s&&paintedNames!=null&&paintedNames.Contains(s.texture.name);
#endif
    void ReleaseStageLights(){
        if(stageLight){
            if(Application.isPlaying)Destroy(stageLight);else DestroyImmediate(stageLight);
        }
        stageLight=null;stageLights=null;litLayout=null;
        paintedNames=null;bloomKey=null;softLamps.Clear();
    }
    void BindStageLights(bool boss,StageLayout layout){
        string folder=g.L==3?"Works/":g.L==4?"Neon/":"Orbit/";
        if(stageLights==null){
            stageLights=JsonUtility.FromJson<StageLights>(Resources.Load<TextAsset>("Scenery/"+folder+"SoftLight").text);
            paintedNames=new HashSet<string>(stageLights.slices);
            stageLight=new Material(Resources.Load<Shader>("Scenery/StageLight")){hideFlags=HideFlags.HideAndDontSave};
        }
        if(litLayout==layout&&litBoss==boss&&stageLight.GetTexture("_Relight")&&bloomKey!=null)return;
        litBoss=boss;litLayout=layout;
        string key=folder+(boss?"Boss":"Soft");
        bloomKey=key+"Bloom";
        stageLight.SetTexture("_Relight",SkyAsset(key+"Relight").texture);
        softLamps.Clear();
        if(!layout)return;
        Dictionary<string,HarborLamp> lamps=null;
        if(g.L==5&&!boss){
            lamps=new Dictionary<string,HarborLamp>();
            foreach(var lamp in JsonUtility.FromJson<HarborMap>(Resources.Load<TextAsset>("Scenery/Orbit/LampMap").text).items)
                lamps[lamp.key]=lamp;
        }
        foreach(var sr in layout.GetComponentsInChildren<SpriteRenderer>(true)){
            if(!sr.sprite||sr.sortingOrder>=0||sr.sortingOrder<=-1900)continue;
            string keyName=sr.sprite.texture.name;
            if(!paintedNames.Contains(keyName))continue;
            if(lamps!=null&&lamps.TryGetValue(sr.sprite.name,out var lamp))softLamps.Add((sr,lamp));
            // A SceneView preview draws via a command buffer, never serialize
            // a transient material into an editable scene or prefab.
            if(stage)sr.sharedMaterial=stageLight;
        }
    }
    void DrawHarborLamps(Matrix4x4 toRoom){
        foreach(var item in softLamps){
            var sr=item.renderer;
            if(!sr||!sr.enabled||!sr.gameObject.activeInHierarchy)continue;
            var lamp=item.lamp;
            var b=sr.bounds;
            var top=toRoom.MultiplyPoint3x4(new Vector3(b.min.x,b.max.y,b.center.z));
            float dx=b.size.x/lamp.screenWidth,dy=b.size.y/lamp.screenHeight;
            float u=top.x+lamp.x*dx,v=top.y-lamp.y*dy;
            if(u>cx+hw||v<cy-hh||u+lamp.w*dx<cx-hw||v-lamp.h*dy>cy+hh)continue;
            float pulse=1;
            if(effects){
                if(lamp.key=="D20_Shop")pulse+=.11f*Sin(2.1f*skyTime);
                if(lamp.key=="D30_Shop")pulse+=.047f*Sin(2.5f*skyTime)+.02f*Sin(5.9f*skyTime);
            }
            SkyCrop("Orbit/LampAtlas",lamp.sx,lamp.sy,lamp.w,lamp.h,Round(SkyX(u)),Round(SkyY(v)),
                lamp.w*dx*640/hw,lamp.h*dy*360/hh,.58f*pulse,true);
        }
    }
    void StageBloom(Vector4 at,float pixels,float weight){
        if(weight<=0)return;
        float halfX=640/pixels,halfY=360/pixels;
        SkyCrop(bloomKey,(int)at.z*1280,(int)at.w*720,1280,720,
            SkyX(at.x-halfX),SkyY(at.y+halfY),1280*halfX/hw,720*halfY/hh,weight*(201f/255f),true);
    }
    // Recreate the preview's travelling reflections without baking rain or
    // embers into stationary pictures. All these layers stay below actors.
    static readonly Vector2[] foundryFires={
        new Vector2(131,481),new Vector2(1147,481),new Vector2(542,298),new Vector2(734,298)
    };
    static readonly Vector3[] stationSigns={
        new Vector3(146,216,77),new Vector3(1135,216,77),new Vector3(640,333,47),
        new Vector3(323,603,87),new Vector3(971,603,91)
    };
    void BossHighlights(Vector4 origin,float pixels,float lit){
        float dx=640/(pixels*hw),dy=360/(pixels*hh);
        float x=SkyX(origin.x)-640*dx,y=SkyY(origin.y)-360*dy;
        if(g.L==5){
            if(g.room!=0||lit>0){
                int slot=g.room==0?4:g.room-1;
                SkyCrop("Orbit/DeckLights",0,720*slot,1280,720,x,y,1280*dx,720*dy,
                        .92f*(g.room==0?lit:1),true);
            }
            if(g.room!=0)return;
        }
        if(!effects)return;
        float time=skyTime;
        if(g.L==3){
            for(int i=0;i<foundryFires.Length;i++){
                var point=foundryFires[i];
                float intensity=.5f+.24f*Sin(2.5f*time+i)+.09f*Cos(7.5f*time-i)+.046f*Cos(12*time+i);
                SkyGlow(x+point.x*dx,y+point.y*dy,104*dx,80*dy,0xff762a,intensity*.47f);
                SkyGlow(x+point.x*dx,y+point.y*dy,68*dx,8*dy,0xffd26e,intensity*.56f);
            }
        }else if(g.L==4){
            for(int i=0;i<stationSigns.Length;i++){
                var p=stationSigns[i];
                float phase=.5f+.5f*Sin(.85f*time+1.42f*i);
                SkyGlow(x+p.x*dx,y+p.y*dy,p.z*2.4f*dx,p.z*1.3f*dy,
                    (i&1)==0?0xff69bc:0x56d3ff,.19f+.13f*phase);
                SkyGlow(x+(p.x+(phase-.5f)*1.6f*p.z)*dx,y+p.y*dy,
                    p.z*.58f*dx,5.4f*dy,0xffcfa4,.34f*Pow(Sin(phase*PI),4));
            }
        }
        var strips=stageLights.rails;
        for(int i=0;i<strips.Length;i++){
            var span=strips[i];
            float u=Repeat(time*(.062f+.021f*(i%3))+.28f*i,1);
            float center=x+dx*(span.x+span.z*u),level=y+dy*(span.y+1);
            float strength=Pow(Sin(PI*u),2)*(g.L==5?1-lit:1);
            SkyGlow(center,level,78*dx,6*dy,g.L==3?0xffd26e:0x89dbff,strength*.23f);
            SkyGlow(center,level,26*dx,2.4f*dy,0xffcfa4,strength*.27f);
        }
    }
    void StageIllumination(){
        bool boss=g.b!=null;
        var layout=stage;
        var local=Matrix4x4.identity;
#if UNITY_EDITOR
        if(skyPreview!=null&&softPreviewLayout){
            layout=softPreviewLayout;
            local=layout.rooms[g.room].worldToLocalMatrix;
        }
#endif
        if(!layout)return;
        BindStageLights(boss,layout);
        var info=stageLights;
        float pixels=boss?info.bossPpu:info.ppu;
        Vector4 a,b;
        float weight=0;
        if(boss){
            int r=g.L==5?g.room:0;
            a=b=info.rooms[r];
            if(g.L==5&&r==0&&g.won){
                b=info.rooms[5];weight=EveningEase(Sunset(g.b)/1.45f);
            }
        }else{
            // Blend in overlapping regions only. In unsampled areas the
            // full-size hand-coloured sprites remain visible without a mask.
            a=b=info.cells[0];
            float first=float.PositiveInfinity,second=first;
            foreach(var c in info.cells){
                float dx=c.x-cx,dy=c.y-cy;
                if(Abs(dx)>hw+640/pixels||Abs(dy)>hh+360/pixels)continue;
                float d=dx*dx+dy*dy;
                if(d<first){b=a;second=first;first=d;a=c;}
                else if(d<second){b=c;second=d;}
            }
            if(!float.IsInfinity(second)){
                float u=first/Max(.001f,first+second);
                float edge=Min(hw+640/pixels-Abs(b.x-cx),hh+360/pixels-Abs(b.y-cy));
                weight=u*u*(3-2*u)*SmoothStep(0,1,edge/1.5f);
            }
        }
        stageLight.SetMatrix("_ToRoom",local);
        stageLight.SetVector("_From",a);stageLight.SetVector("_To",b);
        stageLight.SetVector("_Grid",new Vector4(1f/(boss?info.bossColumns:info.columns),1f/(boss?info.bossRows:info.rows),pixels,weight));
#if UNITY_EDITOR
        if(skyPreview!=null)previewTimber?.Invoke(stageLight);
#endif
        SkyOrder(10);
        StageBloom(a,pixels,1-weight);StageBloom(b,pixels,weight);
        if(g.L==5&&!boss)DrawHarborLamps(local);
        if(boss)BossHighlights(a,pixels,weight);
        if(g.L==3&&boss&&g.b.step=="SteamPrep"){
            float frame=g.b.SteamFrame;
            float energy=SmoothStep(0,1,(frame-10)/12)*SmoothStep(0,1,(107-frame)/28);
            if(energy>0)SkyImage("Works/SteamLight",SkyX(13-640/pixels),SkyY(3.6f+360/pixels),
                1280*640/(pixels*hw),720*360/(pixels*hh),energy,0,true);
        }
    }
}
}