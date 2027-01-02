#if PAWS_REPLAY
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Paws {
public sealed partial class Adventure {
    // Validation player only. Run with -pawsGuideCheck <capture folder>.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CheckLessons(){
        string[] args=Environment.GetCommandLineArgs();
        int at=Array.IndexOf(args,"-pawsGuideCheck");
        if(at<0||at+1>=args.Length)return;
        var a=UnityEngine.Object.FindObjectOfType<Adventure>();
        a.enabled=false;
        a.sandbox=a.replaying=true;
        a.folder=args[at+1];
        Directory.CreateDirectory(a.folder);
        a.StartCoroutine(a.CheckLessonPages());
    }
    void RequireLesson(bool condition,string test){
        if(condition)return;
        Debug.LogError("GUIDE FAIL "+g.L+" "+test);
        Application.Quit(5);
        throw new InvalidOperationException(test);
    }
    IEnumerator CheckLessonPages(){
        yield return null;
        int count=0;
        for(int l=1;l<=5;l++){
            string tag="0"+l;
            var state=new Run{level=l,unlocked=l-1,mask=(1<<(2*l-2))-1,seed=321};
            StartRun(state,false);
            RequireLesson(g.StartLesson(),"connected lesson");
            var guide=g.devices.Single(d=>d.key=="guide");
            RequireLesson(g.Closest()==guide&&Motor.Ground(g.tiles,guide.x,guide.y)!=null,"spawn");
            RequireLesson(g.Closest(true)==null&&g.Closest(false,true)==null,"dedicated shortcuts");
            english=false;
            yield return Snap(tag+"-entry",false);
            for(int language=0;language<2;language++){
                english=language==1;
                string prefix=tag+(english?"-en":"-zh");
                g.StepPractice(new Keys{use=true});
                float x=g.p.x,t=g.time;
                string saved=JsonUtility.ToJson(g.r);
                var pages=Lessons[l-1];
                RequireLesson(pages.Length>=4&&pages.Length<=6,"page count");
                for(int n=0;n<pages.Length;n++){
                    RequireLesson(g.page==Page.Guide&&g.guideLine==n,"page "+n);
                    g.StepPractice(new Keys{dx=1,claw=true,skill=1,jump=true,use=true});
                    RequireLesson(g.p.x==x&&g.time==t&&saved==JsonUtility.ToJson(g.r),"simulation paused");
                    yield return Snap(prefix+"-"+(n+1),false);
                    RequireLesson(hits.Count==3&&hits.All(h=>h.id.StartsWith("guide")),"modal inputs");
                    if(n==1){
                        MenuKey(KeyCode.M);
                        RequireLesson(mode=="route","map");
                        if(!english)yield return Snap(tag+"-map",false);
                        Switch("game");
                        RequireLesson(g.guideLine==n&&g.page==Page.Guide,"map return");
                    }
                    MenuKey(KeyCode.E);count++;
                }
                RequireLesson(g.page==Page.Play,"close");
                float animation=g.visualTime;
                g.StepPractice(default);
                RequireLesson(g.page==Page.Play&&g.time==t&&g.visualTime>animation,"resume without reopening");
                g.StepPractice(new Keys{use=true});
                RequireLesson(g.page==Page.Guide&&g.guideLine==0,"reopen");
                MenuKey(KeyCode.Escape);
                RequireLesson(g.page==Page.Play,"skip");
            }
            if(l==5){
                var tp=g.devices.First(d=>d.a.name=="TP1");
                g.p.Place(tp.x-.6f,tp.y,Motor.Ground(g.tiles,tp.x-.6f,tp.y));
                g.StepPractice(new Keys{use=true});
                RequireLesson(g.transit==tp&&g.page==Page.Play,"portal priority");
            }
            g.Load(true);
            RequireLesson(!g.devices.Exists(d=>d.key=="guide"),"no guide in arena");
            Debug.Log("GUIDE PASS stage="+l+" pages="+Lessons[l-1].Length);
        }
        Debug.Log("GUIDE PASS total="+count);
        Application.Quit(0);
    }
}
}
#endif
