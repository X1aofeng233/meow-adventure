#if PAWS_REPLAY
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace Paws {
public sealed partial class Adventure {
    string[] commands;
    int stepIndex,replaySeed;
    bool fast;
    KeyCode replayKey;
    void MenuKey(KeyCode key){
        replayKey=key;
        if(mode=="game")PageInput();else MenuInput();
        replayKey=KeyCode.None;
    }
    void CheckEntry(){
        var stored=ReadRun();
        if(stored==null||JsonUtility.ToJson(stored)!=JsonUtility.ToJson(g.r))throw new InvalidOperationException("checkpoint differs");
        Debug.Log("CHECKPOINT reload OK stage="+stored.level+" mask="+stored.mask+" hp="+stored.hp+" coins="+stored.coins);
    }
    string folder,branch;
    bool waitCapture; RenderTexture offscreen;
    HashSet<string> captured=new HashSet<string>();
    void InitReplay(){
        var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-pawsReplay");
        if(i<0||i+1>=args.Length)return;
        if(Array.IndexOf(args,"-replayZh")>=0)english=false;
        if(Array.IndexOf(args,"-replayEn")>=0)english=true;
        var input=args[i+1];branch=input.Contains("gift")?"gift":"share";
        var baseFolder=Path.GetDirectoryName(input);
        if(Path.GetFileName(baseFolder)=="Traces")baseFolder=Path.GetDirectoryName(baseFolder);
        folder=Path.Combine(baseFolder,"Shots-"+branch);
        Directory.CreateDirectory(folder);commands=File.ReadAllLines(input);sandbox=replaying=true;lowFX=false;
        fast=Array.IndexOf(args,"-quick")>=0;
        savePath=Path.Combine(Path.GetDirectoryName(input),"test-entry-"+Guid.NewGuid().ToString("N")+".json");
        Application.targetFrameRate=120;
        Debug.Log("REPLAY "+input+" commands="+commands.Length+" graphics="+SystemInfo.graphicsDeviceName);
    }
    IEnumerator Snap(string key,bool done){
        waitCapture=true;captured.Add(key);
        world.Draw(g,true,true,mode=="menu");PaintUI();
        offscreen=RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
        world.Cam.targetTexture=offscreen;world.Cam.Render();
        yield return new WaitForEndOfFrame();
        var original=RenderTexture.active; RenderTexture.active=offscreen;
        var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);tex.Apply();RenderTexture.active=original;world.Cam.targetTexture=null;RenderTexture.ReleaseTemporary(offscreen);offscreen=null;

        File.WriteAllBytes(Path.Combine(folder,key+".png"),tex.EncodeToPNG());Destroy(tex);
        Debug.Log($"CAPTURE {key} step={stepIndex} page={g.page} hp={g.r.hp} loc={g.p.x:F2},{g.p.y:F2} defeats={g.kills}/{g.Need} bits={g.r.mask} time={g.r.total:F2}");
        waitCapture=false;
        if(done)Application.Quit(g.page==Page.Share||g.page==Page.Gift?0:3);
    }
    void AdvanceReplay(){
        if(waitCapture||Time.frameCount<8)return;
        if(mode=="route")mode="game";if(mode=="controls")MenuKey(KeyCode.Escape);
        if(!fast&&stepIndex==0&&!captured.Contains("00-menu")){StartCoroutine(Snap("00-menu",false));return;}
        if(!fast&&stepIndex==0&&!captured.Contains("00-controls")){MenuKey(KeyCode.DownArrow);MenuKey(KeyCode.DownArrow);MenuKey(KeyCode.E);StartCoroutine(Snap("00-controls",false));return;}
        for(int i=0;i<(fast?600:72)&&stepIndex<commands.Length;i++){
            string cmd=commands[stepIndex++];
            if(cmd.StartsWith("SEED ")){replaySeed=int.Parse(cmd.Substring(5));MenuKey(KeyCode.E);CheckEntry();}
            else if(cmd.StartsWith("BUY ")){int item=int.Parse(cmd.Substring(4));
                if(g.store==null||g.page!=Page.Store)throw new Exception("No store at "+stepIndex);
                if(item<0||item>=6)throw new Exception("Invalid item at "+stepIndex);
                if(selection/3!=item/3)MenuKey(item<3?KeyCode.LeftArrow:KeyCode.RightArrow);
                for(int count=0;count<3&&selection!=item;count++)MenuKey(KeyCode.DownArrow);
                if(selection!=item)throw new Exception("Navigation failed at "+stepIndex);
                MenuKey(KeyCode.E);MenuKey(KeyCode.E);
                if(!g.store.sold[item])throw new Exception("Rejected sale "+stepIndex);}
            else if(cmd=="CLOSE"){MenuKey(KeyCode.Escape);}
            else if(cmd=="NEXT"){MenuKey(KeyCode.E);CheckEntry();}
            else if(cmd=="GIFT"){MenuKey(KeyCode.DownArrow);MenuKey(KeyCode.E);MenuKey(KeyCode.DownArrow);MenuKey(KeyCode.E);}
            else if(cmd=="CONTINUE"){MenuKey(KeyCode.E);}
            else {
                int k=int.Parse(cmd);
                int oldMask=g.r.mask;
                bool wasReward=g.b!=null && g.L<=4 && g.won;
                g.Tick(new Keys{dx=(k&3)-1,dy=((k>>2)&3)-1,skill=(k>>4)&7,jump=(k&128)!=0,drop=(k&256)!=0,up=(k&512)!=0,
                    claw=(k&1024)!=0,push=(k&2048)!=0,roll=(k&4096)!=0,super=(k&8192)!=0,use=(k&16384)!=0,shop=(k&32768)!=0,gate=(k&65536)!=0});
                if(g.L==5&&g.won&&g.token)throw new InvalidOperationException("Unexpected fifth token");
                if(g.b!=null && g.L<=4 && g.won){
                    bool pickup=g.Since("guardianPickup")==0;
                    int bit=1<<(2*g.L-1);
                    if(pickup){
                        if(!wasReward || (oldMask&bit)!=0 || g.r.mask!=(oldMask|bit) || g.DropAge<Game.ReadyAt ||
                            !g.Near(g.ShardX,g.ShardY,.78f))throw new InvalidOperationException("Invalid guardian pickup");
                        Debug.Log($"GUARDIAN L{g.L} mask={oldMask}->{g.r.mask} held={g.r.Count} tokenFirst={g.token} age={g.DropAge:F2}");
                    }else if(oldMask!=g.r.mask)throw new InvalidOperationException("Unrelated guardian credit");
                }
            }
            if(ComicActive)return; // Comic playback owns input until this shot finishes.
            if(fast&&g.page!=Page.Lost)continue;
            string key="0"+g.L+"-";
            if(g.page==Page.Lost){StartCoroutine(Snap(key+"failed",true));return;}
            if(g.page==Page.Store)key+="5-shop";
            else if(g.page==Page.Result||g.page==Page.Branch)key+="8-result";
            else if(g.b==null){
                if(g.sceneTime<.12f)key+="0-start";
                else if(g.sceneTime>6&&!captured.Contains(key+"map")){mode="route";StartCoroutine(Snap(key+"map",false));return;}
                else if(g.L==1&&g.p.x>7&&g.p.x<9&&!captured.Contains(key+"wall"))key+="wall";
                else if(g.L==1&&g.p.x>68&&g.p.x<72&&!captured.Contains(key+"roll"))key+="roll";
                else if(g.L==4&&g.p.x>31&&g.p.x<35&&!captured.Contains(key+"electric"))key+="electric";
                else if(g.L==5&&g.p.x>36&&g.p.x<39&&g.p.y>9&&!captured.Contains(key+"tp3"))key+="tp3";
                else if(g.L==1&&g.p.x>43&&g.p.x<46&&!captured.Contains(key+"market"))key+="market";
                else if(g.L==2&&g.p.x>23.7f&&g.p.x<29&&!captured.Contains(key+"canopy"))key+="canopy";
                else if(g.L==2&&g.p.x>25&&g.p.x<31&&g.p.y<5f&&!captured.Contains(key+"guard"))key+="guard";
                else if(g.L==2&&g.p.x>64&&g.p.x<70&&!captured.Contains(key+"catch"))key+="catch";
                else if(g.L==3&&g.p.x>68&&g.p.x<75&&!captured.Contains(key+"entryB"))key+="entryB";
                else if(g.L==3&&g.BPipeCrossed&&g.p.y<3&&!captured.Contains(key+"passB"))key+="passB";
                else if(g.L==3&&g.p.x>93&&g.p.x<98&&!captured.Contains(key+"conveyor"))key+="conveyor";
                else if(g.L==4&&g.p.x>93&&g.p.x<98&&!captured.Contains(key+"cargo"))key+="cargo";
                else if(g.L==4&&g.p.x>110&&g.p.x<115&&g.p.y<5&&!captured.Contains(key+"tower"))key+="tower";
                else if(g.L==5&&g.p.x>106&&g.p.x<114&&g.p.y<2&&!captured.Contains(key+"shield"))key+="shield";
                else if(g.L==5&&g.p.x>88&&g.p.x<92&&g.p.y>10&&!captured.Contains(key+"lever3"))key+="lever3";
                else if(g.Closest()?.key=="bell"&&!captured.Contains(key+"bell-control"))key+="bell-control";
                else if(g.Closest()?.key=="rope"&&!captured.Contains(key+"drop-control"))key+="drop-control";
                else if(g.devices.Exists(v=>v.key=="barrel"&&v.on&&!v.used&&v.fall<.27f))key+="bucket";
                else if(g.devices.Exists(v=>v.Period>0&&v.phase==2&&Math.Abs(g.p.x-v.x)<5&&Math.Abs(g.p.y-v.y)<3))key+="trap";
                else if(g.p.jumps==2&&g.p.vy>3&&g.p.vy<6)key+="1-jump";
                else if(g.act=="kick"||g.act.StartsWith("j")&&g.actTime>.13f)key+="2-fight";
                else if(g.p.vine!=null||g.L==3&&g.p.x>22&&g.p.x<24||g.L==4&&g.pair||g.L==5&&g.p.x>30&&g.p.y>4)key+="3-device";
                else if(g.L<5&&g.HasMap||g.L==5&&g.Ready)key+="4-fragment";
                else continue;
            }else if(g.won&&g.L==5&&g.page==Page.Play){
                int ms=Mathf.RoundToInt(g.CoreTicks*Motor.Dt*1000);
                if(ms<120)key+="core-00-win";
                else if(ms<320)key+="core-01-unlock";
                else if(ms<540)key+="core-02-open";
                else if(!g.CoreReady)key+="core-03-drop";
                else if(!captured.Contains(key+"core-04-down"))key+="core-04-down";
                else if(g.ending>0)key+="core-06-awake";
                else if(g.CanWakeCore)key+="core-05-ready";
                else continue;
            }else if(g.NeedShard&&g.DropAge>=.87f&&!captured.Contains(key+"drop"))key+="drop";
            else if(g.NeedShard&&g.DropAge>=1.60f&&!captured.Contains(key+"prizes"))key+="prizes";
            else if(g.won&&g.L<5&&g.Since("guardianPickup")>=.16f&&g.Since("guardianPickup")<.28f&&!captured.Contains(key+"pickup"))key+="pickup";
            else if(g.won&&g.L<5&&g.Since("guardianPickup")>=.60f&&g.Since("guardianPickup")<.74f&&!captured.Contains(key+"credit"))key+="credit";
            else if(!g.won&&g.L==3&&g.b.FanLive&&g.b.SteamFrame==56&&!captured.Contains(key+"fan"))key+="fan";
            else if(!g.won&&g.L==3&&g.b.FanLive&&g.b.FeatherLive&&g.b.SteamFrame==69&&!captured.Contains(key+"crossfire"))key+="crossfire";
            else if(!g.won&&g.L==3&&g.b.Feint&&!captured.Contains(key+"feint"))key+="feint";
            else if(!g.won&&g.L==3&&g.b.SweetSpot&&!captured.Contains(key+"lock"))key+="lock";
            else if(!g.won&&g.L==3&&g.b.Jet&&g.b.Age==32&&!captured.Contains(key+"steam"))key+="steam";
            else if(!g.won&&g.L==2&&g.b.WuShield&&g.b.WuCarrier&&g.b.step!="Shift"&&!captured.Contains(key+"shield"))key+="shield";
            else if(!g.won&&g.L==2&&g.b.WuShield&&g.b.WuDudReady&&!captured.Contains(key+"dud"))key+="dud";
            else if(!g.won&&g.L==2&&g.b.WuPush&&g.b.WuTrailCount>=1&&!captured.Contains(key+"launch"))key+="launch";
            else if(!g.won&&g.L==2&&g.b.WuPush&&g.b.WuTrailCount>=7&&!captured.Contains(key+"homing"))key+="homing";
            else if(!g.won&&g.L==2&&g.b.WuSeconds>Battle.WuBreakDuration-.4f&&g.b.WuSeconds<=Battle.WuBreakDuration-.12f&&!captured.Contains(key+"broken"))key+="broken";
            else if(!g.won&&g.L==2&&g.b.step=="PlungeAim"&&g.b.remaining<.58f&&!captured.Contains(key+"dive"))key+="dive";
            else if(!g.won&&g.L==2&&g.b.step=="AmbushTell"&&g.b.remaining<.85f&&!captured.Contains(key+"ambush"))key+="ambush";
            else if(!g.won&&g.L==4&&g.b.second&&g.b.FanLocked&&g.b.NeonFrame==42&&!captured.Contains(key+"cone"))key+="cone";
            else if(!g.won&&g.L==4&&g.b.second&&g.b.NeonLocked&&g.b.NeonFrame==50&&!captured.Contains(key+"aim"))key+="aim";
            else if(!g.won&&g.L==4&&g.b.PlateFrame>=45&&g.b.step=="Leap"&&g.b.NeonFrame==15&&!captured.Contains(key+"shock"))key+="shock";
            else if(!g.won&&g.L==4&&g.b.second&&g.b.window>1&&!captured.Contains(key+"broken"))key+="broken";
            else if(!g.won&&g.b.window>1)key+="7-window";
            else if(!g.won&&g.L==5&&g.room>0&&g.b.VolleyFrame>=(g.b.Pattern==0?91:59))key+="6-cabin"+g.room;
            else if(!g.won&&g.L==5&&g.room==0&&g.b.Unlocked&&g.b.Integrity==3)key+="6-return";
            else if(!g.won&&g.L==5&&g.b.landed)key+="6-landing";
            else if(!g.won&&g.sceneTime>1.9f)key+="6-boss";
            else continue;
            if(!captured.Contains(key)){StartCoroutine(Snap(key,false));return;}
        }
        if(stepIndex>=commands.Length){
            Debug.Log($"REPLAY END page={g.page} held={g.r.Count} coins={g.r.coins} time={g.r.total:F2} frames={stepIndex}");
            if(File.Exists(savePath)||File.Exists(savePath+".bak"))throw new Exception("test save not retired");
            if(fast){waitCapture=true;Application.Quit(g.page==Page.Share||g.page==Page.Gift?0:3);}
            else StartCoroutine(Snap("09-"+branch,true));
        }else RenderWorld();
    }
}
}
#endif
