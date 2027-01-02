using UnityEngine;

namespace Paws {
public sealed partial class Adventure {
    // One exclusive 2D voice. No PlayOneShot, no competition with the impact bank.
    enum DefeatKind { None, Normal, Elite, Boss }
    static readonly float[] onset = {0, .072f, .078f, .103f};
    static readonly float[] protection = {0, .490f, .720f, 1.360f};
    const float MergeWindow = .065f, FadeTime = .028f;

    sealed class MeowBag {
        readonly string[] keys;
        string previous;
        int next;
        public MeowBag(params string[] keys) {
            this.keys = keys;
            next = keys.Length;
        }
        public void Preload() {
            foreach (string key in keys) Art.Sound(key);
        }
        public string Take(System.Random random) {
            if (next == keys.Length) {
                // Four-take banks also guard against A-B-A across two bags.
                string penultimate = previous != null && keys.Length >= 4 ? keys[keys.Length-2] : null;
                for (int i=keys.Length-1; i>0; --i) Swap(i,random.Next(i+1));
                if (keys[0] == previous || keys[0] == penultimate) {
                    int j = random.Next(1,keys.Length);
                    if (keys[j] == previous || keys[j] == penultimate)
                        j = j == keys.Length-1 ? 1 : j+1;
                    Swap(0,j);
                }
                if (penultimate != null && keys[1] == previous) Swap(1,random.Next(2,keys.Length));
                next = 0;
            }
            previous = keys[next++];
            return previous;
        }
        void Swap(int i,int j) {
            string tmp = keys[i]; keys[i] = keys[j]; keys[j] = tmp;
        }
    }

    // The sound RNG never affects a run's loot, encounters or save state.
    readonly System.Random meowRandom = new System.Random();
    // Water and cliff takes are two edits of each performance. Share the bag
    // across locations so the same voice cannot repeat on a new map.
    readonly MeowBag fallVoices = new MeowBag("1","2","3","4","5","6");
    static readonly string[] fallWater = { "Falls/water1","Falls/water2","Falls/water3","Falls/water4","Falls/water5","Falls/water6" };
    static readonly string[] fallCliff = { "Falls/cliff1","Falls/cliff2","Falls/cliff3","Falls/cliff4","Falls/cliff5","Falls/cliff6" };
    void FallVoice(bool water) {
#if PAWS_REPLAY
        if (soundProbe==null)
#endif
        if (mute||replaying||worldPaused) return;
        var key=(water?fallWater:fallCliff)[fallVoices.Take(meowRandom)[0]-'1'];
        Emit(key,.42f,g?.fallPan??0);
    }

    void WaterImpact() {
        // The actual threshold is reached earlier from a low pier. Duck only
        // water takes, never the pitched canyon tail or other combat sounds.
        foreach(var voice in fallWater)FadeCue(voice,0,.045f);
        Emit("Falls/splash",.42f,g?.fallPan??0);
    }
    readonly MeowBag[] meows = {
        null,
        new MeowBag("Defeats/N1","Defeats/N2","Defeats/N3","Defeats/N4"),
        new MeowBag("Defeats/E1","Defeats/E2","Defeats/E3","Defeats/E4"),
        new MeowBag("Defeats/B1","Defeats/B2","Defeats/B3")
    };
    AudioSource meowVoice;
    DefeatKind pendingMeow, activeMeow;
    double requestedAt, protectedUntil, pausedAt;
    bool meowPaused;

    void PrepareMeows() {
        if (meowVoice) return;
        for (int i=1; i<meows.Length; ++i) meows[i].Preload();
        foreach(string key in fallWater)Art.Sound(key);
        foreach(string key in fallCliff)Art.Sound(key);
        Art.Sound("Falls/splash");
        var child = new GameObject("Defeat voice");
        child.transform.SetParent(transform,false);
        meowVoice = child.AddComponent<AudioSource>();
        meowVoice.playOnAwake = false;
        meowVoice.spatialBlend = 0;
        meowVoice.loop = false;
    }

    void RequestMeow(DefeatKind kind) {
#if PAWS_REPLAY
        if (soundProbe != null) {
            string key = meows[(int)kind].Take(meowRandom);
            if (Art.Sound(key)) soundProbe(key);
            return;
        }
#endif
        if (mute || replaying || worldPaused || mode != "game") return;
        double now = Time.unscaledTimeAsDouble;
        if (kind <= pendingMeow) return;
        if (kind <= activeMeow && (now < protectedUntil || (meowVoice && meowVoice.isPlaying))) return;
        // The winner is selected before drawing from a bag, even on a multi-kill.
        pendingMeow = kind;
        requestedAt = now;
    }

    void SyncMeows(bool pause) {
        if (!meowVoice) return;
        double now = Time.unscaledTimeAsDouble;
        if (pause != meowPaused) {
            meowPaused = pause;
            if (pause) {
                pausedAt = now;
                meowVoice.Pause();
            } else {
                requestedAt += now-pausedAt;
                protectedUntil += now-pausedAt;
                meowVoice.UnPause();
            }
        }
        if (pause || pendingMeow == DefeatKind.None) return;
        float elapsed = (float)(now-requestedAt);
        if (meowVoice.isPlaying)
            meowVoice.volume = Mathf.Min(meowVoice.volume,Mathf.Clamp01(1f-elapsed/FadeTime));
        if (elapsed < MergeWindow) return;

        int i = (int)pendingMeow;
        var clip = Art.Sound(meows[i].Take(meowRandom));
        activeMeow = pendingMeow;
        pendingMeow = DefeatKind.None;
        meowVoice.Stop();
        if (!clip) return;
        // The approved files already contain the pitch variations and mix gain.
        meowVoice.clip = clip;
        meowVoice.volume = 1f;
        float wait = Mathf.Max(0f,onset[i]-elapsed);
        protectedUntil = now + wait + protection[i];
        meowVoice.PlayDelayed(wait);
    }

    void StopMeows() {
        if (meowVoice) meowVoice.Stop();
        pendingMeow = activeMeow = DefeatKind.None;
        meowPaused = false;
        protectedUntil = 0;
    }
}
}
