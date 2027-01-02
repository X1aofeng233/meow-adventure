using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    // S01. Only static market art uses the soft lightmap. The scene's own
    // sprite renderers still draw the platforms and buildings in their original order.
    [System.Serializable] sealed class MarketLighting {
        public Vector4[] lights=null,water=null,court=null,spots=null;
        public string[] timber=null;
    }
    MarketLighting marketLighting;
    StageLayout tonedMarket;
    Material marketTone;
    // These purely decorative fittings were added after the approved drawing.
    // The continuous indirect pass has its own supports, cords and reflections.
    static readonly HashSet<string> marketFittings=new HashSet<string>{
        "MarketKnee","MarketJoinery","MarketPost","MarketPlinth","MarketPile","MarketHoop","MarketWake",
        "CourtMasonry","CourtDeck","CourtTrim","CourtSeat","CourtRock","CourtRail","CourtPine","MarketCord",
        "CourtBracket","CourtFoot","CourtCapital","CourtKnee","MarketCourtLines","CourtRafter","CourtWing"
    };
    static bool CourtTower(string id)=>id=="B1_010"||id=="B1_011";
#if UNITY_EDITOR
    internal System.Action<Material> previewTimber;
    internal bool IsMarketFitting(string id)=>marketFittings.Contains(id);
    internal bool PreviewTimber(string id,bool enabled)=>
        (enabled||g.b!=null&&CourtTower(id))&&System.Array.IndexOf(marketLighting.timber,id)>=0;
    internal void ReleaseTimberPreview(){
        if(marketTone)DestroyImmediate(marketTone);
        marketTone=null;
        if(forestTone)DestroyImmediate(forestTone);
        forestTone=null;
        previewTimber=null;
    }
#endif
    // Overlapping bounce-light samples from the tea house, pharmacy, stair
    // and roof. Blend continuously in world space as the eye moves.
    static float MarketWeight(float dx,float dy){
        float d=dx*dx+dy*dy;
        float falloff=1-RiverEase(d/182.25f);
        return falloff/Max(.001f,d*d);
    }
    void MarketExposure(){
        if(!marketTone)return;
        Vector4 w=new Vector4(MarketWeight(cx-35.359f,cy-2.721f),MarketWeight(cx-45.295f,cy-1.519f),
                              MarketWeight(cx-41.167f,cy-4.829f),MarketWeight(cx-51.257f,cy-8.239f));
        marketTone.SetVector("_Exposure",w/Max(.00030f,w.x+w.y+w.z+w.w));
    }
    void MoonlitTimber(){
        if(stage&&tonedMarket==stage&&marketTone&&marketTone.GetTexture("_Relight"))return;
#if UNITY_EDITOR
        if(!stage&&previewTimber==null)return;
#else
        if(!stage)return;
#endif
        tonedMarket=stage;
        bool court=g.b!=null;
        if(!marketTone)marketTone=new Material(Resources.Load<Shader>("Scenery/Market/Moonlight"));
        marketTone.SetFloat("_Court",court?1:0);
        marketTone.SetTexture("_Relight",SkyAsset(court?"Market/CourtRelight":"Market/MarketRelight").texture);
        marketTone.SetTexture("_Bounce",court?null:SkyAsset("Market/MarketBounce").texture);
        if(!stage)return;
        var names=new HashSet<string>(marketLighting.timber);
        foreach(var r in stage.GetComponentsInChildren<SpriteRenderer>(true)){
            if(!r.sprite||r.sortingOrder>=0)continue;
            string id=r.sprite.name;
            if(marketFittings.Contains(id)){r.forceRenderingOff=true;continue;}
            if(!names.Contains(id))continue;
            if(court&&CourtTower(id))r.enabled=true;
            r.sharedMaterial=marketTone;
        }
    }
    float moonLift,moonDrift,moonTick;
    Game moonGame;
    static float RiverEase(float u){u=Clamp01(u);return u*u*(3-2*u);}
    void SkyMarket(){
        if(marketLighting==null)
            marketLighting=JsonUtility.FromJson<MarketLighting>(Resources.Load<TextAsset>("Scenery/Market/Lighting").text);
        MoonlitTimber();
        float seconds=skyTime;
        if(g.b!=null){moonGame=null;MoonCourt(seconds,marketLighting);return;}

        MarketExposure();
        // Retain the authored damped tracking through double jumps.
        float z=Clamp((cy-1.45f)/7.16f,0,1.15f);
        float target=.54f*z+.46f*RiverEase(z);
        if(g!=moonGame||moonTick>seconds||seconds-moonTick>.45f){
            moonGame=g;moonLift=target;moonDrift=0;moonTick=seconds;
        }
        while(moonTick+.02f<=seconds){
            moonDrift+=.22f*(Clamp((target-moonLift)*.11f,-.017f,.017f)-moonDrift);
            moonLift=Clamp(moonLift+moonDrift,0,1.08f);moonTick+=.02f;
        }
        // The backdrop takes one continuous 1280 x 720 crop. Clamp only the
        // distant plate at the ends of the optional introductory walk.
        float pan=Round(2827*Clamp01((cx-2.2f)/84.8f));
        float rise=Round(420*(1-Clamp01(moonLift/1.08f)));
        SkyImage("Market/SoftPanorama",-pan,-rise,4107,1140);
        float scale=720f/10.8f,sx=640/(hw*scale),sy=360/(hh*scale);
        float left=640-Round((cx+9)*scale)*sx,top=360-Round((16.2f-cy)*scale)*sy;
        float upper=RiverEase((moonLift-.09f)/.89f),rain=(1-upper)*.43f;
        var light=marketLighting;
        if(effects&&rain>0){
            for(int i=0;i<light.spots.Length;i++){
                var v=light.spots[i];
                float y=Repeat(v.y+seconds*(340+345*v.z),737)-18;
                float x=Repeat(v.x-y*.083f+left*.28f,1280);
                SkyBox(x,y,1,5+14*v.z,0xbdeeff,rain*(.07f+v.z*.15f),4.5f);
                if(i>=33)continue;
                float ripple=Repeat(seconds*(.6f+v.z*.36f)+v.y,1),bank=750-rise+v.z*326;
                if(bank<720)SkyBox(v.x,bank,4+ripple*(16+v.z*30),1,0xbdeeff,rain*Sin(ripple*PI)*.28f);
            }
        }
        SkyImage("Market/SoftFalloff",0,0,1280,720);
        SkyImage("Market/MarketIndirect",left+150*sx,top,6800*sx,1358*sy);
#if UNITY_EDITOR
        if(skyPreview!=null)previewTimber?.Invoke(marketTone);
#endif
        SkyOrder(0);
        SkyImage("Market/MarketBloom",left+120*sx,top+390*sy,6840*sx,890*sy,.79f,0,true);
        float ridge=RiverEase((moonLift-.66f)/.28f);
        if(ridge>0)SkyImage("Market/UpperRidge",0,720-61*ridge,1280,61);
        if(!effects)return;
        foreach(var l in light.lights){
            float x=left+sx*l.x,y=top+sy*l.y;
            if(x< -70||x>1350||y< -70||y>790)continue;
            float flicker=.12f+.075f*Sin(seconds*2.5f+l.x*.15f)+.027f*Cos(seconds*4.5f+l.y);
            SkyGlow(x,y,l.z*2*sx,l.z*2*sy,0xff8a44,.34f*l.w*flicker);
        }
        foreach(var l in light.water){
            float x=left+sx*l.x,y=top+sy*l.y;
            if(x< -55||x>1335||y>720)continue;
            MarketTwinkles(light,x,y,.34f*l.z,110,seconds,7);
        }
        if(Abs(cx-45)<10)for(int i=0;i<12&&drawOrder<70;i++){
            float f=Repeat(seconds*.62f+i/12f,1);
            SkyBox(SkyX(46.06f)+Sin(f*6.2f+1.1f)*f*9,SkyY(.91f)-f*38,1+f*4,3,0xffe8bb,.0612f*Sin(f*PI));
        }
        MarketMotes(light,upper,seconds,false);
    }
    void MarketTwinkles(MarketLighting plate,float x,float y,float strength,float depth,float seconds,int count){
        for(int j=0;j<count&&drawOrder<67;j++){
            var v=plate.spots[j];float row=y+depth*v.z;if(row>=720)continue;
            SkyBox(x+(v.x/1280-.5f)*(29+51*v.z)+Sin(seconds*1.4f+v.y)*4,row,
                2+Round(v.x/99),1+Round(v.z),0xffcf84,strength*(.29f+.26f*Cos(seconds*2.7f+v.y))*(1-v.z*.8f));
        }
    }
    void MarketMotes(MarketLighting plate,float upper,float seconds,bool court){
        for(int i=0;i<(court?19:25)&&drawOrder<92;i++){
            var v=plate.spots[i+40];float x=Repeat(v.x+seconds*(1+5*v.z),1280),y=Repeat(v.y-seconds*(4*v.z+1),720);
            if(court&&x>260&&x<1020&&y>360&&y<555)continue;
            float f=.34f*(.47f+.44f*Sin(seconds*(.9f+v.w)+i))*(court?.45f:(.46f+.4f*upper)*(v.z>=.64f?1:RiverEase((upper-.04f)/.45f)));
            if(f<.02f)continue;
            SkyGlow(x,y,20,20,0xffc075,f*.5f);SkyBox(x,y,2,2,0xffde92,f);
        }
    }
    void MoonCourt(float seconds,MarketLighting plate){
        bool quiet=g.won;
        SkyImage("Market/SoftCourt",0,0,1280,720);
        SkyImage(quiet?"Market/QuietMist":"Market/CourtMist",0,0,1280,720,1,0,true);
        // Anchor all local lamps and masonry light to the arena, even when
        // the camera pulls back for a special move or a narrow aspect ratio.
        float w=1280*5.45f/hw*(640f/360f),h=720*5.45f/hh;
        float x=SkyX(0)-w*.5f,y=SkyY(2.6f)-h*.5f;
        // 96 source pixels of fading mist extend past the 16:9 composition.
        SkyImage("Market/CourtIndirect",x-96*w/1280,y-96*h/720,w*1472/1280,h*912/720);
#if UNITY_EDITOR
        if(skyPreview!=null)previewTimber?.Invoke(marketTone);
#endif
        SkyOrder(0);
        SkyImage("Market/CourtBloom",x,y,w,h,.79f,0,true);
        if(effects)SkyImage(quiet?"Market/QuietDust":"Market/CourtDust",x,y,w,h,1,0,true);
        if(!quiet)return;
        SkyImage("Market/QuietLight",x,y,w,h,1,0,true);
        if(!effects)return;
        SkyImage("Market/QuietDetail",x,y,w,h,.48f);
        for(int i=-1;i<=1;i++)MarketTwinkles(plate,x+w*(640+i*370)/1280,y+h*649/720,.24f,58,seconds,16);
        MarketMotes(plate,0,seconds,true);
    }
    // S03/S04. The forest samples and local window centres are taken from the
    // signed-off canopy, water and window indices. No gameplay random source.
    [System.Serializable] sealed class ForestLamp {
        public string key=null;
        public Vector4[] lights=null;
    }
    [System.Serializable] sealed class ForestGarden {
        public Vector4[] motes=null,leaves=null;
        public ForestLamp[] lanterns=null;
    }
    ForestGarden forestGarden;
    readonly List<Vector4> forestLamps=new List<Vector4>(120);
    StageLayout gardenStage;
    bool gardenLesson;
    void RegisterForestLamps(string name,float left,float top,float width,float height,bool flip){
        foreach(var item in forestGarden.lanterns)if(item.key==name){
            foreach(var anchor in item.lights){
                float x=left+width*(flip?1-anchor.x:anchor.x),y=top-height*anchor.y;
                forestLamps.Add(new Vector4(x,y,anchor.z,anchor.w));
            }
            return;
        }
    }
    void PlaceForestLamps(){
        if(gardenStage==stage&&gardenLesson==g.HasLesson)return;
        gardenStage=stage;gardenLesson=g.HasLesson;forestLamps.Clear();
        if(!stage)return;
        // Anchor the window glow to the actual scene object, even if an artist
        // moves a tree in the editor. Keep the clipped lesson collars separate.
        foreach(var r in stage.GetComponentsInChildren<SpriteRenderer>(true)){
            if(!r.sprite)continue;
            var bounds=r.bounds;
            RegisterForestLamps(r.sprite.name,bounds.min.x,bounds.max.y,bounds.size.x,bounds.size.y,r.flipX);
        }
        if(!gardenLesson)return;
        const float unit=1f/68;
        foreach(var tile in g.LessonTiles){
            float a=tile.x,b=tile.x2,y=tile.y;
            if(tile.label=="roof"){
                RegisterForestLamps("F03_Crown",(a+b)*.5f-286*unit,g.LessonY(358*unit),553*unit,360*unit,false);
                continue;
            }
            if(y<g.LessonY(-.1f)||a>=g.LessonX(22.89f))continue;
            float top=y-.13f;
            if(a<g.LessonDX){
                RegisterForestLamps("F00_Bole",a+2.68f-225.5f*unit,top,451*unit,344*unit,false);
                RegisterForestLamps("F00_Bole",b-2.32f-225.5f*unit,top,451*unit,344*unit,false);
            }else{
                RegisterForestLamps("F00_Bole",a+2.32f-225.5f*unit,top,451*unit,344*unit,false);
                RegisterForestLamps("F08_Bole",b-2.79f-239*unit,top,478*unit,344*unit,false);
            }
        }
    }
    void ForestWater(string key,float x,float y,float w,float h,float seconds,bool lake){
        SkyImage(key,x,y,w,h);
        if(!effects)return;
        // Distort only the water rows. The number of cached strips is bounded
        // and the original sky, banks and silhouettes never cross the waterline.
        var source=SkyAsset(key);if(!source)return;
        int sw=source.texture.width,sh=source.texture.height;
        int bank=RoundToInt(sh*(lake?.806f:.724f));
        for(int v=bank;v<sh;){
            float row=y+h*v/sh;
            if(row>=720)break;
            float phase=(float)(v-bank)/sh;
            int height=Min(sh-v,phase>.08f?4:2);
            float d=Round((.26f+phase*1.8f)*(Sin(row*.48f+seconds*1.7f)+Sin(row*.075f-seconds*1.15f)));
            if(d!=0)SkyCrop(key,0,v,sw,height,x+d,row,w,h*height/sh);
            v+=height;
        }
    }
    void ForestFireflies(bool lake,bool front,float seconds){
        float scale=lake?1280/27.2f:64,depth=front?1.1f:.62f;
        foreach(var m in forestGarden.motes){
            // w stores the original radius seed plus a one-bit cyan colour flag.
            float seed=m.w>=1?m.w-1:m.w;
            if((seed>.78f)!=front)continue;
            float x=Round(640+(m.x-(lake?44:cx*depth+9))*scale+(13+16*seed)*Sin(m.z+seconds*(.49f+seed*.15f)));
            if(x< -24||x>1304)continue;
            float y=Round(350+((lake?5:cy*.65f+2)-m.y)*scale+17*Cos(m.z*2+seconds*.72f));
            if(y< -20||y>740)continue;
            float fade=(.19f+.8f*RiverEase(.51f+.52f*Sin(m.z*5+seconds*(.95f+seed*.59f))))*(front?.56f:1);
            float r=Round(10+seed*27);
            SkyImage("Forest/Firefly",x-r,y-r,r*2,r*2,fade*.57f,0,true);
            SkyBox(x,y,front?3:2,2,m.w<1?0xfff997:0xa0fff6,fade,0,true);
            if(front&&drawOrder>80)break;
        }
    }
    [System.Serializable] sealed class GroveLight {
        public string[] trees=null;
        public Vector4[] cells=null;
    }
    GroveLight groveLight;
    HashSet<string> groveNames;
    StageLayout litGrove;
    Material forestTone;
    static bool WaterWheel(string name)=>name=="B2_011"||name=="B2_013";
    internal static bool ExtraGroveSupport(Transform child){
        for(var t=child;t!=null;t=t.parent){
            string label=t.name;
            if(label=="林间承托与水纹"||label=="两岸树桥与门屋")return true;
        }
        return false;
    }
#if UNITY_EDITOR
    internal bool PreviewGrove(string id,bool enabled)=>
        (enabled||g.b!=null&&WaterWheel(id))&&groveNames.Contains(id);
#endif
    void LightGrove(bool lake){
        if(groveLight==null){
            groveLight=JsonUtility.FromJson<GroveLight>(Resources.Load<TextAsset>("Scenery/Forest/GroveLight").text);
            groveNames=new HashSet<string>(groveLight.trees);
        }
        if(stage&&litGrove==stage&&forestTone&&forestTone.GetTexture("_Relight"))return;
        litGrove=stage;
        if(!forestTone)forestTone=new Material(Resources.Load<Shader>("Scenery/Forest/Grove"));
        forestTone.SetFloat("_Lake",lake?1:0);
        forestTone.SetTexture("_Relight",SkyAsset(lake?"Forest/LakeRelight":"Forest/GroveRelight").texture);
        if(!stage)return;
        // Only suppress the two late decorative overlays. Keep every scene
        // object, collider, bridge trigger and the lesson attachments in place.
        foreach(var r in stage.GetComponentsInChildren<Renderer>(true)){
            if(ExtraGroveSupport(r.transform)){r.forceRenderingOff=true;continue;}
            if(!(r is SpriteRenderer sr)||!sr.sprite||sr.sortingOrder>=0)continue;
            string id=sr.sprite.name;
            if(!groveNames.Contains(id))continue;
            if(lake&&WaterWheel(id))sr.enabled=true;
            sr.sharedMaterial=forestTone;
        }
    }
    void GroveBloom(string key,Vector4 region,float weight,bool screen){
        SkyCrop(key,(int)region.z*1280,(int)region.w*720,1280,720,
                Round(SkyX(region.x-10)),Round(SkyY(region.y+5.625f)),12800/hw,4050/hh,weight,screen);
    }
    void ForestDepth(float u){
        // Match the graded canopy overlay after its two 8-bit alpha passes.
        float blue=RiverEase((u-.50f)/.47f);
        int opacity=RoundToInt(RoundToInt(255f*.27f*blue)*.42f);
        if(opacity==0)return;
        float weight=opacity/255f;
        int Channel(int c)=>RoundToInt(RoundToInt(c*weight)/weight);
        int tint=(Channel(10)<<16)|(Channel(43)<<8)|Channel(76);
        SkyBox(640,360,1280,720,tint,(opacity+.01f)/255f);
    }
    void SkyForest(){
        if(forestGarden==null)
            forestGarden=JsonUtility.FromJson<ForestGarden>(Resources.Load<TextAsset>("Scenery/Forest/Garden").text);
        bool lake=g.b!=null;
        LightGrove(lake);
        float seconds=skyTime,rise=Clamp01((cy-4.12f)/5.04f);
        Vector4 a=new Vector4(0,2.6f,0,0),b=a;
        float weight=0;
        if(lake){
            ForestWater("Forest/SoftPool",0,0,1280,720,seconds,true);
            SkyImage(g.won?"Forest/LakeDusk":"Forest/LakeHaze",0,0,1280,720,1,0,true);
        }else{
            var cells=groveLight.cells;
            int i=0;
            while(i<cells.Length-2&&cx>cells[i+1].x)i++;
            a=cells[i];b=cells[i+1];
            weight=RiverEase((cx-a.x)/(b.x-a.x));
            float u=Clamp01((cx-4.3f)/100.35f);
            ForestWater("Forest/SoftGrove",-Round(3211*u),-Round(194-rise*184),4491,962,seconds,false);
            SkyImage("Forest/Canopy",Round(-40-u*3560),Round(-88+rise*82),4880,790,.77f*.55f);
            ForestDepth(u);
            SkyImage("Forest/BankMist",Round(-31+Sin(seconds*.13f)*133),Round(411+rise*146),1280,191,.56f);
            if(effects)ForestFireflies(false,false,seconds);
            SkyImage("Forest/SoftFalloff",0,0,1280,720);
        }
        forestTone.SetVector("_From",a);
        forestTone.SetVector("_To",b);
        forestTone.SetFloat("_Weight",weight);
#if UNITY_EDITOR
        if(skyPreview!=null)previewTimber?.Invoke(forestTone);
#endif
        SkyOrder(0);
        if(lake){
            float x=SkyX(-13.6f),y=SkyY(10.25f),w=1280*13.6f/hw,h=720*7.65f/hh;
            SkyImage("Forest/LakeBloom",x,y,w,h,.79f,0,true);
            SkyImage(g.won?"Forest/LakeRest":"Forest/LakeGlow",x,y,w,h,1,0,true);
            if(g.won){
                SkyImage("Forest/LakeReturn",x,y,w,h,1,0,true);
                if(effects)SkyImage("Forest/LakeFireflies",x,y,w,h,.48f);
            }
            return;
        }
        GroveBloom("Forest/GroveBloom",a,.79f*(1-weight),true);
        GroveBloom("Forest/GroveBloom",b,.79f*weight,true);
        GroveBloom("Forest/GroveWindows",a,.56f*(1-weight),false);
        GroveBloom("Forest/GroveWindows",b,.56f*weight,false);
        // Lamp centres outside the hand-lit regions, including the tutorial.
        PlaceForestLamps();
        float px=640/hw;
        foreach(var light in forestLamps){
            float x=SkyX(light.x),y=SkyY(light.y),r=light.z*px;
            if(x< -r||x>1280+r||y< -r||y>720+r)continue;
            float ca=RiverEase(1.9f+Min(10-Abs(light.x-a.x),5.625f-Abs(light.y-a.y)));
            float cb=RiverEase(1.9f+Min(10-Abs(light.x-b.x),5.625f-Abs(light.y-b.y)));
            float pulse=effects?.89f+.058f*Sin(seconds*2.1f+light.x*px*.072f)+.032f*Sin(seconds*5.3f+y*.03f):.89f;
            float strength=light.w*pulse*.56f*(1-Lerp(ca,cb,weight));
            SkyGlow(x,y,r*2.36f,r*2.36f,0xff8627,strength*.53f);
            SkyGlow(x,y,r*.84f,r*.84f,0xffe484,strength*.51f);
            if(drawOrder>68)break;
        }
        if(!effects)return;
        ForestFireflies(false,true,seconds);
        foreach(var leaf in forestGarden.leaves){
            float x=Round(640+(leaf.x-cx*.93f)*64+38*Sin(seconds*.71f+leaf.z));
            if(x<0||x>1280)continue;
            float y=Round(Repeat(leaf.y*66+seconds*(12+18*leaf.w)+(cy-5)*32,900))-80;
            if(y<0||y>718)continue;
            float width=Round(1+Abs(4*Cos(seconds*1.9f+leaf.z)));
            int color=leaf.w>.44f?0xe8bf67:0xabce73;
            float alpha=.56f*(.36f+.23f*leaf.w);
            SkyBox(x,y,width,2,color,alpha);
            SkyBox(x+width*.5f,y+Sign(Sin(seconds*1.27f+leaf.z)),3,1,color,alpha);
            if(drawOrder>92)break;
        }
    }
}
}
