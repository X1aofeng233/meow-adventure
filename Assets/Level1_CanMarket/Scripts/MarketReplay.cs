#if MARKET_QA && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.SceneManagement;
using Level1CanMarket;
using System.IO;
using System.Collections.Generic;

public static class Input
{
    public static HashSet<KeyCode> keys=new HashSet<KeyCode>();
    public static bool GetKey(KeyCode k)=>keys.Contains(k);
    public static bool GetKeyDown(KeyCode k)=>keys.Contains(k);
}
[DefaultExecutionOrder(-800)]
public class MarketReplay:MonoBehaviour
{
    int frame,step,remaining,won;
    string command;
    string[] route;
    string folder;
    HajimiPlayerController hero;
    BossLongNeckController boss;
    PlayerTestHealth hp;
    bool testAwnings;
    int awningIndex, awningFrame;
    static readonly string[] AwningNames =
    {
        "MarketAwning_DropTeach", "P3_MidAwning", "P4_HighAwning", "P6_UpperAwning",
        "P8_InnerHighDeck", "ReturnToRoof", "LeftStall", "RightStall"
    };
    [RuntimeInitializeOnLoadMethod]
    static void Launch()
    {
        var go=new GameObject("Input replay");
        DontDestroyOnLoad(go);
        go.AddComponent<MarketReplay>();
    }
    void Start()
    {
        folder=Application.dataPath+"/../../";
        testAwnings=System.Array.Exists(System.Environment.GetCommandLineArgs(), arg => arg == "-testAwnings");
        route=File.ReadAllLines(folder+"market.txt");
        Time.captureFramerate=30;
        Application.runInBackground=true;
        QualitySettings.vSyncCount=0;
        Random.InitState(42);
    }
    void CheckAwning()
    {
        string name=AwningNames[awningIndex];
        var platform=GameObject.Find(name).GetComponent<BoxCollider2D>();
        var feet=hero.GetComponent<BoxCollider2D>();
        var body=hero.GetComponent<Rigidbody2D>();
        if(awningFrame==0)
        {
            var stand=new Vector2(platform.bounds.center.x,platform.bounds.max.y+feet.bounds.extents.y+.7f);
            body.position=stand;
            body.velocity=Vector2.zero;
            Physics2D.SyncTransforms();
        }
        if(awningFrame==20)
        {
            if(!hero.IsGrounded || Mathf.Abs(feet.bounds.min.y-platform.bounds.max.y)>.06f)
            {
                Debug.LogError("Awning could not support player: "+name);
                Application.Quit(1);
                return;
            }
            Input.keys.Add(KeyCode.S);
            Input.keys.Add(KeyCode.Space);
        }
        if(awningFrame++!=28)return;
        if(feet.bounds.max.y>platform.bounds.max.y || body.velocity.y>0)
        {
            Debug.LogError("Awning drop failed: "+name);
            Application.Quit(1);
            return;
        }
        Debug.Log("Awning pass: "+name);
        if(name=="MarketAwning_DropTeach") Capture("MarketAwningDrop");
        awningFrame=0;
        awningIndex++;
        if(awningIndex==6)SceneManager.LoadScene("Level1_BossArena");
        if(awningIndex==AwningNames.Length)Application.Quit();
    }
    void Capture(string id)
    {
        var cam=Camera.main;
        var rt=RenderTexture.GetTemporary(1280,720,24);
        var previous=RenderTexture.active;
        cam.targetTexture=rt;
        cam.Render();
        RenderTexture.active=rt;
        var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,1280,720),0,0);
        image.Apply();
        File.WriteAllBytes(folder+id+".png",image.EncodeToPNG());
        Destroy(image);
        cam.targetTexture=null;
        RenderTexture.active=previous;
        RenderTexture.ReleaseTemporary(rt);
    }
    void Update()
    {
        Input.keys.Clear();
        if(!hero)
        {
            hero=FindObjectOfType<HajimiPlayerController>();
            if(!hero)return;
            boss=FindObjectOfType<BossLongNeckController>();
            hp=hero.GetComponent<PlayerTestHealth>();
            Debug.Log("Scene "+SceneManager.GetActiveScene().name);
            if(SceneManager.GetActiveScene().name=="Level2_CombatRoom"){Debug.Log("QA pass");Application.Quit();return;}
        }
        if(testAwnings){CheckAwning();return;}
        if(boss && boss.Switching)return;
        if(++frame>60000||hp.IsDead){Debug.Log("QA fail");Application.Quit(1);return;}
        var p=hero.transform.position;
        if(boss && boss.IsDead)
        {
            if(++won==2)Input.keys.Add(KeyCode.Alpha1);
            if(won%500==7)Debug.Log($"Trial {p} {Time.unscaledDeltaTime} {Time.realtimeSinceStartup}");
            if(won>22)Input.keys.Add(KeyCode.E);
            return;
        }
        if(remaining==0)
        {
            if(step>=route.Length){Application.Quit();return;}
            var parts=route[step++].Trim().Split(' ');
            if(parts.Length<2)return;
            command=parts[1];
            remaining=int.Parse(parts[0]);
            if(parts.Length>2)Capture(parts[2]);
        }
        remaining--;
        if(boss && frame==913)Capture("MarketBoss");
        if(boss && frame==940)Capture("MarketOpening");
        if(frame>290 && frame<370 && frame%6==0)
        {
            var target=GameObject.Find("E01_PushTarget");
            if(target)Debug.Log("Push "+target.transform.position);
        }
        if(frame%12==0)Debug.Log($"M {frame} step{step} {p.x:F1} {p.y:F1} HP{hp.CurrentLives} "+(boss?$"B{boss.RemainingHits} {boss.Opening}":""));
        foreach(char c in command)
        {
            if(c=='Z')
            {
                float dx=99;
                if(boss)
                {
                    if(!boss.Opening)continue;
                    dx=boss.GetComponent<BoxCollider2D>().bounds.center.x-p.x;
                }
                else foreach(var e in FindObjectsOfType<XuEnemyAgent>())
                {
                    var diff=e.transform.position-p;
                    if(!e.IsDead && Mathf.Abs(diff.y)<1 && Mathf.Abs(diff.x)<Mathf.Abs(dx))dx=diff.x;
                }
                if(Mathf.Abs(dx)<4)
                {
                    if(Mathf.Abs(dx)>.85f||hero.Facing*dx<0||hero.IsAttacking)Input.keys.Add(dx<0?KeyCode.A:KeyCode.D);
                    if(Mathf.Abs(dx)<1.4f&&frame%4==0)Input.keys.Add(KeyCode.J);
                }
            }
            else if(c!='-') Input.keys.Add(c=='^'?KeyCode.Space:c=='~'?KeyCode.LeftShift:c=='!'?KeyCode.F4:(KeyCode)System.Enum.Parse(typeof(KeyCode),c.ToString()));
        }
    }
}
#endif
