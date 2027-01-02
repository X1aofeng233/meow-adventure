using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    // Scenery runs in the same sprite pool as the stage, with one viewport
    // projection and one time base for both halves of an exploration map.
    readonly Dictionary<string,Sprite> skyPlates=new Dictionary<string,Sprite>();
    readonly Dictionary<(Sprite,int,int,int,int),Sprite> skyCrops=new Dictionary<(Sprite,int,int,int,int),Sprite>();
    int skyLevel;
    float skyTime;
    Material skyScreen;
    Sprite skyLight;
    float SkyX(float x)=>640+(x-cx)*640/hw;
    float SkyY(float y)=>360-(y-cy)*360/hh;
    void SkyOrder(int order)=>drawOrder=order;
#if UNITY_EDITOR
    // An inactive WorldView in a preview scene can sample these same plates
    // without running Awake, following the player or preparing the real stage.
    internal delegate void SkyPreviewDraw(Sprite sprite,Vector2 center,Vector2 size,Color tint,float angle,bool screen);
    SkyPreviewDraw skyPreview;
    // Sample the shipping camera itself. A disabled camera on this inactive
    // scratch object never renders or changes the SceneView's zoom.
    internal Rect PreviewCameraFrame(Game snapshot,int room,Vector2? pan){
        if(!Cam){
            Cam=gameObject.AddComponent<Camera>();
            Cam.enabled=false;
            Cam.orthographic=true;
            Cam.aspect=1280f/720f;
        }
        g=snapshot;p=g.p;
        float left=g.left,right=g.right,bottom=g.bottom;
        try{
            // The editor lays all four side cabins out around the main one.
            // Their runtime limits are in each cabin's local coordinates.
            if(g.b!=null && room!=g.room){
                float lo=float.PositiveInfinity,hi=float.NegativeInfinity,floor=float.PositiveInfinity;
                foreach(var tile in g.map.tiles)if(tile.room==room){
                    lo=Min(lo,tile.x);hi=Max(hi,tile.x2);floor=Min(floor,tile.y);
                }
                if(lo<hi){g.left=lo;g.right=hi;g.bottom=floor;}
            }
            Follow(true);
            if(pan.HasValue && g.b==null){
                cx=SceneryX(pan.Value.x);
                cy=Clamp(pan.Value.y,g.bottom+1.1f,g.top+1.5f);
            }
            return new Rect(cx-hw,cy-hh,2*hw,2*hh);
        }finally{
            g.left=left;g.right=right;g.bottom=bottom;
        }
    }
    internal void PreviewSky(Game snapshot,int room,Vector2 center,Vector2 half,float seconds,SkyPreviewDraw submit){
        if(!white){
            var tex=Texture2D.whiteTexture;
            white=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,tex.width,0,SpriteMeshType.FullRect);
            white.hideFlags=HideFlags.HideAndDontSave;
        }
        if(skyLevel!=snapshot.L)ClearPreviewPlates();
        skyLevel=snapshot.L;
        g=snapshot;p=g.p;effects=true;
        cx=center.x;cy=center.y;hw=half.x;hh=half.y;
        int savedRoom=g.room;
        int savedBattleRoom=g.b?.room??0;
        float savedTime=g.sceneTime;
        try{
            g.room=room;g.sceneTime=seconds;
            if(g.b!=null)g.b.room=room;
            skyPreview=submit;
            DrawScenery();
        }finally{
            skyPreview=null;
            g.room=savedRoom;g.sceneTime=savedTime;
            if(g.b!=null)g.b.room=savedBattleRoom;
        }
    }
    // Reuse the exact lesson layout, cut-outs and actor poses. Only the editor's
    // inactive sampler uses this sink. It never instantiates a stage or camera.
    internal delegate void LessonPreviewDraw(Sprite s,float x,float y,float sx,float sy,Color tint,bool flip,float angle);
    LessonPreviewDraw lessonPreview;
    internal void PreviewLesson(Game lesson,float seconds,LessonPreviewDraw submit,bool showHero,bool showGuide,Rect visible){
        if(lesson==null||lesson!=g||!lesson.IsPractice||!white)return;
        // Cull terrain and actors to the workspace, not the smaller play frame.
        cx=visible.center.x;cy=visible.center.y;hw=visible.width*.5f;hh=visible.height*.5f;
        if(!glow)CreateGlow();
        t=seconds;
        lessonPreview=submit;
        try{
            // 01A already contains the entire starting route. Only its guide
            // needs the updated position when the start is moved.
            if(lesson.L!=1)PracticeScenery();
            foreach(var d in lesson.devices){
                if(d.key=="guide"?showGuide:lesson.L!=1)DeviceView(d,false);
            }
            if(lesson.L==1)return;
            foreach(var f in lesson.foes)Enemy(f);
            PracticeLandmarks();
            if(showHero)ArtAt("idle",p.x,p.y,.74f,0,t,1,null,true);
        }finally{
            signs.Clear();discoveries.Clear();
            lessonPreview=null;
        }
    }
    void ClearPreviewPlates(){
        ReleaseStageLights();
        ReleaseLandscapes();
        // Only the generated sprites belong to this preview. Their textures
        // are shared Resources assets, including when several views are open.
        foreach(var s in skyCrops.Values)if(s)DestroyImmediate(s);
        foreach(var s in skyPlates.Values)if(s)DestroyImmediate(s);
        skyCrops.Clear();skyPlates.Clear();
    }
    internal void DisposeSkyPreview(){
        ClearPreviewPlates();
        foreach(var cut in courseCuts.Values)if(cut)DestroyImmediate(cut);
        courseCuts.Clear();
        if(glow){DestroyImmediate(glow);glow=null;}
        if(halo){DestroyImmediate(halo);halo=null;}
        if(skyLight){DestroyImmediate(skyLight.texture);DestroyImmediate(skyLight);skyLight=null;}
        if(white){DestroyImmediate(white);white=null;}
        g=null;p=null;moonGame=null;eveningFight=null;
    }
#endif
    void ReleasePlates(){
        ReleaseStageLights();
        ReleaseLandscapes();
        foreach(var s in skyCrops.Values)if(s)Destroy(s);
        skyCrops.Clear();
        foreach(var s in skyPlates.Values)if(s){
            var tex=s.texture;
            Destroy(s);
            if(tex)Resources.UnloadAsset(tex);
        }
        skyPlates.Clear();
    }
    void DisposeScenery(){
        ReleasePlates();
        if(marketTone)Destroy(marketTone);
        if(forestTone)Destroy(forestTone);
        if(skyLight){Destroy(skyLight.texture);Destroy(skyLight);}
        if(skyScreen)Destroy(skyScreen);
    }
    readonly Dictionary<Texture2D,Material> landscapeMaterials=new Dictionary<Texture2D,Material>();
    void RegisterLandscape(string key,Texture2D tex){
        // HD skies carry the painted detail. Only the original cellar
        // overlay still uses the legacy sharpening pass.
        if(key!="Works/Cellar")return;
        const float detail=.78f;
        var shader=Resources.Load<Shader>("Scenery/LandscapeDetail");
        if(!shader||!shader.isSupported)return;
        var material=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
        material.SetFloat("_Detail",detail);
        landscapeMaterials.Add(tex,material);
    }
    internal Material LandscapeFor(Sprite sprite){
        return landscapeMaterials.TryGetValue(sprite.texture,out var m)?m:null;
    }
    void ReleaseLandscapes(){
        foreach(var m in landscapeMaterials.Values){
            if(!m)continue;
            if(Application.isPlaying)Destroy(m);else DestroyImmediate(m);
        }
        landscapeMaterials.Clear();
    }
    Sprite SkyAsset(string key){
        if(skyPlates.TryGetValue(key,out var s))return s;
        var tex=Resources.Load<Texture2D>("Scenery/"+key);
        if(tex){
            s=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            s.name=key;
            RegisterLandscape(key,tex);
        }else Debug.LogError("Missing scenery "+key);
        skyPlates.Add(key,s);
        return s;
    }
    void SkySprite(Sprite s,float x,float y,float w,float h,Color color,float angle,bool add){
        if(!s||w<=0||h<=0||color.a<=0)return;
        float margin=angle==0?0:Max(w,h)*.5f;
        if(x+w*.5f+margin<0||x-w*.5f-margin>1280||y+h*.5f+margin<0||y-h*.5f-margin>720)return;
#if UNITY_EDITOR
        if(skyPreview!=null){
            drawOrder++;
            skyPreview(s,new Vector2(cx+(x-640)*hw/640,cy-(y-360)*hh/360),
                       new Vector2(w*hw/640,h*hh/360),color,-angle,add);
            return;
        }
#endif
        var size=s.bounds.size;
        Paint(s,cx+(x-640)*hw/640,cy-(y-360)*hh/360,w*hw/(640*size.x),h*hh/(360*size.y),color,false,-angle);
        if(add){
            if(!skyScreen)skyScreen=new Material(Resources.Load<Shader>("Scenery/SceneryLight"));
            UseLayerMaterial(pool[used-1],skyScreen);
        }else if(landscapeMaterials.Count>0){
            var landscape=LandscapeFor(s);
            if(landscape)UseLayerMaterial(pool[used-1],landscape);
        }
    }
    void SkyImage(string key,float x,float y,float w,float h,float alpha=1,float angle=0,bool add=false){
        if(alpha<=0)return;
        SkySprite(SkyAsset(key),x+w*.5f,y+h*.5f,w,h,A(Color.white,Clamp01(alpha)),angle,add);
    }
    // Cache only fixed source rectangles, never the per-frame displacement.
    void SkyCrop(string key,int sx,int sy,int sw,int sh,float x,float y,float w,float h,float alpha=1,bool add=false){
        if(alpha<=0||sw<=0||sh<=0||x+w<0||x>1280||y+h<0||y>720)return;
        var src=SkyAsset(key);
        if(!src)return;
        var k=(src,sx,sy,sw,sh);
        if(!skyCrops.TryGetValue(k,out var s)){
            var tex=src.texture;
            // The hall wings and two water passes use logical art pixels.
            // Map both ends as floats so adjacent 1.5x rows share an edge.
            // ForestWater already supplies physical texture coordinates.
            int width=tex.width,height=tex.height;
            switch(key){
                case "Works/Horizon":width=3030;height=1010;break;
                case "Works/Hall":width=1280;height=720;break;
                case "Neon/Sky":width=2448;height=816;break;
            }
            if(sx<0||sy<0||sx+sw>width||sy+sh>height)return;
            float dx=(float)tex.width/width,dy=(float)tex.height/height;
            Rect crop=Rect.MinMaxRect(sx*dx,(height-sy-sh)*dy,(sx+sw)*dx,(height-sy)*dy);
            s=Sprite.Create(tex,crop,new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            skyCrops.Add(k,s);
        }
        SkySprite(s,x+w*.5f,y+h*.5f,w,h,A(Color.white,Clamp01(alpha)),0,add);
    }
    void SkyBox(float x,float y,float w,float h,int rgb,float alpha,float angle=0,bool add=false){
        SkySprite(white,x,y,w,h,C(rgb,Clamp01(alpha)),angle,add);
    }
    void SkyGlow(float x,float y,float w,float h,int rgb,float alpha)=>SkyPool(x,y,w,h,rgb,alpha,true);
    void SkyPool(float x,float y,float w,float h,int rgb,float alpha,bool screen){
        if(alpha<.004f)return;
        if(!skyLight){
            const int size=196;
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var colors=new Color32[size*size];
            for(int i=0;i<colors.Length;i++){
                float r=Clamp01(new Vector2(i%size-97.5f,i/size-97.5f).magnitude/98);
                colors[i]=C(0xffffff,Pow(1-Pow(r,1.29f),3));
            }
            tex.SetPixels32(colors);tex.Apply(false,true);
            skyLight=Sprite.Create(tex,new Rect(0,0,size,size),new Vector2(.5f,.5f),size,0,SpriteMeshType.FullRect);
        }
        SkySprite(skyLight,x,y,w,h,C(rgb,Clamp01(alpha)),0,screen);
    }
    void DrawScenery(){
        if(skyLevel!=g.L){ReleasePlates();skyLevel=g.L;}
        skyTime=g.sceneTime+(g.HasLesson&&!g.IsPractice?g.LessonElapsed:0);
        SkyOrder(-3000);
        switch(g.L){
            case 1:SkyMarket();break;
            case 2:SkyForest();break;
            case 3:SkyWorks();break;
            case 4:SkyNeon();break;
            case 5:SkyOrbit();break;
        }
        if(g.L>=3&&g.L<=5)StageIllumination();
        SkyOrder(-100);
    }
}
}
