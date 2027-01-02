using System;
using System.IO;
using System.Linq;
using UnityEngine;
using U=UnityEngine;
namespace Paws {
[DefaultExecutionOrder(-20)]
public sealed partial class Adventure:MonoBehaviour {
    Game g;
    Atlas atlas;
    WorldView world;
    string mode="menu",previous="",notice="";
    bool mute,lowFX,details,english,sandbox,purchase;
    int selection,goal,levelVersion=-1;
    float accumulator,noticeTime,dealFlash;
    string savePath;
    Run resume;
    Keys held;
    bool waitForClawRelease;
    const string Name="FivePaws-v1";
    public int preview=-1;
    public TextAsset source;
    void Awake(){
        Application.targetFrameRate=60;Application.runInBackground=true;
        QualitySettings.vSyncCount=0;
        gameObject.AddComponent<AudioListener>();
        world=gameObject.AddComponent<WorldView>();
        atlas=JsonUtility.FromJson<Atlas>((source?source:Resources.Load<TextAsset>("Routes")).text);
        foreach(var cam in GetComponentsInChildren<Camera>(true))if(cam.CompareTag("EditorOnly"))cam.enabled=false;
        var edited=GetComponentInChildren<StageLayout>(true);
        for(int i=0;i<atlas.maps.Length;i++){
            var layout=edited&&edited.index==i?edited:StageLayout.Template(i);
            if(layout)layout.Read(atlas.maps[i]);
        }
        if(edited){edited.gameObject.SetActive(false);world.inScene=edited;}
        savePath=Path.Combine(Application.persistentDataPath,Name+".json");
        mute=PlayerPrefs.GetInt("sound",1)==0;lowFX=PlayerPrefs.GetInt("lights",1)==0;
        world.impactShake=PlayerPrefs.GetInt("impactShake",1)!=0;
        audioMuted=mute;
        english=PlayerPrefs.GetInt("en",1)==1;
        g=new Game(atlas,new Run());
#if UNITY_EDITOR
        if(preview>=0){
            sandbox=true;int l=1+preview/2;
            StartRun(new Run{level=l,unlocked=l-1,mask=(1<<(l*2-2))-1,seed=1123},false);
            if(preview%2==1){if(l<5)g.r.mask|=1<<(l*2-2);g.Load(true);}
            else BeginPractice();
        }
#endif
#if PAWS_REPLAY
        InitReplay();
        InitWearProbe();
#endif
        if(!sandbox)resume=ReadRun();
#if !PAWS_REPLAY
        if(!sandbox){
            awardBook.Restore(new AwardPreferences(),resume);
            awardBook.granted=QueueAward;
        }
#endif
        world.Draw(g,true,!lowFX,mode=="menu");PaintUI();
    }
    Run ReadRun(){
        foreach(var file in new[]{savePath,savePath+".bak"}){
            try{if(File.Exists(file)){
                var r=JsonUtility.FromJson<Run>(File.ReadAllText(file));
                // JsonUtility can turn an empty object into a default Run.
                // A real checkpoint always has a generated seed.
                if(r!=null&&r.seed!=0&&r.Valid&&(sandbox||PlayerPrefs.GetInt("closed")!=r.seed))return r;
            }}catch(Exception e){Debug.LogWarning(e.Message);}
        }
        return null;
    }
    void Save(){
        if(g.IsPractice||sandbox&&!replaying||!g.r.Valid)return;
        try{
            var tmp=savePath+".tmp";
            File.WriteAllText(tmp,JsonUtility.ToJson(g.r));
            if(!JsonUtility.FromJson<Run>(File.ReadAllText(tmp)).Valid)throw new Exception("invalid checkpoint");
            if(File.Exists(savePath))File.Replace(tmp,savePath,savePath+".bak");
            else File.Move(tmp,savePath);
            resume=ReadRun();
        }catch(Exception e){Alert(Tr("入口存档失败","Could not save the checkpoint."));Debug.LogWarning(e);}
    }
    void Retire(){
        if(sandbox&&!replaying)return;
        if(!sandbox){PlayerPrefs.SetInt("closed",g.r.seed);PlayerPrefs.Save();}resume=null;
        try{
            foreach(var f in new[]{savePath,savePath+".bak"})if(File.Exists(f))File.Delete(f);
        }catch(Exception e){Debug.LogWarning(e);}
    }
    void StartRun(Run run,bool fresh){
        g=new Game(atlas,run){ShowGateTravel=!replaying};
        g.sound=Play;g.retire=RetireWithStory;g.save=Save;
        if(!sandbox&&!replaying)g.AttachAwards(awardBook,fresh);
        StopVoices(sceneVoices);lastSound.Clear();ResetSound();
        Switch("game");details=false;levelVersion=-1;held=default;
        if(fresh)Save();
        if(!sandbox&&!replaying)BeginPractice();
    }
    void Begin(bool opening=true){
        if(resume!=null&&!sandbox){g.r.seed=resume.seed;Retire();}
        int seed=U.Random.Range(1,2000000000);
#if PAWS_REPLAY
        if(replaying)seed=replaySeed;
#endif
        StartRun(new Run{seed=seed},true);
        if(opening)StartComic(0);
    }
    void Switch(string next){
        CancelScope();previous=mode;mode=next;selection=goal=0;noticeTime=dealFlash=0;purchase=false;accumulator=0;held=default;
        if(next=="awards")ResetAwardPanel();
    }
    void Alert(string s){notice=s;noticeTime=2;}
    bool Down(KeyCode k){
#if PAWS_REPLAY
        if(replaying)return replayKey==k;
#endif
        return pointerKey==k||Input.GetKeyDown(k);
    }
    bool Click=>Down(KeyCode.E)||Down(KeyCode.Return)||Down(KeyCode.KeypadEnter);
    int Vert=>Down(KeyCode.DownArrow)||Down(KeyCode.S)?1:Down(KeyCode.UpArrow)||Down(KeyCode.W)?-1:0;
    int Horiz=>Down(KeyCode.RightArrow)||Down(KeyCode.D)?1:Down(KeyCode.LeftArrow)||Down(KeyCode.A)?-1:0;
    bool replaying;
    void Update(){
        noticeTime-=Time.unscaledDeltaTime;
        dealFlash=Mathf.Max(0,dealFlash-Time.unscaledDeltaTime);
#if PAWS_REPLAY
        if(replaying){
            try{if(ComicActive)ReplayComic();else AdvanceReplay();}catch(Exception e){Debug.LogException(e);Application.Quit(4);}
            return;
        }
#endif
        var oldHover=hoverId;
        ReadPointer();
        if(hoverId!=null&&hoverId!=oldHover&&pointerKey==KeyCode.None)Play("选中");
        if(Down(KeyCode.F11))Screen.fullScreen=!Screen.fullScreen;
        if(ComicActive){UpdateComic(Mathf.Min(.12f,Time.unscaledDeltaTime));RenderWorld();return;}
        if(Down(KeyCode.L))Language();
        if(mode=="game"&&g.page==Page.Play&&HandleEntrance()){
            RenderWorld();return;
        }
        if(mode=="route"){if(Down(KeyCode.M)||Down(KeyCode.Escape)||Click){Play("选中");Switch("game");}}
        else if(mode!="game")MenuInput();
        else if(g.page!=Page.Play)PageInput();
        else if(Down(KeyCode.M)&&g.b==null&&!g.Crossing&&!g.RidingPipe){Play("选中");Switch("route");}
        else if(Down(KeyCode.Escape)&&g.ending<=0){Play("选中");Switch("pause");}
        else if(ReadScope()){RenderWorld();return;}
        else{
            if(Down(KeyCode.T))details=!details;
            held.dx=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
            held.up=Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow);
            held.dy=held.up?1:(Input.GetKey(KeyCode.DownArrow)||(g.L==2&&g.p.vine!=null||g.IsPractice&&g.L==4&&g.glide>0)&&Input.GetKey(KeyCode.S))?-1:0;
            held.drop|=Down(KeyCode.S);held.jump|=Down(KeyCode.Space);held.roll|=Down(KeyCode.LeftShift)||Down(KeyCode.RightShift);
            bool clawHeld=Input.GetKey(KeyCode.J);
            if(!clawHeld)waitForClawRelease=false;
            held.claw|=clawHeld&&!waitForClawRelease;held.push|=Down(KeyCode.K);
            for(int i=1;i<=4;i++)if(Down(KeyCode.Alpha0+i))held.skill=i;
            held.super|=Down(KeyCode.F);held.use|=Down(KeyCode.E);held.shop|=Down(KeyCode.B);held.gate|=Down(KeyCode.G);
            accumulator+=Mathf.Min(.12f,Time.unscaledDeltaTime);
            while(accumulator>=.02f&&g.page==Page.Play){
                accumulator-=.02f;
                var key=held;
                held=new Keys{dx=key.dx,dy=key.dy,up=key.up,claw=clawHeld&&!waitForClawRelease};
                bool crossing=g.Crossing||g.RidingPipe;
                if(g.IsPractice){
                    if(g.StepPractice(key)){EndPractice();break;}
                }else g.Tick(key);
                SampleSound();
                if(g.Introducing){
                    held=default;accumulator=0;SampleEntranceAudio();break;
                }
                if(crossing||g.Crossing||g.RidingPipe)held=default;
                if(g.page!=Page.Play){
                    selection=g.browsing!=null?g.browsing.slot+3:g.page==Page.Store&&g.Closest()?.a.stop=="end"?3:0;
                    purchase=false;goal=0;held=default;accumulator=0;
                }
            }
        }
        RenderWorld();
    }
    void RenderWorld(){
        SyncSound();
        world.EntranceEnglish=english;
        world.Draw(g,levelVersion!=g.version,!lowFX,mode=="menu");levelVersion=g.version;PaintUI();
    }
    void Language(){
        english=!english;
        noticeTime=0;
        if(sandbox)return;
        PlayerPrefs.SetInt("en",english?1:0);
        PlayerPrefs.Save();
    }
    void MenuInput(){
        bool esc=Down(KeyCode.Escape);
        if(mode=="awards"){AwardInput();return;}
        if(mode=="controls"){
            if(esc||Click){Play("选中");Switch(previous=="pause"?"pause":"menu");}return;
        }
        int n=mode=="pause"?8:mode=="menu"?5:2;
        if(Vert!=0||Horiz!=0){
            selection=(selection+Vert+Horiz+n)%n;Play("选中");
        }
        if(esc){if(mode!="menu")Play("选中");if(mode=="resumeConfirm")Switch("menu");else if(mode=="giveup")Switch("pause");else if(mode=="pause")Switch("game");return;}
        if(!Click)return;
        Play("选中");
        if(mode=="resumeConfirm"){if(selection==1)Begin();else Switch("menu");return;}
        if(mode=="giveup"){if(selection==1){Retire();Switch("menu");}else Switch("pause");return;}
        if(mode=="menu"){
            switch(selection){
                case 0:if(resume!=null)Switch("resumeConfirm");else Begin();break;
                case 1:if(resume!=null)StartRun(JsonUtility.FromJson<Run>(JsonUtility.ToJson(resume)),false);else Alert(Tr("没有可用存档","No checkpoint"));break;
                case 2:Switch("controls");break;
                case 3:Switch("awards");break;
                case 4:Application.Quit();break;
            }
        }else if(mode=="pause"){
            switch(selection){
                case 0:Switch("game");break;
                case 1:Switch("controls");break;
                case 2:Language();break;
                case 3:ToggleSound();break;
                case 4:lowFX=!lowFX;PlayerPrefs.SetInt("lights",lowFX?0:1);PlayerPrefs.Save();break;
                case 5:
                    world.impactShake=!world.impactShake;
                    if(!sandbox){PlayerPrefs.SetInt("impactShake",world.impactShake?1:0);PlayerPrefs.Save();}
                    break;
                case 6:Switch("menu");break;
                case 7:Switch("giveup");break;
            }
        }
    }
    void CloseStore(){
        g.store=heardStore=null;g.browsing=null;g.page=Page.Play;
        purchase=false;goal=selection=0;noticeTime=dealFlash=accumulator=0;
        held=default;pointerKey=KeyCode.None;pressedId=hoverId=null;
        waitForClawRelease=!replaying&&Input.GetKey(KeyCode.J);
        g.ClearShopInput();
    }
    void DealSound(bool free){
        g.Fx(selection<3?"heal":"equip",g.p.x,g.p.y+.4f);
        dealFlash=.7f;
        if(!free)Play("购买成功");
        Emit(selection<3?"回复":"装备穿戴",free?.48f:.36f,ui:true);
    }
    void SelectGoods(int item){
        if(purchase||g.store.free||item<0||item>=6)return;
        selection=item;
        if(item<3)goal=0;
        dealFlash=noticeTime=0;
    }
    void StoreInput(){
        var s=g.store;
        if(Down(KeyCode.Escape)){
            Play("选中");
            if(purchase){purchase=false;noticeTime=0;}else CloseStore();
            return;
        }
        if(!purchase&&!s.free){
            if(Down(KeyCode.R)){
                if(s.Refresh()){Alert(Tr("已刷新","Stock refreshed"));Play("购买成功");goal=0;dealFlash=0;}
                else {Play("不可购买");Alert(s.rolls>=2?Tr("刷新次数已用完","No restocks left"):Tr("余额不足","Not enough coins"));}
                return;
            }
            if(Down(KeyCode.Tab)){
                if(s.special){Alert(ShopReason(Store.Refusal.Used));return;}
                bool reverse=pointerKey!=KeyCode.Tab&&!replaying&&(Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift));
                CycleSet(reverse);Play("选中");return;
            }
            int row=Vert,col=Horiz;
            if(row!=0||col!=0){
                int before=selection;
                SelectGoods((col==0?selection/3:col>0?1:0)*3+(selection%3+row+3)%3);
                if(before!=selection)Play("选中");
                return;
            }
        }
        if(!Click)return;
        var problem=s.Check(selection,goal);
        if(problem!=Store.Refusal.None){
            purchase=false;Play("不可购买");Alert(ShopReason(problem));return;
        }
        if(!purchase){purchase=true;noticeTime=0;Play("选中");return;}
        purchase=false;
        if(!g.Purchase(selection,goal)){Play("不可购买");Alert(ShopReason(s.Check(selection,goal)));return;}
        DealSound(s.free);goal=0;
        if(g.browsing!=null){g.browsing.taken=true;CloseStore();}
        Alert(s.free?Tr("已换装","Gear equipped"):Tr("购买成功","Purchase complete"));
    }
    void CycleSet(bool reverse){
        SelectGoods(3+selection%3);
        goal=(goal+(reverse?5:1))%6;
    }
    void PageInput(){
        if(MoonEndingInput())return;
        if(g.page==Page.Guide){GuideInput();return;}
        if(g.page==Page.Store){StoreInput();return;}
        if(g.page!=Page.Result&&g.page!=Page.Share&&g.page!=Page.Gift&&(Vert!=0||Horiz!=0)){selection=1-selection;Play("选中");}
        if(Down(KeyCode.Escape)){
            if(g.page==Page.Confirm||g.page==Page.Branch||g.page==Page.Lost)Play("选中");
            if(g.page==Page.Confirm){g.page=Page.Branch;selection=0;}
            else if(g.page==Page.Branch)g.page=Page.Play;
            else if(g.page==Page.Lost)Switch("menu");
            return;
        }
        if(!Click)return;
        if(g.page!=Page.Confirm||selection!=1)Play("选中");
        switch(g.page){
            case Page.Result:
                g.Next();details=false;
                if(g.page==Page.Play&&g.b==null&&!replaying)BeginPractice();
                break;
            case Page.Branch:if(selection==0){g.wormhole=true;g.page=Page.Play;}else g.page=Page.Confirm;break;
            case Page.Confirm:if(selection==1){g.Finish(false);Play("交托");}else g.page=Page.Branch;break;
            case Page.Lost:if(selection==0)Begin(false);else Switch("menu");break;
            case Page.Gift:case Page.Share:Switch("menu");break;
        }
        selection=0;held=default;
    }
}
}
