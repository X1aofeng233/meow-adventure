using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;

namespace Meow05.EditorTools
{
    // Run in Play Mode. Only the copied geometry participates in these trials.
    public static class JumpTrials
    {
        [MenuItem("Meow05/Run jump tests in Play Mode",true)]
        public static bool Available()=>EditorApplication.isPlaying&&UnityEngine.Object.FindObjectOfType<Route>();
        [MenuItem("Meow05/Run jump tests in Play Mode")]
        public static void Run()
        {
            var route=UnityEngine.Object.FindObjectOfType<Route>();
            var sim=SceneManager.CreateScene("Meow05 jump trials",new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            try{new Trial().Check(route,sim);}
            finally{SceneManager.UnloadSceneAsync(sim);}
        }
        class Trial
        {
            readonly Dictionary<string,BoxCollider2D> floors=new Dictionary<string,BoxCollider2D>();
            readonly StringBuilder sb=new StringBuilder();
            Rigidbody2D body;
            BoxCollider2D box;
            PhysicsScene2D world;
            float dt,speed,jump,feet,boost;
            int passed,failed,attempts;
            void Log(string label,bool ok){
                sb.AppendLine((ok?"PASS  ":"FAIL  ")+label);
                if(ok)passed++;else failed++;
            }
            public void Check(Route route,Scene sim)
            {
                foreach(var src in UnityEngine.Object.FindObjectsOfType<BoxCollider2D>()){
                    if(Array.IndexOf(route.locks,src.gameObject)>=0||src.gameObject.layer!=6||src.gameObject.scene!=route.gameObject.scene)continue;
                    var go=new GameObject(src.name);SceneManager.MoveGameObjectToScene(go,sim);
                    go.transform.position=src.bounds.center;go.layer=6;var copy=go.AddComponent<BoxCollider2D>();copy.size=src.bounds.size;
                    if(src.usedByEffector){
                        var eff=go.AddComponent<PlatformEffector2D>();
                        eff.useOneWay=true;eff.surfaceArc=175;eff.useColliderMask=false;copy.usedByEffector=true;
                    }
                    floors.Add(src.name,copy);
                }
                var actor=route.actor;var real=actor.GetComponent<BoxCollider2D>();
                var probe=new GameObject("Hajimi probe");SceneManager.MoveGameObjectToScene(probe,sim);
                body=probe.AddComponent<Rigidbody2D>();body.freezeRotation=true;
                var rb=actor.GetComponent<Rigidbody2D>();body.gravityScale=rb.gravityScale;body.collisionDetectionMode=rb.collisionDetectionMode;
                box=probe.AddComponent<BoxCollider2D>();box.size=real.size;box.offset=real.offset;box.sharedMaterial=real.sharedMaterial;
                world=sim.GetPhysicsScene2D();dt=Time.fixedDeltaTime;
                feet=box.size.y/2-box.offset.y;
                speed=actor.moveSpeed;jump=actor.jumpSpeed;boost=actor.GetComponent<PlayerExtraActions>().superMoveMultiplier;
                Physics2D.SyncTransforms();
                sb.AppendLine("Level05_Graybox  /  Unity "+Application.unityVersion+"  /  PhysicsScene2D");
                sb.AppendLine("dt="+dt+"  speed="+speed+"  boosted="+speed*boost+"  jump="+jump+"  gravity="+Physics2D.gravity.y*body.gravityScale+"  collider="+box.size);
                sb.AppendLine("Ordinary route, unboosted. Each line needs a successful landing.");
                foreach(var chain in new[]{"A0 A1","A3 A4 A5 A6 Wall1 B0","A1 A2","B1 B3 B4 B5","B2 B3","B5 B7","C0 C1","C2 C3","C4 C5 C6 C7","D1 D2 D5 Wall3 End","D3 D1","D3 D4 D5","D5 D2 D1","D5 D4 D3","B3 B2","B7 B3","C7 C6 C5 C4","B6 B8 B9 B10","B10 B9 B8 B6","C3 C8","D0 D6 D7","D7 D6 D0","D2 D8 D2 D9 D2"}){
                    string[] ids=chain.Split(' ');
                    for(int i=1;i<ids.Length;i++)Test(ids[i-1],ids[i],false);
                }
                sb.AppendLine("Double jump timing at speed 5. Check 15 combinations per step: five second-press timings at three takeoff points.");
                foreach(var pair in new[]{"A0 A1","A1 A2","A3 A4","B1 B3","B3 B2","B3 B4","B4 B5","C2 C3","C4 C5","C5 C6","C6 C7","D1 D2","D3 D1","D4 D5","A5 A6","C3 C8","D0 D6","D7 D6","D2 D8","D2 D9"}){
                    string[] ids=pair.Split(' ');
                    Bounds a=floors[ids[0]].bounds,b=floors[ids[1]].bounds;
                    int count=0;
                    foreach(float back in new[]{.35f,.65f,.95f}){
                        int d=b.center.x>a.center.x?1:-1;
                        float x=(d>0?a.max.x:a.min.x)-d*back;
                        if(ids[0]=="A0"||ids[0]=="B1"||ids[0]=="C2")x=b.min.x-back-.55f;
                        for(int second=12;second<=20;second+=2)
                            if(Shoot(x,a.max.y,floors[ids[1]],d,speed,second,false))count++;
                    }
                    Log(pair+"  "+count+"/15",count==15);
                }
                sb.AppendLine("Forbidden shortcuts, normal and boosted. Test edge takeoff and second jump on individual physics ticks.");
                foreach(var pair in new[]{"Start A0","A2 A3","A2 A4","A2 A5","A0 A6","A0 Wall1","Wall1 B6","B0 B6","B2 B6","B5 Wall2","C1 C2","C1 C4","C1 C5","C0 C4","C3 D0","C2 D0","C5 D0","C5 C2","C2 D1","D0 D1","D0 D3","D0 D5","B2 B8","B3 B9","B4 B9","B5 B10","B10 Wall2","B9 Wall2","C8 D0","C8 D6","C8 D7","C3 D6","C3 D7","C5 D6","C6 D0","C7 D0","D7 D1","D7 D3","D7 D8","D6 D1","D6 D3","D1 D7","D8 D7"}){
                    string[] ids=pair.Split(' ');Test(ids[0],ids[1],true,1);Test(ids[0],ids[1],true,boost);
                }
                sb.AppendLine("Closed gates. Recreate each lock including its applied transform scale.");
                foreach(var gate in route.locks){
                    var src=gate.GetComponent<BoxCollider2D>();
                    var g=new GameObject(gate.name);SceneManager.MoveGameObjectToScene(g,sim);
                    g.transform.position=src.transform.TransformPoint(src.offset);g.layer=6;
                    var copy=g.AddComponent<BoxCollider2D>();copy.size=Vector2.Scale(src.size,src.transform.lossyScale);
                    floors.Add(gate.name,copy);
                }
                Physics2D.SyncTransforms();
                foreach(var pair in new[]{"A6 B0","A5 B0","B10 C0","B5 C0","D9 End","D5 End","D2 End"}){
                    string[] ids=pair.Split(' ');Test(ids[0],ids[1],true,1);Test(ids[0],ids[1],true,boost);
                }
                foreach(var pair in new[]{("A6","Lock 01"),("B10","Wall2"),("D9","Lock 03")}){
                    float rise=floors[pair.Item2].bounds.max.y-floors[pair.Item1].bounds.max.y;
                    Log("Barrier "+pair.Item2+" above launch surface by "+rise,rise>jump*jump/(-Physics2D.gravity.y*body.gravityScale)+.1f);
                }
                sb.AppendLine("Minimum required rise exceeds the one-jump peak");
                foreach(string chain in new[]{"A0 A1","A1 A2","A3 A4","A5 A6"}){
                    var ids=chain.Split(' ');float rise=floors[ids[1]].bounds.max.y-floors[ids[0]].bounds.max.y;
                    Log(chain+" height "+rise,rise>jump*jump/(-2*Physics2D.gravity.y*body.gravityScale)+actor.groundCheckDistance);
                }
                sb.AppendLine("Portal pairs, support surface and unobstructed player collider");
                foreach(var station in route.stations){
                    if(station.kind!=Kind.Portal&&station.kind!=Kind.Pipe)continue;
                    Vector2 center=station.Landing+box.offset;
                    var hit=Physics2D.Raycast(center,Vector2.down,.36f,1<<6);
                    bool clear=!Physics2D.OverlapBox(center,box.size,0,1<<6);
                    var other=Array.FindAll(route.stations,p=>p.number==station.number&&p.kind==station.kind&&p.exit!=station.exit);
                    Log(station.node.name+" "+station.Landing,hit.collider!=null&&clear&&other.Length==1);
                }
                sb.AppendLine("Passed="+passed+"  Failed="+failed+"  Simulated trajectories="+attempts);
                File.WriteAllText("JumpTrials.txt",sb.ToString());
                Debug.Log("[Meow05] Jump tests "+passed+" passed, "+failed+" failed. See JumpTrials.txt");
            }
            void Test(string a,string b,bool forbid,float multiplier=1)
            {
                Bounds from=floors[a].bounds,to=floors[b].bounds;
                int dir=to.center.x>=from.center.x?1:-1;
                float edge=dir==1?from.max.x:from.min.x;
                float gap=Mathf.Max(0,Mathf.Abs(to.center.x-from.center.x)-to.extents.x-from.extents.x);
                string tag=(forbid?("blocked @"+speed*multiplier+" "):"")+a+" -> "+b+"   gap="+gap.ToString("F2")+"   rise="+(to.max.y-from.max.y).ToString("F2");
                bool landed=false;
                float[] offsets=forbid?new[]{-.22f,.1f,.6f}:new[]{.35f,.55f,.15f,.75f,1.15f,1.55f};
                foreach(float shift in offsets){
                    for(int second=0;second<=76;second+=forbid?1:2){
                        float sx=edge-dir*shift;
                        if(!forbid&&gap==0&&from.min.x<to.center.x&&from.max.x>to.center.x)
                            sx=to.min.x-shift-.32f;
                        if(!forbid&&b=="A1")sx=to.min.x-shift-.32f;
                        if(!forbid&&a=="B1")sx=57.75f-shift;
                        if(!forbid&&a=="B5")sx=from.min.x+shift;
                        if(!forbid&&a=="C2")sx=to.min.x-shift-.32f;
                        if(!forbid&&a=="B5")dir=-1;
                        if(!forbid&&a=="B10"&&b=="B9")sx=from.min.x+shift;
                        if(Shoot(sx,from.max.y,floors[b],dir,speed*multiplier,second,forbid)){
                            landed=true;tag+="   takeoff="+sx.ToString("F2")+"   jump2="+second;break;
                        }
                    }
                    if(landed)break;
                }
                Log(tag,landed!=forbid);
            }
            bool Shoot(float x,float top,BoxCollider2D goal,int dir,float vx,int second,bool forbid)
            {
                attempts++;
                body.simulated=false;body.transform.position=new Vector3(x,top+feet+.018f,0);body.simulated=true;
                body.position=new Vector2(x,top+feet+.018f);body.WakeUp();
                var goalBounds=goal.bounds;float dest=goalBounds.center.x;
                if(goal.name=="B7")dest=68;
                for(int n=0;n<135;n++){
                    float dx=dest-body.position.x;
                    float horizontal=forbid?dir*vx:Mathf.Clamp(dx/dt,-vx,vx);
                    float vertical=goal.name!="B7"&&(n==0||second==n)?jump:body.velocity.y;
                    body.velocity=new Vector2(horizontal,vertical);
                    if(!world.Simulate(dt))throw new Exception("Simulate failed");
                    if(body.position.y< -5)return false;
                    if(n>1&&Mathf.Abs(body.velocity.y)<.001f){
                        if(Mathf.Abs(body.position.y-feet-goalBounds.max.y)<.06f && box.IsTouching(goal))return true;
                        if(world.Raycast(body.position+box.offset,Vector2.down,.32f,1<<6).collider!=null && (goal.name!="B7"||n>23))return false;
                    }
                }
                return false;
            }
        }
    }
}


