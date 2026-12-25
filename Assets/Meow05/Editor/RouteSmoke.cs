using System.IO;
using System.Collections;
using UnityEngine;
using UnityEditor;
using System.Linq;
namespace Meow05.EditorTools
{
    static class RouteSmoke
    {
        [MenuItem("Meow05/Test portals and traps in Play Mode",true)]
        static bool Ready()=>Application.isPlaying&&Object.FindObjectOfType<Route>()&&!Object.FindObjectOfType<RouteRunner>();
        [MenuItem("Meow05/Test portals and traps in Play Mode")]
        static void Run()
        {
            var r=Object.FindObjectOfType<Route>();
            r.actor.StartCoroutine(Check(r));
        }
        public static IEnumerator Check(Route r)
        {
            yield return new WaitForSeconds(.2f);
            JumpTrials.Run();
            var b=r.actor.GetComponent<Rigidbody2D>();
            string result="";
            foreach(var s in r.stations.Where(s=>s.kind==Kind.Portal||s.kind==Kind.Pipe)){
                r.SendMessage("Restart");
                r.SendMessage("Place",s.Landing);
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                var dest=r.stations.Single(p=>s.number==p.number&&s.kind==p.kind&&s.exit!=p.exit);
                bool grounded=r.actor.IsGrounded;
                r.SendMessage("Interact",s);
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                result+=(grounded && Vector2.Distance(b.position,dest.Landing)<.1f && r.actor.IsGrounded?"PASS ":"FAIL ")+s.node.name+" => "+dest.node.name+" landing="+b.position+"\n";
            }
            r.SendMessage("Restart");
            r.SendMessage("Interact",r.stations.First(s=>s.kind==Kind.Bell));
            yield return new WaitForSeconds(1.8f);
            r.SendMessage("Interact",r.stations.First(s=>s.kind==Kind.Release&&s.number==1));
            yield return new WaitForSeconds(1f);
            result+=(r.targets[6].IsDead && r.targets[7].IsDead && r.locks.All(g=>g.activeSelf)?"PASS ":"FAIL ")+"bell + drop cannot bypass remaining enemies\n";
            r.SendMessage("Restart");
            for(int z=0;z<3;z++){
                var members=r.targets.Where((target,index)=>r.ZoneOf(index)==z).ToArray();
                for(int j=0;j<members.Length-1;j++)members[j].DefeatByEnvironment();
                yield return null;yield return null;
                result+=(r.locks[z].activeSelf && r.Remaining(z)==1?"PASS ":"FAIL ")+"lock "+(z+1)+" stays closed at one remaining\n";
                members.Last().ReceiveHit(1,99);
                yield return null;yield return null;
                result+=(!r.locks[z].activeSelf&&r.Remaining(z)==0&&r.locks.Where((g,k)=>k!=z).All(g=>g.activeSelf)?"PASS ":"FAIL ")+"lock "+(z+1)+" opens independently at zero\n";
                r.SendMessage("Restart");
                yield return null;yield return null;
                result+=(r.locks.All(g=>g.activeSelf)&&r.targets.All(t=>!t.IsDead)?"PASS ":"FAIL ")+"restart restores all targets and gates\n";
            }
            void Log(string label,bool pass){result+=(pass?"PASS ":"FAIL ")+label+"\n";}
            Log("zone counts",r.Remaining(0)==5&&r.Remaining(1)==4&&r.Remaining(2)==9);
            Log("5 timed hazards",r.traps.Length==5);
            foreach(var h in r.traps){
                r.SendMessage("Restart");
                var hp=r.actor.GetComponent<PlayerTestHealth>();
                yield return new WaitForSeconds(.6f);
                Vector2 origin=h.transform.position;
                r.SendMessage("Place",origin+Vector2.up*.56f);
                Physics2D.SyncTransforms();h.Restart();
                var label=h.mode+" "+origin;
                h.Advance(h.Safe-.05f);
                bool safe=h.Stage==CycleTrap.Phase.Safe&&hp.CurrentLives==9;
                h.Advance(.1f);
                Log(label+" safe and warning",safe&&h.Stage==CycleTrap.Phase.Warning&&h.preview.activeSelf&&hp.CurrentLives==9);
                h.Advance(h.Warning+.37f);
                Log(label+" active damage",h.Stage==CycleTrap.Phase.Active&&hp.CurrentLives==8);
                h.Advance(h.Danger-.43f);
                Log(label+" one hit",hp.CurrentLives==8&&h.Stage==CycleTrap.Phase.Active);
                h.Advance(.02f);
                Log(label+" release",h.Stage==CycleTrap.Phase.Safe||h.Stage==CycleTrap.Phase.Reset);
                h.Restart();
                r.SendMessage("Place",new Vector2(0,.56f));
                var dummy=r.targets[0];var rb=dummy.GetComponent<Rigidbody2D>();rb.position=origin+Vector2.up*.42f;
                dummy.transform.position=rb.position;Physics2D.SyncTransforms();
                h.Advance(h.Safe+h.Warning+.44f);
                int remaining=dummy.RemainingHits;
                h.Advance(.07f);
                Log(label+" enemy takes half once",(dummy is StarEnemy mob?mob.Durability==dummy.hitsToDefeat*.5f:remaining==1)&&dummy.RemainingHits==remaining);
                rb.position=origin+Vector2.up*.42f;dummy.transform.position=rb.position;Physics2D.SyncTransforms();
                h.Advance(h.Period-.01f);
                Log(label+" second cycle kills",dummy.IsDead);
            }
            r.SendMessage("Restart");r.SendMessage("Place",new Vector2(139.3f,6.56f));
            yield return new WaitForSeconds(1.6f);
            Log("TP7 arrival protected",r.guns.Shots==0);
            // Isolate projectile damage from the central melee enemies.
            r.targets[14].DefeatByEnvironment();r.targets[15].DefeatByEnvironment();
            r.SendMessage("Place",new Vector2(148.5f,8.71f));
            yield return new WaitForSeconds(4.35f);
            Log("both shooters fire, shots="+r.guns.Shots+" mask="+r.guns.FiredMask,r.guns.FiredMask==3);
            Log("projectiles hit the player on central platform",r.actor.GetComponent<PlayerTestHealth>().CurrentLives<9);
            r.SendMessage("Restart");
            File.WriteAllText("RouteSmoke.txt",result);
            Debug.Log("[Meow05] Completed runtime checks");
        }
    }
}
