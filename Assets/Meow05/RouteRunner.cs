#if UNITY_EDITOR
using UnityEngine;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
namespace Meow05
{
    // Editor-only playthrough. Feed movement to the stock controller just before its physics tick.
    [DefaultExecutionOrder(-500)]
    public sealed class RouteRunner:MonoBehaviour
    {
        [MenuItem("Meow05/Run full route in Play Mode",true)]
        static bool CanStart()=>Application.isPlaying&&FindObjectOfType<Route>()&&!FindObjectOfType<RouteRunner>();
        [MenuItem("Meow05/Run full route in Play Mode")]
        static void Launch(){FindObjectOfType<Route>().gameObject.AddComponent<RouteRunner>();}
        Route route;
        HajimiPlayerController actor;
        Rigidbody2D body;
        FieldInfo horizontal,jump;
        float originalScale;
        int step,tick;
        struct Action{
            public float x,y;
            public bool hop,twice;public int target;
            public string use;
        }
        List<Action> plan=new List<Action>();
        void To(float x,float y,bool hop=false){plan.Add(new Action{x=x,y=y,hop=hop});}
        void Double(float x,float y){plan.Add(new Action{x=x,y=y,hop=true,twice=true});}
        void Hit(int index){plan.Add(new Action{target=index+1});}
        void Use(string s){plan.Add(new Action{use=s});}
        const string Output="RouteRun.txt";
        void Start(){
            route=GetComponent<Route>(); actor=route.actor;body=actor.GetComponent<Rigidbody2D>();
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            horizontal=actor.GetType().GetField("horizontal",flags);jump=actor.GetType().GetField("jumpPressed",flags);
            originalScale=Time.timeScale;
            File.WriteAllText(Output,"Level05_Graybox / scripted traversal, stock controller. Interaction commands while grounded, scripted damage only at close range.\n");
            To(2.6f,0);Use("TP1 A");To(21.3f,0);Hit(0);To(22.5f,0);Double(25,2.2f);Hit(2);
            To(26.05f,2.2f);Double(30.5f,4.3f);To(37.6f,0);Use("TP2 A");
            To(21.8f,7.95f);Use("DROP 1");To(22.5f,7.95f);Double(27.4f,10.05f);Hit(3);
            To(27.95f,10.05f);To(32.3f,8.25f,true);To(33.25f,8.25f);Double(37.6f,10.35f);
            Hit(4);To(40.65f,9.3f);To(45,4.3f,true);Use("PIPE");To(54,3.5f);Hit(8);
            To(55.5f,3.5f);To(59.5f,1.35f,true);To(60.95f,1.35f);Double(65.3f,3.2f);To(66.4f,3.2f);Double(69.9f,4.65f);
            Use("BELL");To(72,4.65f);Use("TP3 A");To(48,14.6f);Use("DROP 2");
            To(49.5f,14.6f);To(53.6f,12.6f,true);To(55.4f,12.6f);To(59.2f,11.45f,true);Use("Safe window");
            To(67.6f,11.45f);To(72,9.4f,true);Hit(5);To(69.75f,4.65f);
            To(73.5f,-.9f);To(82.5f,-.9f);Hit(9);To(80,-.9f);Use("TP4 A");
            To(108.5f,-.9f);Hit(10);Double(112.2f,1.35f);To(113.8f,1.35f);Double(118.2f,3.35f);To(122.45f,-.9f);Use("TP5 A");
            To(80.5f,6);Hit(11);To(84.4f,6);Double(88.75f,8.2f);Hit(12);To(87.7f,8.2f);Double(83.5f,10.4f);
            To(82.45f,10.4f);Double(78.3f,12.4f);To(77.05f,12.4f);Use("DROP 3");To(78.9f,12.4f);Use("TP6 A");
            To(108.9f,7);Double(113.5f,9.2f);To(114.2f,9.2f);Hit(13);To(116.9f,9.2f);To(121.15f,7,true);To(122.45f,7);Use("TP7 A");
            To(142.35f,6);Double(146.7f,8.15f);To(145.65f,8.15f);Double(141.4f,10.3f);Hit(16);
            To(142.4f,10.3f);To(146.7f,8.15f,true);
            To(148.75f,8.15f);Hit(14);To(149.55f,8.15f);Hit(15);To(151.4f,8.15f);
            Double(155.65f,10.3f);Hit(17);To(157.4f,10.3f);To(160.65f,6.4f,true);To(161.45f,6.4f);
            To(166,4,true);Use("SHOP");To(175,4);Use("BOSS");
        }
        void FixedUpdate(){
            if(plan.Count==0)return;
            if(step==0&&tick==0){
                route.SendMessage("Restart");Time.timeScale=3;
            }
            Action a=plan[step];Vector2 p=body.position;
            bool at=actor.IsGrounded&&Mathf.Abs(p.x-a.x)<.068f&&Mathf.Abs(p.y-a.y-.54f)<.08f;
            horizontal.SetValue(actor,0f);
            if(a.use=="Safe window"){
                var laser=System.Array.Find(route.traps,h=>h.mode==CycleTrap.Mode.Laser);
                at=laser.Stage==CycleTrap.Phase.Safe&&laser.Elapsed<.2f;
            }else if(a.target>0){
                // Apply damage to a nearby enemy. These checks cover traversal, not combo timing.
                var target=route.targets[a.target-1];
                float dx=target.transform.position.x-p.x;
                if(actor.IsGrounded&&Vector2.Distance(p,target.transform.position)<1.12f)target.ReceiveHit(1,10);
                else if(!target.IsDead&&Mathf.Abs(dx)>.5f)horizontal.SetValue(actor,Mathf.Sign(dx));
                at=target.IsDead;
            }else if(a.use!=null){
                var s=System.Array.Find(route.stations,t=>t.node.name==a.use&&Vector2.Distance(t.Landing,p)<1.15f);
                if(s!=null&&actor.IsGrounded){
                    route.SendMessage("Interact",s);
                    if(s.kind==Kind.Portal||s.kind==Kind.Pipe)at=Vector2.Distance(p,body.position)>3;
                    else at=true;
                }else at=false;
            }else if(!at){
                if((tick==0&&a.hop)||(tick==16&&a.twice))jump.SetValue(actor,true);
                horizontal.SetValue(actor,Mathf.Clamp((a.x-p.x)/(actor.moveSpeed*Time.fixedDeltaTime),-1,1));
            }
            tick++;
            if(at||tick>240){
                string info=(at?"PASS ":"FAIL ")+step+" "+(a.target>0?"Engage enemy "+a.target:(a.use??(a.twice?"Double ":a.hop?"Jump ":"Walk ")+a.x+","+a.y))+" actual="+p+" ticks="+tick;
                File.AppendAllText(Output,info+"\n");
                if(!at||++step==plan.Count){
                    Debug.Log("[Meow05] Route run ended: "+info);
                    enabled=false; Destroy(this);return;
                }
                tick=0;
            }
        }
        void OnDisable(){if(originalScale>0)Time.timeScale=originalScale;}
    }
}
#endif
