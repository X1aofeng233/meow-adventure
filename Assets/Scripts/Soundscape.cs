using System.Collections.Generic;
using UnityEngine;

namespace Paws {
public sealed partial class Adventure {
    // The menu can keep playing while the voices for the frozen scene are paused.
    // Sources belong to this Adventure only. Never touch the global listener volume.
    // Two extra channels let a saturated scene fade its lowest-priority tail.
    const int SceneLimit=10,UiLimit=3;
    readonly AudioSource[] sceneVoices=new AudioSource[SceneLimit+2],uiVoices=new AudioSource[UiLimit+1];
    readonly EchoMixFilter[] sceneMix=new EchoMixFilter[SceneLimit+2],uiMix=new EchoMixFilter[UiLimit+1];
    readonly Dictionary<string,float> lastSound=new Dictionary<string,float>();
    bool audioMuted,worldPaused,demoPaused,audioMenu;
    int soundSequence;
    double scenePulse=-10,musicPulse=-10;
    EchoMixFilter musicMix;
    static readonly string[] entryCues={
        "首领登场_长颈猫","首领登场_老吴猫","首领登场_夜枭","首领登场_圆头猫","首领登场_外星小猫"
    };
    static readonly Dictionary<string,float> echoLevels=new Dictionary<string,float>{
        {"J1_挥爪",.272f},{"J2_挑爪",.284f},{"J3_扑爪",.318f},{"夜市追抓",.16f},
        {"轻击_01",.31f},{"轻击_02",.293f},{"重击",.414f},{"追击",.15f},{"擦击",.148f},{"晶触",.237f},
        {"技能触击",.177f},{"受击",.435f},{"推动",.274f},{"推中",.315f},{"格挡",.337f},{"破绽开放",.386f},
        {"鱼干币",.189f},{"能量满格",.25f},{"发现目标",.325f},{"通用预警",.25f},{"锁定方向",.27f},
        {"轻步跳起",.222f},{"二段跳",.237f},{"落地",.216f},{"闪避",.252f},{"收翼",.192f},
        {"探爪冲刺",.325f},{"掌心蓄力",.30f},{"老吴撼地掌",.408f},{"震地气浪",.301f},{"转阶段",.39f},
        {"超级变身",.372f},{"九命碎片",.33f},{"回复",.29f},{"供能锁断开",.358f},
        {"选中",.236f},{"对话",.23f},{"敌方远射",.265f},{"弹体消散",.199f},{"激光发射",.25f},
        {"蒸汽喷出",.22f},{"尖刺弹出",.235f},{"管道",.236f},{"坠崖",.36f},{"铃铛引诱",.303f}
    };
    // Boss tells reuse the palm sample, but own a separate voice and cooldown.
    // A player slam must neither trigger a warning nor fade an enemy's tell.
    const string BossCharge="首领蓄力";
    static bool WarningCue(string key)=>key=="通用预警"||key=="激光预警"||
        key=="锁定方向"||key=="发现目标"||key=="双星追点"||key==BossCharge;
    static int CueRank(string key,bool step,bool entry){
        if(step)return 1;
        if(entry||WarningCue(key))return 4;
        switch(key){
            case "受击":case "破绽开放":case "供能锁断开":case "转阶段":case "坠崖":return 4;
            case "重击":case "格挡":case "老吴撼地掌":case "推中":case "超级变身":
            case "出口解锁":case "九命碎片":return 3;
            case "鱼干币":case "弹体消散":case "追击":case "技能触击":case "擦击":return 1;
            default:return 2;
        }
    }
    static bool StepCue(string key)=>key.StartsWith("木栈桥_")||key.StartsWith("林叶_")||
        key.StartsWith("钢板_")||key.StartsWith("玻璃_")||key.StartsWith("星晶_");
#if PAWS_REPLAY
    internal System.Action<string> soundProbe;
#endif
    void Play(string key){
        if(key=="管道"&&g!=null&&g.RidingPipe)return;
        switch(key){
            case "waterFall":FallVoice(true);break;
            case "cliffFall":FallVoice(false);break;
            case "waterSplash":WaterImpact();break;
            case "敌人败退":RequestMeow(DefeatKind.Normal);break;
            case "精英败退":RequestMeow(DefeatKind.Elite);break;
            case "首领败退":RequestMeow(DefeatKind.Boss);break;
            case "地形击败":
                // A lesson crate is a prop. The crate cue comes from DeviceSounds.
                if(g!=null&&g.IsPractice&&g.L==2&&g.ForestCrushed)return;
                Emit(key,.42f);RequestMeow(DefeatKind.Normal);break;
            case "购买成功":case "不可购买":case "选中":case "装备穿戴":case "对话":
                Emit(key,.42f,ui:true);break;
            default:Emit(key,.42f);break;
        }
    }
    AudioSource MixSource(string title,out EchoMixFilter filter){
        var child=new GameObject(title);
        child.transform.SetParent(transform,false);
        var source=child.AddComponent<AudioSource>();
        source.playOnAwake=false;source.spatialBlend=0;
        filter=child.AddComponent<EchoMixFilter>();
        return source;
    }
    void FadeCue(string key,float level=0,float seconds=.016f){
        for(int i=0;i<sceneVoices.Length;i++)
            if(sceneVoices[i]&&sceneMix[i].key==key)sceneMix[i].Fade(level,seconds);
    }
    void SetMusicPulse(double at){
        musicPulse=at;
        if(musicMix)musicMix.Pulse(at);
        if(outgoingMix)outgoingMix.Pulse(at);
    }
    // A new Battle owns the entire entrance, including the initial F06 cue.
    // Room, phase, pause and language changes must not restart that cue.
    bool entrancePlaying;
    float entranceClock;
    int entranceStartOrder;
    void FadeEntrance(float seconds){
        for(int i=0;i<sceneVoices.Length;i++){
            var voice=sceneVoices[i];
            var voiceMix=sceneMix[i];
            if(!voice||voiceMix.order<=entranceStartOrder&&voiceMix.key!="传送门")continue;
            if(worldPaused)voice.Stop();
            else if(voice.isPlaying)voiceMix.Fade(0,seconds);
        }
    }
    void EndEntranceAudio(bool skipped){
        if(!entrancePlaying)return;
        entrancePlaying=false;
        FadeEntrance(skipped?.027f:.045f);
        SetMusicPulse(-10);
    }
    // Kept for the standalone audio checks that exercise an immediate skip.
    internal void SkipEntranceSound()=>EndEntranceAudio(true);

    void SampleEntranceAudio(){
        if(!g.Introducing||g.b==null)return;
        if(soundMap!=g.map||soundBattle!=g.b)ResetSound();
        float now=g.IntroTime;
        if(!entrancePlaying||now<=entranceClock)return;
        float hit=g.IntroDuration-1.82f,weak=hit-.91f;
        // The Moonshadow animation uses local time after the 0.72 s door shot.
        // Only play accents at their crossing. A stalled frame must never dump
        // several seconds of old attacks into the mix or repeat them on resume.
        bool At(float at)=>entranceClock<at&&now>=at;
        void Accent(float at,string key,float volume,float pan=0,float pitch=1){
            if(At(at)&&now-at<.15f)Emit(key,volume,pan,pitch:pitch);
        }
        if(now<hit-.17f){
            switch(g.L){
                case 1:
                    Accent(.61f,"长颈探扑",.235f,.17f);
                    Accent(1.015f,"落地",.37f,-.36f);
                    Accent(weak,"木栈桥_02",.32f,-.30f,.76f);
                    Accent(weak+.43f,"木栈桥_03",.29f,.10f);
                    break;
                case 2:
                    Accent(.17f,"林叶_02",.30f,.32f);
                    Accent(.725f,"推动",.23f,-.23f);
                    Accent(weak-.39f,"推中",.25f,.14f);
                    Accent(weak,"格挡",.28f,.51f,1.32f);
                    break;
                case 3:
                    Accent(.495f,"收翼",.19f,-.25f);
                    Accent(.79f,"展翼俯冲",.25f,-.11f);
                    Accent(weak-.085f,"蒸汽喷出",.36f,.32f,1.55f);
                    break;
                case 4:
                    // The left/right headphone check is already in the F06 clip.
                    Accent(.625f,"轻步跳起",.27f);
                    Accent(.97f,"圆身跳压",.275f);
                    Accent(weak,"圆头哈气",.28f,0,1.62f);
                    if(At(weak+.15f))FadeCue("圆头哈气",0,.015f);
                    break;
                case 5:
                    Accent(.70f,"飞碟星波",.26f,.24f);
                    Accent(weak,"星晶_01",.445f,.23f,1.25f);
                    Accent(weak+.095f,"星晶_02",.37f,-.17f);
                    Accent(weak+.19f,"星晶_03",.325f,-.44f,.8f);
                    break;
            }
        }
        // Leave 150 ms of space in the action track, then land a single
        // title impact. The preview's premixed track is never played.
        if(At(hit-.17f))FadeEntrance(.02f);
        if(At(hit)&&now-hit<.32f)Emit("重击",.405f,pitch:entrancePitch[g.L-1]);
        entranceClock=now;
    }
    static readonly float[] entrancePitch={1.04f,.92f,1.16f,.84f,1.08f};
    void EchoResponse(string key,bool entry){
        if(entry||key=="转阶段"||entrancePlaying&&key=="重击")SetMusicPulse(AudioSettings.dspTime);
        if(key=="受击"||WarningCue(key)){
            scenePulse=EchoMixFilter.ScenePulse(scenePulse,AudioSettings.dspTime);
            foreach(var mix in sceneMix)if(mix)mix.Pulse(scenePulse);
        }
        bool cancel=key=="受击"||key=="闪避"||key=="坠崖";
        if(cancel||key=="重击"||key=="格挡"){
            FadeCue("擦击",0,.009f);
            FadeCue("J3_扑爪",cancel?0:.63f,cancel?.024f:.012f);
        }
        if(cancel){
            FadeCue("掌心蓄力",0,.014f);FadeCue("夜枭滑翔");FadeCue("探爪冲刺");FadeCue("圆头哈气");
        }else if(key=="收翼")FadeCue("夜枭滑翔");
    }
    void Emit(string key,float volume,float pan=0,bool ui=false,float pitch=0){
        if(key=="变身")key="超级变身";
        string sample=key==BossCharge?"掌心蓄力":key;
#if PAWS_REPLAY
        if(soundProbe!=null){if(Art.Sound(sample))soundProbe(sample);return;}
#endif
        if(replaying||mute||(!ui&&worldPaused))return;
        if(key=="受击")pan=(g?.HurtSide??0)*.13f;
        if(key=="弹体消散"&&g!=null&&g.HurtAge<.1f)volume*=.55f;
        float now=Time.unscaledTime;
        bool discovery=key=="发现目标",entry=key.StartsWith("首领登场_"),step=StepCue(key);
        float gap=key=="通用预警"?.18f:
            key=="鱼干币"||key=="弹体消散"||key=="锁定方向"?.115f:.05f;
        if(!entry&&!discovery&&lastSound.TryGetValue(key,out float last)&&now-last<gap)return;
        var clip=Art.Sound(sample);
        if(!clip)return;
        bool terrain=key.StartsWith("Falls/",System.StringComparison.Ordinal);
        int rank=terrain?3:CueRank(key,step,entry);
        if(!ui)EchoResponse(key,entry);

        var bank=ui?uiVoices:sceneVoices;
        var mix=ui?uiMix:sceneMix;
        int free=-1,old=-1,fading=-1,count=0;
        float scale=1;
        for(int i=0;i<bank.Length;i++){
            if(!bank[i]||!bank[i].isPlaying){if(free<0)free=i;continue;}
            var m=mix[i];
            if(m.retiring){if(fading<0||m.order<mix[fading].order)fading=i;continue;}
            count++;
            if(discovery&&m.key==key)scale*=.59f;
            if(old<0||m.rank<mix[old].rank||m.rank==mix[old].rank&&m.order<mix[old].order)old=i;
        }
        if(count>=(ui?UiLimit:SceneLimit)){
            if(!ui&&mix[old].rank>rank)return;
            mix[old].Fade(0,.012f);
        }
        if(free<0)free=fading>=0?fading:old;
        if(!bank[free])bank[free]=MixSource(ui?"UI cue":"World cue",out mix[free]);
        var voice=bank[free];
        if(voice.isPlaying)voice.Stop();
        mix[free].StartVoice(key,rank,++soundSequence,false,!ui&&(rank<=2||key=="重击"),scenePulse);
        float gain=echoLevels.TryGetValue(sample,out float value)?value:entry?.375f:step?.156f:.29f;
        if(terrain)gain=key=="Falls/splash"?.345f:.385f;
        if(key=="格挡"&&g!=null&&g.HeavyCount>0&&g.CurrentContacts)gain*=.5f;
        // Preserve the trap distance and pan calculated by the simulation.
        voice.volume=gain*Mathf.Min(volume/.42f,1.3f)*scale;
        voice.clip=clip;voice.priority=170-rank*30;voice.panStereo=Mathf.Clamp(pan,-1,1);
        bool varied=step||key.StartsWith("J")||key.StartsWith("轻击")||key=="落地"||
            key=="推中"||key=="重击"||key=="闪避"||key=="轻步跳起";
        voice.pitch=pitch>0?pitch:varied?1+.026f*Mathf.Sin(soundSequence*2.4f):1;
        if(key=="重击"&&!entry&&g!=null&&g.CurrentContacts&&g.HeavyCount>0&&g.impacts[0].gold&&g.impacts[0].at==g.visualTime)
            voice.pitch*=.97f;
        if(key=="鱼干币")voice.PlayDelayed(.055f);
        else if(terrain&&key!="Falls/splash")voice.PlayDelayed(.01f);
        else voice.Play();
        lastSound[key]=now;
    }
    static void StopVoices(AudioSource[] bank){
        foreach(var v in bank)if(v)v.Stop();
    }
    void SetWorldPause(bool hold){demoPaused=hold;SyncSound();}
    void SyncSound(){
        bool silent=mute||replaying;
        if(silent!=audioMuted){
            audioMuted=silent;
            if(silent){
                ResetPipeSound();SetMusicPulse(-10);scenePulse=-10;
                StopMeows();
                StopVoices(sceneVoices);StopVoices(uiVoices);lastSound.Clear();
            }else Play("选中");
        }
        if(mode=="menu"){
            if(!audioMenu){ResetPipeSound();StopVoices(sceneVoices);StopMeows();SetMusicPulse(-10);scenePulse=-10;}
            SyncMusic(silent);
            audioMenu=true;worldPaused=false;return;
        }
        audioMenu=false;
        bool paused=demoPaused||mode=="pause"||mode=="route"||mode=="giveup"||
            mode=="controls"&&previous=="pause"||mode=="game"&&(g.page==Page.Store||g.page==Page.Guide);
        // A visit to the shop or the guide lowers the score without losing its place.
        SyncMusic(silent||demoPaused||mode=="pause"||mode=="giveup"||mode=="controls"&&previous=="pause");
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
        // Gate crossing creates one Battle. New phases and cabin warps reuse it.
        bool entering=g.b!=null&&g.b!=soundBattle;
        if(soundBattle!=g.b){
            entrancePlaying=entering&&g.Introducing;
            entranceClock=-1;
            entranceStartOrder=soundSequence;
        }
        ResetPipeSound();
        if(!mute&&!replaying&&g.pipes.Count>0)LoadPipeSound();
        PrepareMeows();
        StopMeows();
        wuShieldSound=false;
        if(soundMap!=null&&soundMap!=g.map){
            // The gate plays its entry sound immediately before Game.Load.
            foreach(var v in sceneVoices)if(v&&v.clip!=Art.Sound("传送门"))v.Stop();
            scenePulse=-10;SetMusicPulse(-10);
        }
        soundMap=g.map;soundBattle=g.b;
        heldVine=null;heardStore=null;stride=0;lastFootX=g.p.x;
        hadPower=g.r.power>0;hadWings=palmDown=trial=shared=false;
        cooling=Cooling();fullEnergy=g.r.energy>=100;exitOpen=g.Ready;
        deviceState.Clear();
        battleStep=null;marksHeard=0;locksHeard=0;
        if(entering)Play(entryCues[g.L-1]);
    }
    // Read each 20 ms simulation step, including intermediate ticks on a slow frame.
    // Snapshot changes are observed even while muted, so unmuting cannot replay old cues.
    void SampleSound(){
        if(soundMap!=g.map||soundBattle!=g.b)ResetSound();
        if(g.Introducing)return;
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
        if(hadWings&&g.glide<=0&&g.stun<=0)Play("收翼");
        hadWings=g.glide>0;
        bool slam=g.act=="slam"&&g.actTime>=.25f;
        if(slam&&!palmDown){FadeCue("掌心蓄力");Play("老吴撼地掌");}
        if(g.act!="slam"&&g.b==null)FadeCue("掌心蓄力");
        palmDown=slam;
        float dx=Mathf.Abs(p.x-lastFootX);lastFootX=p.x;
        if(p.floor==null||p.Landed||p.landing>0||g.act!=""||g.stun>0||g.transit!=null||
            g.glide>0||p.vine!=null||g.RidingPipe||g.Crossing||g.PracticeReset>0||
            g.ending>0||dx<.01f||dx>.2f)stride=0;
        else if((stride+=dx)>=1f){
            stride-=1;Play(steps[g.L-1,foot]);foot=(foot+1)%3;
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
            else if(d.key=="box")key="碎箱";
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
            if(state=="Breath"&&b.second)Emit(BossCharge,.26f);
            if(state=="Ready"&&battleStep!="Breath")Emit("技能就绪",.34f);
            if(state=="Recover"&&battleStep=="Leap")Play("圆身跳压");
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
            // The first shield rises on the phase cue. Only later recharges
            // need a separate ready chime.
            if(b.WuShield&&!wuShieldSound&&b.step!="Shift")Play("技能就绪");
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
            if(b.Feather&&b.SteamFrame==1)Play("通用预警");
            if(b.Feather&&b.SteamFrame==Battle.FeatherLock)Emit("锁定方向",.46f);
            if(b.FanWarning&&b.SteamFrame==Battle.FanTell)Emit(BossCharge,.20f);
            if(b.FanLive&&b.SteamFrame==Battle.FanLaunch){
                Emit("收翼",.48f);Emit("敌方远射",.4f);
            }
            if(b.Feather&&b.SteamFrame==Battle.FeatherDrop)Play("敌方远射");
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
                case "TrackA":case "TrackB":Emit(BossCharge,.30f);break;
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
