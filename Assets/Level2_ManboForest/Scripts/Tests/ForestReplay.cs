#if FOREST_REPLAY && !UNITY_EDITOR
using UnityEngine;
using System.Collections.Generic;
using Level2ManboForest;
using System.IO;

// Included only in the separate -forestReplay build. Sends keys through the same
// player scripts as the interactive build, without editing prefab scripts.
public static class Input
{
    internal static HashSet<KeyCode> keys = new HashSet<KeyCode>();
    public static bool GetKey(KeyCode k) => keys.Contains(k);
    public static bool GetKeyDown(KeyCode k) => keys.Contains(k);
}

[DefaultExecutionOrder(-500)]
public class ForestReplay : MonoBehaviour
{
    static readonly string root=Path.GetFullPath(Application.dataPath+"/../../Shots/");
    static HashSet<string> saved=new HashSet<string>();
    static string[] steps;
    static int index,frames;

    HajimiPlayerController hero;
    PlayerVineHandler vine;
    BossLaoWuController boss;
    PlayerTestHealth hp;
    int n,escape,jump;
    bool second;
    [RuntimeInitializeOnLoadMethod]
    static void Init()
    {
        Directory.CreateDirectory(root);
        steps=File.ReadAllLines(Path.GetFullPath(Application.dataPath+"/../../../Docs/ForestReplay.txt"));
        Time.captureFramerate=30;
        QualitySettings.vSyncCount=0;
        Application.runInBackground=true;
        Random.InitState(42);
        var o=new GameObject("QA");
        DontDestroyOnLoad(o);
        o.AddComponent<ForestReplay>();
    }
    void Shot(string name)
    {
        if (!saved.Add(name)) return;

        var cam=Camera.main;
        var rt=RenderTexture.GetTemporary(1280,720,24);
        var before=RenderTexture.active;
        cam.targetTexture=rt;
        cam.Render();
        RenderTexture.active=rt;
        var frame=new Texture2D(1280,720,TextureFormat.RGB24,false);
        frame.ReadPixels(new Rect(0,0,1280,720),0,0);
        frame.Apply();
        File.WriteAllBytes(root+name+"-world.png",frame.EncodeToPNG());
        Destroy(frame);
        cam.targetTexture=null;
        RenderTexture.active=before;
        RenderTexture.ReleaseTemporary(rt);
    }
    void Update()
    {
        Input.keys.Clear();
        if(!hero)
        {
            hero=FindObjectOfType<HajimiPlayerController>();
            if(!hero)return;
            vine=hero.GetComponent<PlayerVineHandler>();
            hp=hero.GetComponent<PlayerTestHealth>();
            boss=FindObjectOfType<BossLaoWuController>();
        }
        n++;
        var p=hero.transform.position;
        if(n%12==0 && !boss) {
            var door=FindObjectOfType<ExitDoorController>();
            string nearby="";
            foreach(var e in FindObjectsOfType<XuEnemyAgent>())
                if(!e.IsDead && Mathf.Abs(e.transform.position.x-p.x)<5) nearby+=$" {e.name}:{e.transform.position.x:F1}/{e.RemainingHits}";
            Debug.Log($"Gate {door.Kills} {door.HasFragment} {door.IsUnlocked}"+nearby);
        }
        if(n%12==0)Debug.Log($"QA {n} {Time.time:F1} {p.x:F1} {p.y:F1} {(vine.IsOnVine?"V":hero.IsGrounded?"G":"-")} HP{hp.CurrentLives} step{index} "+(boss?$"boss {boss.transform.position} {boss.RemainingHits}":""));
        if(n>6800 || hp.IsDead || (boss && boss.IsDead))
        {
            if(end==0) Debug.Log($"QA result {Time.time:F2} HP{hp.CurrentLives} win={boss && boss.IsDead}");
            Shot(hp.IsDead?"fail":"finish");
            if(++end>5)Application.Quit(boss && boss.IsDead ? 0 : 1);
            return;
        }
        if(frames<=0)
        {
            if(index>=steps.Length) {Debug.LogError("Replay ended before victory");Application.Quit(1);return;}
            var parts=steps[index++].Split(' ');
            frames=int.Parse(parts[0]);
            command=parts[1];
            if(parts.Length>2 && parts[2].Length>0)Shot(parts[2]);
        }
        frames--;
        foreach(char c in command)
        {
            if(c=='B' && boss)
            {
                var warning=GameObject.Find("BossTelegraph");
                float bx=boss.transform.position.x, by=boss.transform.position.y;
                if(boss.RemainingHits<=390) second=true;
                if(second)
                {
                    if(warning && warning.transform.localScale.y>9 && warning.GetComponent<SpriteRenderer>().color.r>.8f)
                    {
                        escape=n+12;
                        Shot("lock");
                    }
                    if(n<escape)
                    {
                        if(p.x>-9.3f) Input.keys.Add(KeyCode.A);
                        continue;
                    }
                    if(by>2 || Mathf.Abs(by-1)<.03f || Mathf.Abs(bx-p.x)>4 || !boss.visual.enabled)
                    {
                        if(Mathf.Abs(p.x+5.5f)>.13f)Input.keys.Add(p.x< -5.5f?KeyCode.D:KeyCode.A);
                        if(boss.visual.enabled && by<1.4f && Mathf.Abs(bx-p.x)<4.1f && hero.IsGrounded)
                        {
                            Input.keys.Add(KeyCode.Space);
                            jump=n+7;
                        }
                        if(n==jump) Input.keys.Add(KeyCode.Space);
                        if(boss.visual.enabled && Mathf.Abs(bx)<3) Shot("swing");
                        continue;
                    }
                    if(Mathf.Abs(bx-p.x)<1.7f)Shot("stun");
                }
                if(!boss.visual.enabled)continue;
            }
            if(c=='B' || c=='Z')
            {
                float dx=99;
                foreach(var e in FindObjectsOfType<XuEnemyAgent>())
                {
                    var delta=e.transform.position-p;
                    if(!e.IsDead && Mathf.Abs(delta.y)<1 && Mathf.Abs(delta.x)<Mathf.Abs(dx))dx=delta.x;
                }
                if(boss)
                {
                    dx=boss.transform.position.x-p.x;
                    if(second && Mathf.Abs(boss.transform.position.y-1)<.03f)
                    {
                        if(hero.IsGrounded)Input.keys.Add(KeyCode.Space);
                        continue;
                    }
                }
                if(Mathf.Abs(dx)<4.5f)
                {
                    if(Mathf.Abs(dx)>.9f || hero.Facing*dx<0 || hero.IsAttacking)
                        Input.keys.Add(dx<0?KeyCode.A:KeyCode.D);
                    if(Mathf.Abs(dx)<1.55f && n%4==0)Input.keys.Add(KeyCode.J);
                }
                continue;
            }
            if(c=='J' && n%4!=0)continue;

            if(c=='-')continue;
            Input.keys.Add(c=='^'?KeyCode.Space:c=='1'?KeyCode.Alpha1:c=='2'?KeyCode.Alpha2:c=='3'?KeyCode.Alpha3:c=='~'?KeyCode.LeftShift:(KeyCode)System.Enum.Parse(typeof(KeyCode),c.ToString()));
        }
    }
    int end;
    string command;
}
#endif
