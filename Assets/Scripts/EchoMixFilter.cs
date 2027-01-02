using System.Threading;
using UnityEngine;

namespace Paws {
// One filter per local 2D source. DSP time keeps the 10 ms attack independent
// of render speed. No snapshots, strings or Unity objects enter the audio loop.
public sealed class EchoMixFilter : MonoBehaviour {
    internal string key;
    internal int rank,order;
    internal bool retiring;
    bool music,soft;
    double pulse=-10;
    volatile float target=1,rate;
    int revision,readRevision,frequency=48000;
    float gain=1,scoreGain=1;

    internal void StartVoice(string name,int priority,int sequence,bool track,bool duck,double at){
        key=name;rank=priority;order=sequence;retiring=false;
        music=track;soft=duck;
        frequency=AudioSettings.outputSampleRate;
        if(frequency<=0)frequency=48000;
        Pulse(at);
        target=1;rate=0;
        Interlocked.Increment(ref revision);
    }
    internal void Pulse(double at)=>Volatile.Write(ref pulse,at);
    internal void Fade(float to,float seconds){
        if(retiring)return;
        if(to==0)retiring=true;
        rate=1/seconds;target=to;
    }
    const float SceneAttack=.010f,SceneDepth=.44f;
    // If another warning or hurt overlaps, continue from the current gain.
    // Restarting from unity makes an audible edge during the hold or release.
    internal static double ScenePulse(double previous,double now){
        float depth=1-Dip(now-previous,false);
        return now-SceneAttack*(depth/SceneDepth);
    }
    internal static float Dip(double age,bool track){
        float attack=track?.048f:SceneAttack,hold=track?.51f:.08f,release=track?.53f:.12f;
        float amount=track?.43f:SceneDepth;
        if(age<0||age>=attack+hold+release)return 1;
        if(age<attack)return 1-amount*(float)age/attack;
        if(age<attack+hold)return 1-amount;
        return 1-amount*(1-(float)(age-attack-hold)/release);
    }
#if PAWS_REPLAY && !UNITY_EDITOR
    internal float ProbeLevel(double time)=>music||soft?Dip(time-Volatile.Read(ref pulse),music):1;
#endif
    void OnAudioFilterRead(float[] data,int channels){
        int id=Volatile.Read(ref revision);
        if(readRevision!=id){gain=scoreGain=1;readRevision=id;}
        double dt=1.0/frequency;
        double age=AudioSettings.dspTime-Volatile.Read(ref pulse);
        float to=target,delta=rate*(float)dt;
        bool duck=music||soft;
        if(gain==1&&to==1&&scoreGain==1&&(!duck||age>=1.09))return;
        // A manual skip clears an active music dip immediately on the game
        // thread. Limit only the release edge to 27 ms to avoid a hard pop.
        float release=.43f/.027f*(float)dt;
        for(int i=0;i<data.Length;){
            if(gain>to)gain=gain-delta<to?to:gain-delta;
            else if(gain<to)gain=gain+delta>to?to:gain+delta;
            float dip=duck?Dip(age,music):1;
            if(music)scoreGain=dip>scoreGain+release?scoreGain+release:dip;
            float amp=gain*(music?scoreGain:dip);
            for(int c=0;c<channels;c++)data[i++]*=amp;
            age+=dt;
        }
    }
}
}
