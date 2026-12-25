using System.IO;
using System.Linq;
using System.Collections;
using UnityEditor;
using UnityEngine;
namespace Meow05.EditorTools
{
    public static class StarChecks
    {
        [MenuItem("Meow05/Test enemy deployment in Play Mode",true)]
        static bool Valid()=>Application.isPlaying&&Object.FindObjectOfType<StarEnemy>()&&!Object.FindObjectOfType<RouteRunner>();
        [MenuItem("Meow05/Test enemy deployment in Play Mode")]
        static void Launch(){
            var r=Object.FindObjectOfType<Route>();
            r.actor.StartCoroutine(Run(r));
        }
        public static IEnumerator Run(Route r){
            var hero=r.actor;
            var hp=hero.GetComponent<PlayerTestHealth>();
            var all=r.targets.Cast<StarEnemy>().ToArray();
            const string file="EnemyTests.txt";
            File.WriteAllText(file,"");
            void Log(string text,bool ok){File.AppendAllText(file,(ok?"PASS ":"FAIL ")+text+"\n");}
            void Place(float x,float y){
                r.SendMessage("Restart");r.SendMessage("Place",new Vector2(x,y+.56f));Physics2D.SyncTransforms();
            }
            Log("18 assigned actors | five distinct species",all.Length==18&&all.Select(m=>m.species).Distinct().Count()==5);
            foreach(var m in all){
                var clip=m.idle.Concat(m.walk).Concat(m.hurt).Concat(m.fade).Concat(m.strike).Concat(m.ranged);
                Log(m.name+" art + physics",clip.All(s=>s&&AssetDatabase.GetAssetPath(s).Contains("/StarArt/E"+m.species+"/"))&&m.GetComponent<Rigidbody2D>().simulated);
            }
            Place(2.6f,0);yield return new WaitForSeconds(.6f);
            r.SendMessage("Interact",r.stations.Single(t=>t.kind==Kind.Portal&&t.number==1&&!t.exit));
            Log("TP1 arrival protected",hero.transform.position.x>18&&!hp.TryTakeDamage(Vector2.zero));
            yield return new WaitForSeconds(.36f);
            Log("arrival protection expires",hp.TryTakeDamage(Vector2.zero));
            Place(21.2f,0);yield return new WaitForSeconds(.68f);
            Log("melee telegraph",all[0].aim.enabled);
            yield return new WaitForSeconds(.5f);
            Log("melee hits",hp.CurrentLives==8&&all[0].Attacks==1);
            Place(21.22f,0);yield return new WaitForSeconds(.12f);
            var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
            hero.GetType().GetField("attackInputFacing",flags).SetValue(hero,1);
            hero.SendMessage("BeginAttack",1);
            yield return new WaitForSeconds(.52f);
            Log("Hajimi first combo hitbox damages enemy",all[0].RemainingHits<all[0].hitsToDefeat);
            Place(55.12f,3.5f);yield return new WaitForSeconds(.8f);
            Log("E22 aim",all[8].aim.enabled);
            yield return new WaitForSeconds(.95f);
            Log("E22 water bolt damage",hp.CurrentLives==8&&all[8].Attacks==1);
            Place(26.12f,10.05f);yield return new WaitForSeconds(1.85f);
            Log("E23 ranged attack",all[3].Attacks>0&&hp.CurrentLives<9);
            Place(107.3f,-.9f);
            var guard=all[10];guard.ReceiveHit(1,2);
            Log("E24 shield blocks",guard.RemainingHits==guard.hitsToDefeat);
            yield return new WaitForSeconds(1.56f);
            Log("E24 charge",guard.Attacks==1&&hp.CurrentLives<9);
            yield return new WaitForSeconds(.58f);
            guard.ReceiveHit(1,2);
            Log("E24 recovery opening",!guard.Guarded&&guard.RemainingHits==guard.hitsToDefeat-2);
            Place(108.2f,-.9f);yield return new WaitForSeconds(.12f);
            guard.Push(1,6,1.5f,hero.GetComponent<PlayerExtraActions>());
            yield return new WaitForSeconds(.35f);
            Log("E24 kick moves raised shield",guard.Guarded&&guard.transform.position.x>109.7f);
            guard.TrapHit();
            Log("E24 shield takes half, including fractional durability",guard.Durability==2.5f);
            guard.TrapHit();
            Log("E24 second trap kills",guard.IsDead);
            Place(113.8f,9.2f);yield return new WaitForSeconds(1.35f);
            Log("E25 elite strike",all[13].Attacks==1&&hp.CurrentLives==8);
            Place(21.1f,0);yield return new WaitForSeconds(.2f);
            all[0].Push(1,6,1.5f,hero.GetComponent<PlayerExtraActions>());
            yield return new WaitForSeconds(.35f);
            Log("kick displaces regular",all[0].transform.position.x>22.65f);
            Place(55.1f,3.5f);yield return new WaitForSeconds(.75f);
            all[8].ReceiveHit(1,99);yield return new WaitForSeconds(.65f);
            Log("death cancels aim, projectile and body",!all[8].visual.enabled&&!all[8].projectile.enabled&&!all[8].aim.enabled&&!all[8].GetComponent<Rigidbody2D>().simulated);
            r.SendMessage("Restart");yield return new WaitForSeconds(.1f);
            Log("restart restores all combatants",all.All(m=>!m.IsDead&&m.visual.enabled&&m.GetComponent<Rigidbody2D>().simulated&&!m.aim.enabled&&!m.projectile.enabled));
        }
    }
}
