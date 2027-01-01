using System.Collections.Generic;
using UnityEngine;

namespace Paws {
public sealed partial class Adventure {
    // The menu can keep playing while the voices for the frozen scene are paused.
    // Sources belong to this Adventure only. Never touch the global listener volume.
    readonly AudioSource[] sceneVoices=new AudioSource[10],uiVoices=new AudioSource[3];
    readonly Dictionary<string,float> lastSound=new Dictionary<string,float>();
    bool audioMuted,worldPaused,demoPaused,audioMenu;
#if PAWS_REPLAY
    internal System.Action<string> soundProbe;
#endif
    void Play(string key){
        if(key=="管道"&&g!=null&&g.RidingPipe)return;
        switch(key){
            case "敌人败退":RequestMeow(DefeatKind.Normal);break;
            case "精英败退":RequestMeow(DefeatKind.Elite);break;
            case "首领败退":RequestMeow(DefeatKind.Boss);break;
            case "地形击败":Emit(key,.42f);RequestMeow(DefeatKind.Normal);break;
            case "选中":Emit(key,.33f,ui:true);break;
            case "购买成功":case "不可购买":Emit(key,.40f,ui:true);break;
            case "对话":Emit(key,.55f,ui:true);break;
            case "发现目标":Emit(key,.85f);break;
            case "通用预警":case "锁定方向":case "弹体消散":
            case "轻击_01":case "轻击_02":case "鱼干币":Emit(key,.29f);break;
            case "铃铛引诱":case "能量满格":case "共享":case "坠崖":Emit(key,.55f);break;
            default:Emit(key,.42f);break;
        }
    }
    void Emit(string key,float volume,float pan=0,bool ui=false){
        if(key=="变身")key="超级变身";
#if PAWS_REPLAY
        // A replay can run hundreds of simulation steps in a single render frame.
        // Verify resources at the event boundary without playing or throttling them.
        if(soundProbe!=null){if(Art.Sound(key))soundProbe(key);return;}
#endif
        if(replaying||mute||(!ui&&worldPaused))return;
        float now=Time.unscaledTime;
        // Each enemy gates its own discovery. Don't mute or restart another enemy's cue.
        bool discovery=key=="发现目标";
        float gap=key=="通用预警"?.21f:
            key=="鱼干币"||key=="弹体消散"||key=="锁定方向"?.12f:.055f;
        if(!discovery&&lastSound.TryGetValue(key,out float last)&&now-last<gap)return;
        var clip=Art.Sound(key);
        if(!clip)return;
        var bank=ui?uiVoices:sceneVoices;
        AudioSource voice=null;
        for(int i=0;i<bank.Length;i++){
            if(!bank[i]){
                if(voice&&!voice.isPlaying)break;
                bank[i]=gameObject.AddComponent<AudioSource>();bank[i].playOnAwake=false;
            }
            var v=bank[i];
            if(v.clip==clip){
                if(!discovery||!v.isPlaying){voice=v;break;}
                volume*=.55f; // Leave headroom for simultaneous locks.
            }
            if(!v.isPlaying||!voice||(voice.isPlaying&&v.volume<voice.volume))voice=v;
        }
        if(voice.isPlaying&&voice.clip!=clip&&voice.volume>volume)return;
        voice.Stop();
        voice.clip=clip;voice.volume=volume;voice.panStereo=pan;
        voice.Play();lastSound[key]=now;
    }
    static void StopVoices(AudioSource[] bank){
        foreach(var v in bank)if(v)v.Stop();
    }
    // The five stages share one scene. Boss rooms keep the current track.
    static readonly string[] musicTracks={
        "01_鱼灯照夜","02_树梢上的曼波","03_生锈的发条","04_午夜猫步","05_九命星轨"
    };
    AudioSource music;
    int musicLevel;
    bool musicPaused;
    void SyncMusic(bool hold){
        if(hold){
            if(music&&!musicPaused){music.Pause();musicPaused=true;}
            return;
        }
        bool title=mode=="menu"||mode=="resumeConfirm"||mode=="awards"||
            mode=="controls"&&previous=="menu";
        int level=title?1:g.L;
        if(musicLevel==level&&music){
            if(musicPaused){music.UnPause();musicPaused=false;}
            return;
        }
        if(!music){
            music=gameObject.AddComponent<AudioSource>();
            music.playOnAwake=false;
            music.loop=true;
            music.spatialBlend=0;
            music.volume=.20f;
        }
        musicLevel=level;
        musicPaused=false;
        music.Stop();
        var path="Music/"+musicTracks[level-1];
        music.clip=Resources.Load<AudioClip>(path);
        if(music.clip)music.Play();
        else Debug.LogError("Missing level music: "+path);
    }
    void SetWorldPause(bool hold){demoPaused=hold;SyncSound();}
    void SyncSound(){
        bool silent=mute||replaying;
        if(silent!=audioMuted){
            audioMuted=silent;
            if(silent){
                ResetPipeSound();
                StopMeows();
                StopVoices(sceneVoices);StopVoices(uiVoices);lastSound.Clear();
            }else Play("选中");
        }
        if(mode=="menu"){
            if(!audioMenu){ResetPipeSound();StopVoices(sceneVoices);StopMeows();}
            SyncMusic(silent);
            audioMenu=true;worldPaused=false;return;
        }
        audioMenu=false;
        bool paused=demoPaused||mode=="pause"||mode=="route"||mode=="giveup"||
            mode=="controls"&&previous=="pause"||mode=="game"&&(g.page==Page.Store||g.page==Page.Guide);
        SyncMusic(silent||paused);
        if(!silent){SyncPipeSound(paused);SyncMeows(paused);}
        if(paused!=worldPaused){
            worldPaused=paused;
            foreach(var v in sceneVoices)if(v){
                if(paused)v.Pause();else v.UnPause();
            }
        }
    }

    static readonly string[,] steps={
        {"木栈桥_01","木栈桥_02","木栈桥_03"},{"林叶_01","林叶_02","林叶_03"},
        {"钢板_01","钢板_02","钢板_03"},{"玻璃_01","玻璃_02","玻璃_03"},
        {"星晶_01","星晶_02","星晶_03"}
    };
    Map soundMap;
    Battle soundBattle;
    Node heldVine;
    Store heardStore;
    bool hadPower,hadWings,palmDown,fullEnergy,exitOpen,trial,shared;
    int cooling,foot;
    float lastFootX,stride;
    readonly Dictionary<Device,int> deviceState=new Dictionary<Device,int>();
    int Cooling(){
        int mask=0;
        for(int i=0;i<g.r.unlocked&&i<4;i++)if(g.r.cd[i]>0)mask|=1<<i;
        return mask;
    }
    void ResetSound(){
        ResetPipeSound();
        if(!mute&&!replaying&&g.pipes.Count>0)LoadPipeSound();
        PrepareMeows();
        StopMeows();
        wuShieldSound=false;
        if(soundMap!=null&&soundMap!=g.map){
            // The gate plays its entry sound immediately before Game.Load.
            foreach(var v in sceneVoices)if(v&&v.isPlaying&&v.clip!=Art.Sound("传送门"))v.Stop();
        }
        soundMap=g.map;soundBattle=g.b;
        heldVine=null;heardStore=null;stride=0;lastFootX=g.p.x;
        hadPower=g.r.power>0;hadWings=palmDown=trial=shared=false;
        cooling=Cooling();fullEnergy=g.r.energy>=100;exitOpen=g.Ready;
        deviceState.Clear();
        battleStep=null;marksHeard=0;locksHeard=0;
    }
    // Read each 20 ms simulation step, including intermediate ticks on a slow frame.
    // Snapshot changes are observed even while muted, so unmuting cannot replay old cues.
    void SampleSound(){
        if(soundMap!=g.map||soundBattle!=g.b)ResetSound();
        SamplePipeSound();
        // Cabin patterns freeze during transit. Do not retrigger a fixed warning beat.
        if(g.RidingPipe&&g.b!=null)return;
        var p=g.p;var r=g.r;
        bool practicing=g.trialTime>0,powered=r.power>0,full=r.energy>=100;
        int cd=Cooling();
        if(!trial&&!practicing){
            if(hadPower&&!powered)Play("超级结束");
            if(full&&!fullEnergy)Play("能量满格");
            if(hadPower==powered&&(cooling&~cd)!=0){
                for(int i=0;i<4;i++)if(((cooling&~cd)&(1<<i))!=0&&r.energy>=r.Cost(i)){
                    Emit("技能就绪",.38f);break;
                }
            }
        }
        trial=practicing;hadPower=powered;fullEnergy=full;cooling=cd;
        if(p.vine!=null&&p.vine!=heldVine)Play("抓藤");
        heldVine=p.vine;
        if(hadWings&&g.glide<=0)Play("收翼");
        hadWings=g.glide>0;
        bool slam=g.act=="slam"&&g.actTime>=.25f;
        if(slam&&!palmDown)Play("老吴撼地掌");
        palmDown=slam;
        float dx=Mathf.Abs(p.x-lastFootX);lastFootX=p.x;
        if(p.floor==null||p.Landed||p.landing>0||g.act!=""||g.stun>0||g.transit!=null||
            g.ending>0||dx<.01f||dx>.2f)stride=0;
        else if((stride+=dx)>=1f){
            stride-=1;Emit(steps[g.L-1,foot],.21f);foot=(foot+1)%3;
        }
        if(g.page==Page.Store&&g.store!=heardStore)Play(g.store.free?"选中":"对话");
        heardStore=g.store;
        if(g.page==Page.Share&&!shared)Play("共享");
        shared=g.page==Page.Share;
        if(g.b==null){
            bool ready=g.Ready;
            if(ready&&!exitOpen)Play("出口解锁");
            exitOpen=ready;
            DeviceSounds();
        }else if(!g.won){
            if(g.L==5&&g.devices.Count>0)DeviceSounds();
            BattleSounds(g.b);
        }
    }

    static string TrapSound(string key){
        switch(key){
            case "spikes":return "尖刺弹出";
            case "steam":return "蒸汽喷出";
            case "press":return "压板落下";
            case "gear":return "齿轮滚动";
            case "electric":return "电板通电";
            case "laser":return "激光发射";
            case "pulse":return "引力闭合";
            default:return null;
        }
    }
    void DeviceSounds(){
        foreach(var d in g.devices){
            int phase;
            if(d.Period>0&&d.awake)phase=d.phase;
            else if(d.key=="barrel"&&d.on)phase=d.phase;
            else if(d.key=="box"&&d.used)phase=2;
            else continue;
            deviceState.TryGetValue(d,out int old);
            if(old==phase)continue;
            deviceState[d]=phase;
            float x=d.x-g.p.x,y=d.y-g.p.y;
            if(Mathf.Abs(x)>9||Mathf.Abs(y)>6)continue;
            string key=null;
            if(d.key=="barrel"){if(phase==2)key="吊桶松绳";}
            else if(d.key=="box")key="重击";
            else if(phase==1)key=d.key=="laser"?"激光预警":"通用预警";
            else if(phase==2)key=TrapSound(d.key);
            else if(phase==3&&d.key=="laser")key="激光复位";
            if(key!=null){
                float near=1-Mathf.Clamp01(Mathf.Sqrt(x*x+y*y)/11);
                Emit(key,(phase==1?.22f:.32f)*(.35f+.65f*near),x*.055f);
            }
        }
    }

    // Marks also expose attacks that start and end within the same boss state.
    [System.Flags]
    enum MarkSound {
        Lock=1,Shot=2,Warn=4,Feather=8,Bell=16,BusyBell=32,Pad=64,Bucket=128,Fall=256,
        Impact=512,BeamWarn=1024,Beam=2048,Bridge=4096,Star1=8192,Star2=16384,
        Wave=32768,Breath=65536,Crush=131072,FlyBy=262144,
        Fuse=1048576,Blast=2097152
    }
    string battleStep;
    MarkSound marksHeard;
    int locksHeard;
    float bucketY;
    // Inspect each fixed step so a slow rendering frame cannot skip a lock or discharge.
    void NeonSounds(Battle b){
        var state=b.NeonState;
        int frame=b.NeonFrame;
        if(state!=battleStep){
            if(state=="Shift")Play("转阶段");
            if(state=="Breath"||state=="Aim")Play("通用预警");
            if(state=="Breath"&&b.second)Emit("掌心蓄力",.26f);
            if(state=="Ready"&&battleStep!="Breath")Emit("技能就绪",.34f);
            if(state=="Recover"&&battleStep=="Leap")Play("圆身跳压");
            if(state=="Open"&&b.second)Emit("重击",.44f,b.x*.05f);
            battleStep=state;
        }
        if(state=="Breath"){
            if(!b.second&&frame==40)Play("圆头哈气");
            if(b.second&&frame==25)Emit("锁定方向",.52f,b.BreathDir*.26f);
            if(b.second&&frame==58)Emit("圆头哈气",.58f,b.BreathDir*.30f);
        }
        if(b.PlateFrame==0)Emit("踏钮触发",.36f,b.NeonPlateX(b.LitPlate)*.08f);
        if(state=="Aim"&&frame==Battle.JumpLockFrame)Play("锁定方向");
        if(b.PlateFrame==45)Emit("电板通电",.50f,b.NeonPlateX(b.LitPlate)*.08f);
        for(int i=0;i<2;i++){
            var wind=b.GuardWind(i);
            float pan=Mathf.Clamp(b.NeonShooterX(i)*(.32f/3f),-1,1);
            if(wind==22)Emit("锁定方向",.32f,pan);
        }
        foreach(var shot in b.Waves)if(shot.age==0)Emit("敌方远射",.39f,shot.x*.10f);
    }
    bool wuShieldSound;
    void BattleSounds(Battle b){
        if(b.level==2){
            if(b.WuShield&&!wuShieldSound)Play("技能就绪");
            wuShieldSound=b.WuShield;
        }
        if(b.level==4){NeonSounds(b);return;}
        // Some moves produce a final hit and switch states in a single tick.
        string step=b.step,previousStep=battleStep;
        if(b.level==5&&!b.landed){
            if(b.Beat==0)Emit("通用预警",.35f);
            if(b.Beat==Battle.FireAt)Emit(b.Pattern==0?"敌方远射":b.Pattern==1?"锁定方向":"重击",.52f);
        }
        if(b.level==3){
            if(b.Age==0)Emit("踏钮触发",.34f);
            if(b.Age==15)Emit("蒸汽喷出",.52f);
            if(b.Feather&&b.SteamFrame==20)Play("通用预警");
            if(b.FanWarning&&b.SteamFrame==Battle.FanTell)Emit("掌心蓄力",.20f);
            if(b.FanLive&&b.SteamFrame==Battle.FanLaunch){
                Emit("收翼",.48f);Emit("敌方远射",.4f);
            }
            if(b.Feather&&b.SteamFrame==65)Play("敌方远射");
            if(b.Locked&&b.SteamFrame==12)Emit("展翼俯冲",.28f);
            if(b.Locked&&b.SteamFrame==50)Emit("重击",.34f);
        }
        if(battleStep!=step){
            switch(step){
                case "Shift":Play("转阶段");break;
                case "SteamLock":Emit("锁定方向",.62f);break;
                case "SteamFall":Play("重击");break;
                case "Pounce":case "Sweep":case "VineTell":case "FlyBy":case "Dive":
                case "Leap":case "Breath":case "Rush":case "Stars":case "Low":case "High":
                    Play("通用预警");break;
                case "Jump":Play("长颈探扑");break;
                case "Swipe":case "VineSwipe":case "RushMove":Play("推动");break;
                case "TrackA":case "TrackB":Emit("掌心蓄力",.30f);break;
                case "PalmA":Play("推动");break;
                case "PalmB":case "ImpactHold":Play("老吴撼地掌");break;
                case "Wave":Play("震地气浪");break;
                case "AmbushTell":case "PlungeAim":Play("通用预警");break;
                case "Ambush":Play("重击");break;
                case "Swoop":Play("展翼俯冲");break;
                case "Door":
                    if(b.GateX(b.ActiveCabinIndex)<0)Emit("青菱形舱",.48f,-.5f);
                    else Emit("琥珀圆环舱",.40f,.5f);
                    break;
            }
            battleStep=step;
        }
        if(b.locks>locksHeard)Play("供能锁断开");
        locksHeard=b.locks;
        if(b.energy>0)Emit("回复",.31f);
        MarkSound now=0;
        foreach(var m in b.marks){
            switch(m.kind){
                case "shot":now|=MarkSound.Shot;break;
                case "lit":now|=MarkSound.Fuse;break;
                case "burst":now|=MarkSound.Blast;break;
                case "enemy":
                    if(m.phase==1)now|=MarkSound.Warn;
                    break;
                case "bell":now|=m.phase==3?MarkSound.Bell:MarkSound.BusyBell;break;
                case "pad":if(m.phase==3&&m.text=="踏钮")now|=MarkSound.Pad;break;
                case "bucket":
                    if(m.phase==1){
                        now|=MarkSound.Bucket;
                        if((marksHeard&MarkSound.Bucket)!=0&&m.y<bucketY)now|=MarkSound.Fall;
                    }
                    bucketY=m.y;
                    break;
                case "zone":
                    bool active=m.phase==2;
                    switch(m.text){
                        case "锁定":now|=MarkSound.Lock;break;
                        case "光束":now|=active?MarkSound.Beam:MarkSound.BeamWarn;break;
                        case "电桥":now|=active?MarkSound.Bridge:MarkSound.Warn;break;
                        case "落羽":now|=active?MarkSound.Feather:MarkSound.Warn;break;
                        case "1":if(active)now|=MarkSound.Star1;break;
                        case "2":if(active)now|=MarkSound.Star2;break;
                        default:
                            if(active&&(now&MarkSound.Bucket)!=0)now|=MarkSound.Impact;
                            else if(b.level==3&&step=="FlyBy"&&active)now|=MarkSound.FlyBy;
                            else if(active&&(previousStep=="Low"||previousStep=="High"||previousStep=="Echo"))now|=MarkSound.Wave;
                            break;
                    }
                    break;
            }
        }
        var rising=now&~marksHeard;
        var falling=marksHeard&~now;
        if((rising&MarkSound.Warn)!=0)Play("通用预警");
        if((rising&MarkSound.Fuse)!=0)Play("通用预警");
        if((rising&MarkSound.Blast)!=0)Play("震地气浪");
        if((rising&MarkSound.Lock)!=0)Play("锁定方向");
        if((rising&(MarkSound.Shot|MarkSound.Feather))!=0)Play("敌方远射");
        if((falling&MarkSound.Shot)!=0)Play("弹体消散");
        if((falling&MarkSound.Bell)!=0&&(now&MarkSound.BusyBell)!=0&&(now&MarkSound.Bucket)==0)Play("铃铛引诱");
        if((rising&MarkSound.Pad)!=0)Play("踏钮触发");
        if((rising&MarkSound.Fall)!=0)Play("吊桶松绳");
        if((rising&MarkSound.Impact)!=0)Play("吊桶落下");
        if((rising&MarkSound.BeamWarn)!=0)Play("激光预警");
        if((rising&(MarkSound.Beam|MarkSound.Wave))!=0)Play("飞碟星波");
        if((rising&MarkSound.Bridge)!=0)Play("电板通电");
        if((rising&(MarkSound.Star1|MarkSound.Star2))!=0)Play("双星追点");
        if((rising&MarkSound.Breath)!=0)Play("圆头哈气");
        if((rising&MarkSound.Crush)!=0)Play("圆身跳压");
        if((rising&MarkSound.FlyBy)!=0)Play("展翼俯冲");
        marksHeard=now;
    }
}
}
