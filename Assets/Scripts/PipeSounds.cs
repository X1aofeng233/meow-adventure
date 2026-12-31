using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
// Timed by the same 50 Hz trip as the visible bump. The simulation clock
// advances only 43 steps in exploration and is frozen in the amber cabin.
internal readonly struct PipeBeat {
    public const int Hop=1,In=2,Air=4,Bend=8,Go=16,Back=32,Out=64,Land=128;
    public static readonly string[] Names={"Hop","In","Air","Bend","Go","Back","Out","Land"};
    public readonly float Pan,Wind;
    public readonly int Cues;
    public PipeBeat(PipeTrip ride) {
        int tick=ride.tick,remaining=ride.Remaining;
        float s=ride.Distance;
        var path=ride.path;
        path.Sample(s,out float x,out _,out _,out _);
        float width=path.right.x-path.left.x;
        // The camera tracks the long tubes. Use a narrower stereo field there.
        Pan=width<1.92f?(x-path.left.x-1.24f)*.16f:
            (Clamp01((x-path.left.x)/width)-.5f)*(width>16?.54f:.86f);
        int inside=tick-PipeTrip.Dive;
        Wind=SmoothStep(0,1,(inside+2)/6f)*SmoothStep(0,1,(remaining-PipeTrip.Emerge+2)/10f);
        int cues=0;
        if(tick==0)cues|=Hop;
        if(tick==11)cues|=In;
        if(inside==-2)cues|=Air;
        // Centre the body of the take, leaving the quieter room tail to decay.
        const int vocalTicks=49;
        if(inside==(ride.travel-vocalTicks)/2)cues|=ride.from==path.left?Go:Back;
        if(ride.Inside){
            float prev=ride.DistanceAt(tick-1);
            foreach(float center in path.elbows)
                if(prev<center&&center<=s||prev>center&&center>=s)cues|=Bend;
        }
        if(remaining==PipeTrip.Emerge+2)cues|=Out;
        if(remaining==1)cues|=Land;
        Cues=cues;
    }
}
public sealed partial class Adventure {
    // Independent channels protect the meow from weapon and footstep voice stealing.
    readonly AudioSource[] pipeChannels=new AudioSource[8];
    readonly AudioClip[] pipeSounds=new AudioClip[8];
    bool pipePaused;
    PipeTrip sounding;
    void LoadPipeSound(){
        for(int i=0;i<pipeChannels.Length;i++){
            if(!pipeSounds[i])pipeSounds[i]=Art.Sound("Pipe/B_"+PipeBeat.Names[i]);
            if(pipeChannels[i])continue;
            var voice=gameObject.AddComponent<AudioSource>();
            voice.playOnAwake=false;voice.loop=false;voice.spatialBlend=0;
            voice.priority=60;
            pipeChannels[i]=voice;
        }
    }
    void ResetPipeSound(){
        StopVoices(pipeChannels);
        sounding=null;pipePaused=false;
    }
    void SyncPipeSound(bool paused){
        if(paused==pipePaused)return;
        pipePaused=paused;
        foreach(var v in pipeChannels)if(v){
            if(paused)v.Pause();else v.UnPause();
        }
    }
    void SamplePipeSound(){
        var ride=g.trip;
        if(ride==null){
            if(sounding!=null){
                if(sounding.Remaining>0)ResetPipeSound();
                else {pipeChannels[2].Stop();sounding=null;}
            }
            return;
        }
        if(mute||replaying||demoPaused)return;
        if(ride!=sounding){
            ResetPipeSound();
            LoadPipeSound();
            sounding=ride;
        }
        var beat=new PipeBeat(ride);
        const float level=.60f;
        for(int i=0;i<pipeChannels.Length;i++){
            var voice=pipeChannels[i];
            int part=1<<i;
            bool flow=part==PipeBeat.Air;
            bool fire=(beat.Cues&part)!=0;
            bool resumeFlow=flow&&!voice.isPlaying&&ride.Inside&&beat.Wind>0;
            voice.panStereo=beat.Pan;
            voice.volume=level*(flow?beat.Wind:1);
            if(fire||resumeFlow){
                var clip=pipeSounds[i];
                if(!clip)continue;
                voice.Stop();voice.clip=clip;
                if(resumeFlow)voice.time=Min(clip.length-.02f,(ride.tick-PipeTrip.Dive+2)*Motor.Dt);
                voice.Play();
            }
            if(flow&&ride.Remaining<PipeTrip.Emerge-2&&voice.isPlaying)voice.Stop();
        }
    }
}
}
