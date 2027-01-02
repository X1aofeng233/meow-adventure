using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class Adventure {
    // Coordinates in the approved 1536 x 1030 comic. Letters are separate
    // from the art, so changing language doesn't change the current shot.
    const string ComicRoot="StoryComics/";
    const float TurnDuration=.64f;
    [Serializable] sealed class ComicBook { public Chapter[] chapters; }
    [Serializable] sealed class Chapter { public string zh,en,back; public ComicSheet[] pages; }
    [Serializable] sealed class ComicSheet { public string zh,en; public ComicFrame[] frames; }
    [Serializable] sealed class ComicFrame {
        public string key;
        public float sec;
        public int x,y,w,h;
        public bool caption;
        public ComicText zh,en;
        [NonSerialized] public Sprite picture;
        [NonSerialized] public bool revised;
    }
    [Serializable] sealed class ComicText {
        public int x,y,left,top,w,h;
        [NonSerialized] public Sprite sprite;
        public void Load(Texture2D sheet){
            sprite=Sprite.Create(sheet,new Rect(left,sheet.height-top-h,w,h),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
        }
    }
    Chapter comic;
    bool ComicActive=>comic!=null;
    int comicPage,comicPanel,comicOld,comicOldPanel;
    float comicTime,comicReveal,comicFlip;
    bool comicPaused,comicReview;
    Texture2D lettering;
    ComicSheet CurrentSheet=>comic.pages[comicPage];
    bool PageComplete=>comicPanel==CurrentSheet.frames.Length-1;
    bool FinalComicPanel=>PageComplete&&comicPage==comic.pages.Length-1;

    // Finish already validated the victory, collected shards and awarded
    // the correct ending before calling the run retirement callback.
    void RetireWithStory(){
        Retire();
        if(g.page==Page.Gift)StartComic(1);
        else if(g.page==Page.Share)StartComic(2);
    }
    void StartComic(int index){
#if PAWS_REPLAY
        if(replaying&&commands!=null&&Array.IndexOf(Environment.GetCommandLineArgs(),"-pawsComicRun")<0)return;
#endif
        ReleaseFinale();
        moonChapter=index;
        try{
            comic=JsonUtility.FromJson<ComicBook>(Resources.Load<TextAsset>(ComicRoot+"Book").text).chapters[index];
            lettering=Resources.Load<Texture2D>(ComicRoot+"Letters");
            foreach(var sheet in comic.pages)foreach(var f in sheet.frames){
                f.revised=RevisedPanel(f.key);
                var art=Resources.Load<Texture2D>((f.revised?MoonBookRoot:ComicRoot)+f.key);
                if(!art)throw new InvalidOperationException("Missing panel "+f.key);
                f.picture=Sprite.Create(art,new Rect(0,0,art.width,art.height),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
                if(f.caption){f.zh.Load(lettering);f.en.Load(lettering);}
            }
        }catch(Exception e){
            Debug.LogError("Could not start story "+index+": "+e);
            CloseComic();return;
        }
        comicPage=comicPanel=comicOld=0;
        comicPaused=comicReview=false;
        comicReveal=comicTime=comicFlip=accumulator=0;
        held=default;pressedId=hoverId=null;
        Debug.Log("STORY begin "+index+" stage="+g.L+" result="+g.page);
    }
    void CloseComic(){
        if(comic!=null){
            Debug.Log("STORY end stage="+g.L+" return="+g.page+" held="+g.r.Count);
            foreach(var sheet in comic.pages)foreach(var f in sheet.frames){
                if(f.picture){
                    var tex=f.picture.texture;
                    Destroy(f.picture);Resources.UnloadAsset(tex);
                }
                if(f.zh?.sprite)Destroy(f.zh.sprite);
                if(f.en?.sprite)Destroy(f.en.sprite);
            }
        }
        if(lettering)Resources.UnloadAsset(lettering);
        ReleaseMoonPaper();
        comic=null;lettering=null;comicFlip=accumulator=0;
        held=default;pressedId=hoverId=null;pointerKey=KeyCode.None;
    }
    void ComicTurn(int to){
        if(to<0||to>=comic.pages.Length)return;
        comicOld=comicPage;comicOldPanel=comicPanel;comicPage=to;
        bool full=comicReview||comicOld>to;
        comicPanel=full?CurrentSheet.frames.Length-1:0;
        comicFlip=TurnDuration;
        comicTime=0;comicReveal=full?2:0;
    }
    void ComicNext(){
        if(FinalComicPanel){CloseComic();return;}
        if(PageComplete){ComicTurn(comicPage+1);return;}
        comicPanel++;comicReveal=comicTime=0;
    }
    void UpdateComic(float dt){
        if(Down(KeyCode.Escape)){CloseComic();return;}
        if(Down(KeyCode.L)){
            if(sandbox)english=!english;else Language();
            // Leave time to read the new line without replaying the reveal.
            comicTime=0;return;
        }
        if(Down(KeyCode.Space)){
            if(comicReview){comicPanel=0;comicReveal=comicTime=0;}
            comicPaused=!comicPaused;comicReview=false;return;
        }
        if(comicFlip>0){
            comicFlip=Max(0,comicFlip-dt);
            comicReveal=Min(2,comicReveal+dt);
            return;
        }
        for(int i=0;i<comic.pages.Length;i++)if(Down((KeyCode)((int)KeyCode.Alpha1+i))){
            comicPaused=comicReview=true;
            if(i!=comicPage)ComicTurn(i);
            comicPanel=CurrentSheet.frames.Length-1;comicReveal=2;comicTime=0;return;
        }
        if(Down(KeyCode.LeftArrow)&&comicPage>0){
            comicPaused=true;ComicTurn(comicPage-1);return;
        }
        if(Down(KeyCode.V)){
            comicReview=!comicReview;comicPaused=true;
            comicPanel=comicReview?CurrentSheet.frames.Length-1:0;
            comicReveal=2;comicTime=0;return;
        }
        if(Click||Down(KeyCode.RightArrow)){ComicNext();return;}
        // Settle even a manually advanced shot while the auto timer is paused.
        comicReveal=Min(2,comicReveal+dt);
        if(comicPaused)return;
        comicTime+=dt;
        float hold=CurrentSheet.frames[comicPanel].sec+(english?.45f:0)+(PageComplete?1.25f:0);
        if(comicTime>=hold)ComicNext();
    }

#if PAWS_REPLAY
    // Full input replays can opt into the real unscaled story clock. While
    // the pages play, do not consume another recorded simulation command.
    void ReplayComic(){
        if(waitCapture)return;
        var f=CurrentSheet.frames[comicPanel];
        string shot="comic-"+f.key;
        if(comicFlip<=0&&comicTime>=1.7f&&!captured.Contains(shot)){
            StartCoroutine(Snap(shot,false));return;
        }
        UpdateComic(Min(.12f,Time.unscaledDeltaTime));
        RenderWorld();
    }
#endif

    void DrawComic(){
        RectFill(640-layer.Width/2,360-layer.Height/2,layer.Width,layer.Height,0x040B1A);
        float s=Min((layer.Height-104)/1030f,(layer.Width-32)/1536f);
        float w=s*1536,h=s*1030,x=640-w*.5f,y=360-h*.5f;
        float wash=1030*s/616;
        MoonPrint(MoonPaper("Wash"+moonChapter),640,360,1280*wash,720*wash);
        float top=y-48,bottom=y+h+6;
        Hit("storySurface",x,y,w,h,KeyCode.E);
        RectFill(x-3,y-3,w+6,h+6,0x795032);
        MoonPrint(MoonPaper("Framing"),640,360,w+4,h+4);
        DrawSheet(CurrentSheet,x,y,s,s,comicPanel,comicReveal);
        if(comicFlip>0){
            float k=1-comicFlip/TurnDuration;
            float fold=Cos(SmoothStep(0,1,k)*PI*.5f);
            bool back=comicOld>comicPage;
            float left=back?x+w*(1-fold):x, lip=back?left:left+w*fold;
            if(fold>.003f){
                for(int i=1;i<=8;i++)
                    RectFill(back?lip-3*i:lip+3*i-3,y,3,h,0x04051C,(9-i)*.07f*Sin(k*PI));
                DrawSheet(comic.pages[comicOld],left,y,s*fold,s,comicOldPanel,2);
                RectFill(left,y,w*fold,h,0x110D33,k*.62f);
                RectFill(lip-1,y,2,h,Paper,.95f);
            }
        }
        for(int ax=-1;ax<=1;ax+=2)for(int ay=-1;ay<=1;ay+=2)
            MoonPrint(MoonPaper("Tip"),640+ax*(w*.5f-2),360+ay*(h*.5f-2),8,8);
        // Keep the same 1280-wide safe area on 4:3 and ultrawide windows.
        float start=Max(14,x-94),end=1280-start;
        Ui("badge_book",start,top+2,36,36);
        Text(Tr(comic.zh,comic.en)+"    ·    "+Tr(CurrentSheet.zh,CurrentSheet.en),start+43,top,end-start-335,40,19,Gold,0,true);
        ComicButton("Language",Tr("English","中文"),"mini_globe",end-268,top,126,KeyCode.L);
        ComicButton("Skip",Tr("跳过","Skip")+"  Esc",null,end-134,top,134,KeyCode.Escape);
        ComicButton("Pause",comicPaused?Tr("播放","Play"):Tr("暂停","Pause"),comicPaused?"badge_play":"mini_pause",start,bottom,116,KeyCode.Space);
        ComicButton("Page",comicReview?Tr("逐格","Panels"):Tr("看整页","Full page"),"mini_eye",start+122,bottom,140,KeyCode.V);
        for(int i=0;i<comic.pages.Length;i++){
            int dot=580+23*i;
            Ui(i==comicPage?"mini_gem":"notch",dot,bottom+11,19,19,i==comicPage?1:.56f);
            Hit("storyDot"+i,dot,bottom+10,20,20,(KeyCode)((int)KeyCode.Alpha1+i));
        }
        Text((comicPage+1)+" / "+comic.pages.Length,652,bottom,81,40,19,Paper,-1,true);
        if(comicPage>0)ComicButton("Back",Tr("上一页","Previous"),"mini_arrow",end-279,bottom,134,KeyCode.LeftArrow);
        string next=FinalComicPanel?Tr("继续","Continue"):PageComplete?Tr("下一页","Next page"):Tr("下一格","Next panel");
        ComicButton("Next",next,"badge_play",end-140,bottom,140,KeyCode.RightArrow,true);
    }
    void ComicButton(string id,string label,string icon,float x,float y,float w,KeyCode key,bool main=false){
        id="story"+id;
        Hit(id,x,y,w,41,key);
        string state=State(id,main);
        Ui("action_"+state,x,y,w,41);
        float t=y+(state=="down"?1:-1);
        if(icon!=null){Ui(icon,x+9,t+7,26,26);x+=27;w-=27;}
        Text(label,x+6,t,w-12,40,17,state=="idle"?Paper:BrassInk,-1,true);
    }
    void DrawSheet(ComicSheet page,float x,float y,float sx,float sy,int last,float age){
        RectFill(x,y,1536*sx,1030*sy,0x090B20);
        for(int i=0;i<page.frames.Length;i++){
            var f=page.frames[i];
            float l=x+f.x*sx,t=y+f.y*sy,w=f.w*sx,h=f.h*sy;
            float mid=l+w*.5f,cy=t+h*.5f;
            MoonPrint(MoonPaper("Framing"),mid,cy,w+2,h+2);
            RectFill(l,t,w,h,0x131B37);
            if(i>last){
                Ui("mini_gem",mid-22*sx,cy-22*sy,44*sx,44*sy,.24f);continue;
            }
            float elapsed=i<last?2:age;
            var pic=f.picture;
            layer.Stamp(pic,mid,cy,w/pic.bounds.size.x,h/pic.bounds.size.y,Color.white);
            if(!f.revised)MoonPrint(MoonPaper(moonChapter==2?"TintC":"TintA"),mid,cy,w,h);
            float ratio=sx/sy;
            if(f.key=="b1-3")EightShards(l,t,w,h,elapsed,ratio);
            if(f.key=="c1-1")SealedCore(l+w*.498f,t+h*.448f,h*.314f,ratio);
            if(f.key=="c2-1")SealedCore(l+w*.329f,t+h*.440f,h*.624f,ratio);
            if(f.caption){
                var c=english?f.en:f.zh;
                float opacity=SmoothStep(0,1,(elapsed-.24f)/.26f);
                layer.Stamp(c.sprite,l+(c.x+c.w*.5f)*sx,t+(c.y+c.h*.5f+8*(1-opacity))*sy,sx,sy,new Color(1,1,1,opacity));
            }
            if(elapsed<.4f){
                float r=SmoothStep(0,1,elapsed/.4f);
                RectFill(l+r*w,t,w*(1-r),h,0x131B37);
                RectFill(l,t,w,h,0x131B37,(1-r)*.5f);
            }
        }
    }
}
}
