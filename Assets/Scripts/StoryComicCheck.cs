#if PAWS_REPLAY
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Paws {
public sealed partial class Adventure {
    // Validation player only. Use -pawsComicCheck <capture directory>.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void RunComicCheck(){
        var args=Environment.GetCommandLineArgs();
        int at=Array.IndexOf(args,"-pawsComicCheck");
        if(at<0)return;
        try{
            if(at+1>=args.Length)throw new ArgumentException("Missing capture directory");
            var a=UnityEngine.Object.FindObjectOfType<Adventure>();
            a.enabled=false;
            a.sandbox=a.replaying=true;
            a.lowFX=a.english=false;
            a.resume=null;
            a.replaySeed=7909;
            a.folder=Path.GetFullPath(args[at+1]);
            Directory.CreateDirectory(a.folder);
            a.savePath=Path.Combine(a.folder,"comic-entry-"+Guid.NewGuid().ToString("N")+".json");
            a.StartCoroutine(a.GuardComicCheck());
        }catch(Exception e){Debug.LogException(e);Application.Quit(6);}
    }

    // Unity normally stops only the throwing coroutine. Trap nested capture failures too.
    IEnumerator GuardComicCheck(){
        var steps=new Stack<IEnumerator>();
        steps.Push(ComicScenarios());
        while(steps.Count>0){
            object next;
            try{
                var top=steps.Peek();
                if(!top.MoveNext()){steps.Pop();continue;}
                next=top.Current;
                if(next is IEnumerator nested){steps.Push(nested);continue;}
            }catch(Exception e){
                Debug.LogError("COMIC FAIL "+e);
                Application.Quit(6);
                yield break;
            }
            yield return next;
        }
        Debug.Log("COMIC PASS stories=3 pages=7 panels=26 endings=4+6 languages=2 captures="+captured.Count);
        Application.Quit(0);
    }

    void CheckComic(bool ok,string message){
        if(!ok)throw new InvalidOperationException($"{message} mode={mode} result={g.page} active={ComicActive} page={comicPage} panel={comicPanel} flip={comicFlip}");
    }

    void ComicInputCheck(KeyCode key,float dt=0){
        replayKey=key;
        try{UpdateComic(dt);}finally{replayKey=KeyCode.None;}
    }

    void ComicButtonCheck(KeyCode key,int index=-1){
        PaintUI();
        var hit=hits.FindLast(h=>h.key==key&&h.index==index);
        CheckComic(hit.id!=null,"Missing button "+key+" index "+index);
        Vector2 at=hit.rect.center;
        ResolvePointer(at,true,false,true);
        CheckComic(pressedId==hit.id&&pointerKey==KeyCode.None,"Pointer down "+hit.id);
        ResolvePointer(at,false,true,false);
        CheckComic(pointerKey==key&&(!ComicActive||index<0),"Pointer release "+hit.id);
        if(ComicActive)ComicInputCheck(pointerKey);
        else MenuKey(pointerKey);
        pointerKey=KeyCode.None;
        hoverId=null;
    }

    IEnumerator ComicPagesCheck(string name,Page result,params int[] panels){
        var state=JsonUtility.ToJson(g.r);
        float time=g.time,scene=g.sceneTime,x=g.p.x,y=g.p.y;
        CheckComic(ComicActive&&g.page==result&&!english&&!comicPaused,"Start "+name);
        for(int page=0;page<panels.Length;page++){
            string id=name+"-"+(page+1);
            CheckComic(ComicActive&&comicPage==page&&comicPanel==0,"First panel "+id);
            UpdateComic(.5f);
            yield return Snap(id+"-first",false);
            ComicInputCheck(KeyCode.Space);
            UpdateComic(30);
            CheckComic(ComicActive&&comicPaused&&comicPage==page&&comicPanel==0,"Pause "+id);
            ComicInputCheck(KeyCode.Space);
            CheckComic(!comicPaused,"Resume "+id);
            for(int panel=1;panel<panels[page];panel++){
                for(int tick=0;tick<400&&ComicActive&&comicPanel<panel;tick++)UpdateComic(.05f);
                CheckComic(ComicActive&&comicPage==page&&comicPanel==panel,"Timed reveal "+id+" #"+panel);
                UpdateComic(.55f);
                if(panel==1)yield return Snap(id+"-second",false);
            }
            if(name=="04-entrust"&&page==0)UpdateComic(1.3f); // All eight sparks are visible.
            yield return Snap(id+"-zh",false);
            ComicButtonCheck(KeyCode.L);
            CheckComic(english&&comicPage==page&&comicPanel==panels[page]-1,"Switch to English "+id);
            yield return Snap(id+"-en",false);
            ComicInputCheck(KeyCode.L);
            CheckComic(!english&&comicPage==page&&!comicPaused,"Switch to Chinese "+id);
            for(int tick=0;tick<480&&ComicActive&&comicFlip<=0;tick++)UpdateComic(.04f);
            if(page+1<panels.Length){
                CheckComic(ComicActive&&comicFlip>0,"Automatic page turn "+id);
                UpdateComic(comicFlip*.5f);
                yield return Snap(id+"-flip",false);
            }
            for(int tick=0;tick<100&&ComicActive&&comicFlip>0;tick++)UpdateComic(.02f);
            CheckComic(g.time==time&&g.sceneTime==scene&&g.p.x==x&&g.p.y==y&&JsonUtility.ToJson(g.r)==state,"Frozen simulation "+id);
        }
        CheckComic(!ComicActive&&mode=="game"&&g.page==result,"Return from "+name);
        yield return Snap(name+"-return",false);
        Debug.Log("COMIC PASS "+name+" pages="+panels.Length+" held="+g.r.Count+" result="+g.page);
    }

    IEnumerator EndingStripCheck(string name,bool share){
        string state=JsonUtility.ToJson(g.r);
        int count=share?6:4;
        CheckComic(finale?.Length==count&&finaleShared==share,"Ending panel count");
        string[] keys=share?new[]{"c1-2","c1-3","c2-1","c2-4","c3-1","Bloom"}:
                            new[]{"b1-3","b2-1","b2-2","LookUp"};
        for(int i=0;i<count;i++){
            var c=finale[i];
            CheckComic(c.key==keys[i]&&c.art&&c.sweep.Length==16&&c.sweep[0]&&c.sweep[15],"Layer "+c.key);
            if(!string.IsNullOrEmpty(c.caption))CheckComic(c.en.sprite&&c.zh.sprite,"Bilingual "+c.key);
            CheckComic(i==0?c.delay==0:c.delay>finale[i-1].delay,"Panel order "+i);
        }
        endingAge=finale[1].delay+.25f;
        yield return Snap(name+"-lighting",false);
        ComicButtonCheck(KeyCode.Space);
        CheckComic(endingAge>=finale[count-1].delay+.54f,"Reveal full result");
        yield return Snap(name+"-result-zh",false);
        english=true;yield return Snap(name+"-result-en",false);english=false;
        MenuKey(KeyCode.Space);
        CheckComic(endingAge==0,"Replay panels");
        lowFX=true;yield return Snap(name+"-reduced",false);lowFX=false;
        ComicButtonCheck(KeyCode.V);
        CheckComic(ComicActive&&moonChapter==(share?2:1)&&comicPage==0&&comicPanel==0,"Replay book");
        ComicButtonCheck(KeyCode.Alpha2);UpdateComic(.8f);
        CheckComic(comicPage==1&&comicPaused&&PageComplete,"Clickable page number");
        ComicButtonCheck(KeyCode.Space);
        CheckComic(!comicPaused&&!comicReview&&comicPanel==0,"Resume from full page");
        ComicButtonCheck(KeyCode.Escape);
        CheckComic(!ComicActive&&g.page==(share?Page.Share:Page.Gift)&&
            JsonUtility.ToJson(g.r)==state&&ReadRun()==null,"Replay does not re-award or save");
    }

    // Start just after victory. Exercise the real eight-shard gate, confirmation and core timer.
    void ComicVictoryCheck(int level){
        StartRun(new Run{level=level,unlocked=level-1,mask=(1<<(2*level-2))-1,seed=7910},false);
        Save();
        CheckEntry();
        g.Load(true);
        g.token=level==4;
        g.b.won=true;
        g.Tick(default);
        g.r.mask=255;
        g.r.unlocked=4;
        g.p.Place(g.RewardX,0,Motor.Ground(g.tiles,g.RewardX,0));
        g.Reward(true);
        CheckComic(!ComicActive&&g.r.Count==8,"Before commitment");
        if(level==4){
            CheckComic(g.page==Page.Branch,"Branch");
            ComicButtonCheck(KeyCode.E,1);
            CheckComic(g.page==Page.Confirm&&!ComicActive,"First confirmation");
            ComicButtonCheck(KeyCode.E,0);
            CheckComic(g.page==Page.Branch&&g.r.Count==8&&!ComicActive&&ReadRun()!=null,"Cancel entrust");
            ComicButtonCheck(KeyCode.E,1);
            CheckComic(g.page==Page.Confirm&&!ComicActive,"Second confirmation");
            ComicButtonCheck(KeyCode.E,1);
            CheckComic(g.page==Page.Gift&&g.r.Count==0,"Entrusted eight");
        }else{
            CheckComic(!g.CoreReady&&!g.token&&g.ending==0,"No early wake or token");
            for(int i=0;i<Game.CoreOpenTicks-1;i++)g.Tick(default);
            g.Reward(true);
            CheckComic(!g.CoreReady&&!g.token&&g.ending==0,"Still descending");
            g.Tick(default);
            CheckComic(g.CanWakeCore&&!g.token&&g.ending==0,"Ready at center");
            g.Tick(new Keys{use=true});
            CheckComic(g.ending>0&&g.page==Page.Play&&!g.token,"Direct core awakening");
            for(int i=0;i<90;i++)g.Tick(default);
            CheckComic(!ComicActive&&g.ending>0&&g.r.Count==8,"Core timer pending");
            for(int i=0;i<20&&g.page==Page.Play;i++)g.Tick(default);
            CheckComic(g.page==Page.Share&&g.r.Count==9,"Shared nine");
        }
        CheckComic(ComicActive&&resume==null&&!File.Exists(savePath)&&!File.Exists(savePath+".bak"),"Retired ending save");
    }

    IEnumerator ComicScenarios(){
        yield return null;
        int language=PlayerPrefs.GetInt("en",-1);
        CheckComic(mode=="menu"&&!ComicActive,"Menu");
        MenuKey(KeyCode.E);
        CheckEntry();
        yield return ComicPagesCheck("01-opening",Page.Play,4,4);
        CheckEntry();
        g.Tick(default);
        CheckComic(g.time>0,"Playable market");
        Switch("menu");
        ComicButtonCheck(KeyCode.E,1);
        CheckComic(mode=="game"&&!ComicActive&&g.r.seed==replaySeed,"Continue without intro");
        Switch("menu");
        MenuKey(KeyCode.E);
        CheckComic(mode=="resumeConfirm"&&!ComicActive,"Replace prompt");
        replaySeed++;
        ComicButtonCheck(KeyCode.E,1);
        CheckComic(ComicActive&&g.r.seed==replaySeed,"Replace and restart");
        CheckEntry();
        UpdateComic(.55f);
        ComicInputCheck(KeyCode.E);
        CheckComic(comicPanel==1,"Manual advance");
        UpdateComic(.55f);
        ComicInputCheck(KeyCode.RightArrow);
        CheckComic(comicPanel==2,"Right arrow");
        ComicInputCheck(KeyCode.V);
        CheckComic(comicPanel==3&&comicPaused,"Reveal and hold");
        ComicButtonCheck(KeyCode.RightArrow);
        UpdateComic(.8f);
        CheckComic(comicPage==1&&comicPaused&&PageComplete,"Next full page");
        ComicButtonCheck(KeyCode.LeftArrow);
        UpdateComic(.8f);
        CheckComic(comicPage==0&&comicPaused&&PageComplete,"Previous full page");
        ComicButtonCheck(KeyCode.Escape);
        CheckComic(!ComicActive&&g.page==Page.Play&&mode=="game","Skip intro");
        CheckEntry();
        ComicVictoryCheck(4);
        yield return ComicPagesCheck("04-entrust",Page.Gift,3,4);
        yield return EndingStripCheck("04-entrust",false);
        MenuKey(KeyCode.E);
        CheckComic(mode=="menu"&&!ComicActive,"Return from gift");
        ComicVictoryCheck(5);
        yield return ComicPagesCheck("05-share",Page.Share,4,4,3);
        yield return EndingStripCheck("05-share",true);
        MenuKey(KeyCode.E);
        CheckComic(mode=="menu"&&!ComicActive,"Return from share");
        foreach(int level in new[]{4,5}){
            ComicVictoryCheck(level);
            UpdateComic(.5f);
            ComicButtonCheck(KeyCode.Escape);
            CheckComic(!ComicActive&&mode=="game"&&g.page==(level==4?Page.Gift:Page.Share)&&g.r.Count==(level==4?0:9),"Skip to results");
            MenuKey(KeyCode.E);
        }
        CheckComic(PlayerPrefs.GetInt("en",-1)==language,"Player language unchanged");
    }
}
}
#endif
