using UnityEngine;

namespace Paws {
public sealed partial class Adventure {
    // Odd slots are exploration (including lessons), even slots are encounters.
    static readonly string[] musicTracks={
        "M01_鱼灯渡月_B",
        "M02_双扑断桥_A",
        "M03_萤火留窗_A",
        "M04_青锋守林_A",
        "M05_黄昏换班铃_B",
        "M06_紫羽俯冲_A",
        "M07_雨夜末班车_A",
        "M08_霓虹夹击_B",
        "M09_月亮的归途_A",
        "M10_九命星陨_B"
    };
    AudioSource music,outgoing;
    EchoMixFilter outgoingMix;
    int musicLevel;
    bool musicPaused;
    double scoreStarted,scorePausedAt,lastScoreUpdate;
    float tailVolume,scoreTrim=1;
    const float CrossSeconds=.64f;

    int ScoreIndex(){
        if(mode=="menu"||mode=="resumeConfirm"||mode=="awards"||mode=="controls"&&previous=="menu")return 1;
        if(g.page==Page.Gift)return 1;
        if(g.page==Page.Share)return 9;
        return g.L*2-(g.b==null||g.won?1:0);
    }
    void SyncMusic(bool hold){
        double now=AudioSettings.dspTime;
        if(hold){
            if(!musicPaused&&music){
                music.Pause();
                if(outgoing&&outgoing.clip)outgoing.Pause();
                musicPaused=true;scorePausedAt=now;
            }
            return;
        }
        if(musicPaused){
            scoreStarted+=now-scorePausedAt;lastScoreUpdate=now;
            music.UnPause();
            if(outgoing&&outgoing.clip)outgoing.UnPause();
            musicPaused=false;
        }
        int next=ScoreIndex();
        if(!music||musicLevel!=next){
            var track=Resources.Load<AudioClip>("MoonScore/"+musicTracks[next-1]);
            if(!track){Debug.LogError("Missing score "+musicTracks[next-1]);return;}
            // Reuse the quieter bus if another room change interrupts the fade.
            if(!outgoing){
                outgoing=MixSource("Score",out outgoingMix);
                outgoing.loop=true;outgoing.priority=55;
            }
            if(!music||!outgoing.clip||music.volume>=outgoing.volume){
                var prior=music;music=outgoing;outgoing=prior;
                var previousMix=musicMix;musicMix=outgoingMix;outgoingMix=previousMix;
            }
            tailVolume=outgoing?outgoing.volume:0;
            if(outgoingMix)outgoingMix.Pulse(musicPulse);
            music.Stop();music.volume=0;music.clip=track;
            musicMix.StartVoice("score",4,0,true,false,musicPulse);
            music.Play();musicLevel=next;scoreStarted=lastScoreUpdate=AudioSettings.dspTime;now=scoreStarted;
        }
        float dt=Mathf.Clamp((float)(now-lastScoreUpdate),0,.12f);lastScoreUpdate=now;
        bool quiet=mode=="route"||mode=="game"&&(g.page==Page.Guide||g.page==Page.Store||g.page==Page.Lost);
        scoreTrim=Mathf.MoveTowards(scoreTrim,quiet?.58f:1,dt*2.5f);
        float fade=Mathf.Clamp01((float)(now-scoreStarted)/CrossSeconds);
        float level=(musicLevel%2==0?.155f:.18f)*scoreTrim;
        music.volume=level*Mathf.Sin(fade*Mathf.PI*.5f);
        if(outgoing&&outgoing.clip){
            outgoing.volume=tailVolume*Mathf.Cos(fade*Mathf.PI*.5f);
            if(fade>=1){outgoing.Stop();outgoing.clip=null;outgoing.volume=0;}
        }
    }
}
}
