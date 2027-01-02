using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class Adventure {
    const string MoonBookRoot="MoonStory/";
    int moonChapter;
    readonly Dictionary<string,Sprite> moonPapers=new Dictionary<string,Sprite>();

    // Keep the bilingual text atlas and panel timing from StoryComics/Book.
    // These eight panels have replacement artwork or revised shard placement.
    static bool RevisedPanel(string id){
        switch(id){
            case "a1-2":case "a1-3":case "a2-4":case "c1-1":case "c2-1":
            case "c2-2":case "c3-1":case "c3-3":return true;
            default:return false;
        }
    }
    Sprite MoonPaper(string id){
        if(moonPapers.TryGetValue(id,out var s))return s;
        var tex=Resources.Load<Texture2D>(MoonBookRoot+id);
        if(!tex)throw new InvalidOperationException("Missing story layer "+id);
        s=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
        moonPapers[id]=s;
        return s;
    }
    void ReleaseMoonPaper(){
        foreach(var sprite in moonPapers.Values){
            var tex=sprite.texture;Destroy(sprite);
            if(tex)Resources.UnloadAsset(tex);
        }
        moonPapers.Clear();
    }
    void MoonPrint(Sprite s,float x,float y,float w,float h,float alpha=1,int tint=0xffffff){
        if(!s||alpha<=0)return;
        var size=s.bounds.size;
        layer.Stamp(s,x,y,w/size.x,h/size.y,Col(tint,Clamp01(alpha)));
    }
    void MoonAura(float x,float y,float rx,float ry,int tint,float alpha){
        MoonPrint(MoonPaper("Aura"),x,y,rx*2,ry*2,alpha,tint);
    }
    void EightShards(float x,float y,float w,float h,float age,float ratio=1){
        float d=Min(w/ratio*.035f,h*.091f)*128/60;
        var jewel=MoonPaper("Shard");
        for(int i=0;i<8;i++){
            float u=i/7f,a=Clamp01((age-.25f-.155f*i)/.4f);
            float cx=x+w*(.373f+.228f*u),cy=y+h*(.471f+.014f*u-.222f*Sin(PI*u));
            MoonPrint(jewel,cx,cy,d*ratio,d,a);
        }
    }
    void SealedCore(float cx,float cy,float d,float ratio){
        // Both close-up and distant shots use the two actual animated strips
        // of the cabin lock. Frame 0 keeps the illustration still.
        float k=d/136,mid=cy-k;
        MoonAura(cx,cy,d*.77f*ratio,d*.72f,0x218efb,.27f);
        MoonPrint(Art.Pose("coreBack",0),cx,mid,224*k*ratio,160*k);
        MoonAura(cx,cy,d*.3955f*ratio,d*.3842f,0xe05cd7,.35f);
        MoonPrint(Art.Pose("core",0),cx,cy,d*.565f*ratio,d*.565f);
        MoonPrint(Art.Pose("coreFront",0),cx,mid,224*k*ratio,160*k);
    }

    // Each ending is a separate letter-free composition shown on the live
    // result page. The strips preserve the original oblique panel boundaries.
    [Serializable] sealed class EndBook {public EndCut[] gift,share;}
    [Serializable] sealed class EndCut {
        public string key,caption;
        public float delay,x,y,w,h,sx,sy,sw,sh,cx,cy,englishY,limit,scale;
        [NonSerialized] public ComicText zh,en;
        [NonSerialized] public Sprite art;
        [NonSerialized] public Sprite[] sweep;
    }
    EndCut[] finale;
    Sprite finaleWash;
    bool finaleShared;
    float endingAge;
    void PrepareFinale(bool share){
        if(finale!=null&&share==finaleShared)return;
        ReleaseFinale();
        var data=JsonUtility.FromJson<EndBook>(Resources.Load<TextAsset>(MoonBookRoot+"Cuts").text);
        var chapter=JsonUtility.FromJson<ComicBook>(Resources.Load<TextAsset>(ComicRoot+"Book").text).chapters[share?2:1];
        var captions=new Dictionary<string,ComicFrame>();
        foreach(var sheet in chapter.pages)foreach(var f in sheet.frames)if(f.caption)captions.Add(f.key,f);
        lettering=Resources.Load<Texture2D>(ComicRoot+"Letters");
        finaleShared=share;
        finale=share?data.share:data.gift;
        string id=share?"Share":"Gift";
        finaleWash=MoonPaper(id+"Wash");
        for(int i=0;i<finale.Length;i++){
            var c=finale[i];
            c.art=MoonPaper(id+i);
            if(!string.IsNullOrEmpty(c.caption)){
                var words=captions[c.caption];c.zh=words.zh;c.en=words.en;
                c.zh.Load(lettering);c.en.Load(lettering);
            }
            var tex=MoonPaper(id+i+"Sweep").texture;
            int w=tex.width/4,h=tex.height/4;
            c.sweep=new Sprite[16];
            for(int j=0;j<16;j++)
                c.sweep[j]=Sprite.Create(tex,new Rect(j%4*w,(3-j/4)*h,w,h),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
        }
        endingAge=0;
    }
    void ReleaseFinale(){
        if(finale==null)return;
        foreach(var c in finale){
            if(c.zh?.sprite)Destroy(c.zh.sprite);
            if(c.en?.sprite)Destroy(c.en.sprite);
            if(c.sweep!=null)foreach(var s in c.sweep)if(s)Destroy(s);
        }
        if(lettering)Resources.UnloadAsset(lettering);
        lettering=null;finale=null;finaleWash=null;endingAge=0;
        ReleaseMoonPaper();
    }
    bool MoonEndingInput(){
        bool share=g.page==Page.Share;
        if(!share&&g.page!=Page.Gift)return false;
        if(Down(KeyCode.V)){
            // Playback never enters Game.Finish or the run retirement path.
            StartComic(share?2:1);
            return true;
        }
        if(Click){ReleaseFinale();return false;}
        float length=share?5:3.65f;
        if(Down(KeyCode.Space)||Down(KeyCode.Escape)){
            endingAge=endingAge<length||Down(KeyCode.Escape)?length:0;
            return true;
        }
        endingAge+=Min(.12f,Time.unscaledDeltaTime);
        return false;
    }
    void DrawFinalCut(EndCut c,float age){
        float time=lowFX?20:age-c.delay;
        float x=c.sx,y=c.sy,w=c.sw,h=c.sh;
        MoonPrint(c.art,c.x+c.w/2,c.y+c.h/2,c.w,c.h);
        switch(c.key){
            case "b1-3":
                EightShards(x,y,w,h,time*2.5f);
                break;
            case "LookUp":{
                float u=x+w*.749f,v=y+h*.211f,q=lowFX?.5f:.5f+.5f*Sin(age*2.55f),r=9+5*q;
                MoonAura(u,v,38,38,0xff52cb,.18f+.23f*q);
                MoonPrint(MoonPaper("Glint"),u,v,r*2,r*2.72f,.9f,0xfff2e3);
                MoonAura(x+w*.298f,y+h*.537f,12,11,0xff4caf,.18f+.26f*q);
                break;
            }
            case "Bloom":
                for(int i=0;i<21;i++){
                    float u=Repeat(i/21f+(lowFX?0:age*.22f),1),r=1.15f+i%3;
                    float cx=x+w*(.54f+u*.178f+.03f*Sin(i*34)),cy=y+h*(.38f+.275f*u+.064f*Sin(i*42));
                    MoonPrint(MoonPaper("Glint"),cx,cy,r*2,r*2.72f,.91f*Sin(u*PI),0xffec99);
                }
                break;
            case "b2-1":case "c2-4":
                if(!lowFX)MoonAura(c.x+c.w*.5f,c.y+c.h*(c.key=="b2-1"?.45f:.56f),c.w*.42f,c.h*.4f,
                    0xffc15d,.065f*(1+Sin(age*2.18f)));
                break;
        }
        var text=english?c.en:c.zh;
        if(text!=null){
            float k=Min(c.scale,c.limit/text.w);
            // The English speech bubble on the second shared panel is taller.
            float top=Min(english?c.englishY:c.cy,c.y+c.h-5-text.h*k);
            layer.Stamp(text.sprite,c.cx+text.w*k*.5f,top+text.h*k*.5f,k,k,Color.white);
        }
        if(time<.54f){
            int j=Clamp(FloorToInt(time*16/.54f),0,15);
            MoonPrint(c.sweep[j],c.x+c.w/2,c.y+c.h/2,c.w,c.h);
        }
    }
    void Ending(bool share){
        PrepareFinale(share);
        RectFill(640-layer.Width/2,360-layer.Height/2,layer.Width,layer.Height,0x060d19);
        MoonPrint(finaleWash,640,360,1280,720);
        foreach(var cut in finale)DrawFinalCut(cut,endingAge);
        Hit("endingStrip",16,14,1248,435,KeyCode.Space);
        Ui("ripple",349,483,144,27);Ui("ripple",787,483,144,27);
        Text(share?Tr("共享","Share"):Tr("交托","Entrust"),508,460,264,65,46,Gold,-1,true);
        string line=share?Tr("两声呼噜，点亮了两个世界。","Two purrs light up two worlds."):
            Tr("八枚碎片留在这里，夜市的灯又亮了起来。","Eight shards rest here. One by one, the lanterns glow again.");
        Text(line,147,523,986,40,23,Paper,-1,true);
        if(share)MoonPrint(MoonPaper("Core"),384,587,37*128f/60,37*128f/60);
        else Ui("mini_gem",369,572,30,30);
        Text(Tr("累计收集   ","Collected   ")+(share?9:8)+" / 9",412,565,187,44,21,Aqua,0,true);
        Text(Tr("当前持有   ","Held   ")+g.r.Count,615,565,173,44,21,Paper,-1,true);
        Text(Clock(g.r.total),808,565,110,44,21,Paper,-1,true);
        Option(0,Tr("主菜单","Main Menu"),498,624,284,64,"badge_home");
        Text(Tr("V  重看剧情","V  Replay story"),238,638,225,36,17,Grey,1);
        Hit("endingReplay",238,638,225,36,KeyCode.V);
        if(!lowFX)Text(endingAge<(share?5:3.65f)?Tr("空格  展开整页","Space  Reveal panels"):
            Tr("空格  重播画格","Space  Replay panels"),817,638,236,36,17,Grey);
        if(!lowFX)Hit("endingPanels",817,638,236,36,KeyCode.Space);
    }
}
}
