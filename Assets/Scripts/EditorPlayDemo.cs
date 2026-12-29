#if UNITY_EDITOR
using System.IO;
using System.Collections;
using UnityEngine;

namespace Paws {
// Opt-in, editor-only playthrough. No save file, no screen capture and no simulated OS input.
public sealed partial class Adventure {
    void LateUpdate(){
        if(preview!=0||!sandbox||mode!="game"||g.L!=1||!Input.GetKeyDown(KeyCode.F8))return;
        var file=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Tests/R10-input-share.txt"));
        if(!File.Exists(file)){Alert(Tr("缺少第 10 轮的按键记录","Run 10 input log missing."));return;}
        var cmds=File.ReadAllLines(file);
        if(cmds.Length<2||!cmds[0].StartsWith("SEED ")||!int.TryParse(cmds[0].Substring(5),out int seed))return;
        StartRun(new Run{seed=seed},false);
        enabled=false;
        StartCoroutine(WatchRoute(cmds));
    }

    IEnumerator WatchRoute(string[] cmds){
        float wait=1.8f,clock=0;
        int step=1;
        bool hold=false;
        try{
            while(step<cmds.Length&&g.L<=2&&g.page!=Page.Lost){
                if(Input.GetKeyDown(KeyCode.P)){hold=!hold;SetWorldPause(hold);}
                if(Input.GetKeyDown(KeyCode.A)||Input.GetKeyDown(KeyCode.D)||Input.GetKeyDown(KeyCode.Space)||
                   Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.Return)||
                   Input.GetKeyDown(KeyCode.J)||Input.GetKeyDown(KeyCode.Escape))break;
                float dt=Mathf.Min(.07f,Time.unscaledDeltaTime);
                if(!hold){
                    dealFlash=Mathf.Max(0,dealFlash-dt);
                    if(wait>0)wait-=dt;
                    else clock+=dt;
                    while(clock>=Motor.Dt&&step<cmds.Length&&g.L<=2){
                        clock-=Motor.Dt;
                        // The input trace skips gate animation frames.
                        if(g.Crossing){g.Tick(default);continue;}
                        var cmd=cmds[step++];
                        if(cmd=="CLOSE"&&g.page==Page.Store){
                            CloseStore();wait=.2f;
                        }else if(cmd=="NEXT"&&g.page==Page.Result){
                            g.Next();selection=0;details=false;wait=.7f;
                        }else if(cmd.StartsWith("BUY ")&&g.page==Page.Store){
                            selection=int.Parse(cmd.Substring(4));
                            if(!g.store.Buy(selection))yield break;
                            DealSound(false);wait=.85f;
                        }else if(int.TryParse(cmd,out int k)&&g.page==Page.Play){
                            g.Tick(new Keys{dx=(k&3)-1,dy=((k>>2)&3)-1,skill=(k>>4)&7,jump=(k&128)!=0,drop=(k&256)!=0,up=(k&512)!=0,
                                claw=(k&1024)!=0,push=(k&2048)!=0,roll=(k&4096)!=0,super=(k&8192)!=0,use=(k&16384)!=0,shop=(k&32768)!=0,gate=(k&65536)!=0});
                            SampleSound();
                            if(g.page!=Page.Play){selection=goal=0;purchase=false;wait=g.page==Page.Result?2.5f:1.25f;}
                        }else yield break;
                        if(wait>0){clock=0;break;}
                    }
                }
                RenderWorld();
                if(g.page==Page.Play){
                    Panel(20,649,330,53,Ink,0x536485);
                    Text(hold?Tr("已暂停   P 继续   A / D 接手","Paused   P Resume   A / D Take over"):
                        Tr("试玩演示   P 暂停   A / D 接手","Demo   P Pause   A / D Take over"),25,650,320,49,18,Aqua,-1,true);
                    layer.End();
                }
                yield return null;
            }
        }finally{
            if(this){SetWorldPause(false);enabled=true;accumulator=0;held=default;Alert(Tr("已交给你操作    A / D 移动    空格跳跃    J 攻击","Your turn!    A / D Move    Space Jump    J Attack"));}
        }
    }
}
}
#endif
