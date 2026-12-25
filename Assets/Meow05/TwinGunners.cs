using UnityEngine;

namespace Meow05
{
    // The two snipers share a firing turn. Their aim locks before the shot.
    public sealed class TwinGunners : MonoBehaviour
    {
        public Route route;
        public SpriteRenderer sight, bolt;
        public CombatTestDummy[] pair;
        int side;
        float delay, flight;
        Vector2 velocity;
        CombatTestDummy shooter;
        BoxCollider2D hero;
        public int Shots {get;private set;}
        public int FiredMask {get;private set;}
        static Vector2 Muzzle(CombatTestDummy gun)=> (Vector2)gun.transform.position+Vector2.up*.54f;
        public void ResetPair(){
            delay=.45f;flight=0;side=0;shooter=null;Shots=0;FiredMask=0;
            sight.enabled=bolt.enabled=false;
        }
        void Start(){hero=route.actor.GetComponent<BoxCollider2D>();ResetPair();}
        void FixedUpdate(){
            float dt=Time.fixedDeltaTime;
            Vector2 p=hero.bounds.center;
            if(p.x<142.6f||p.x>158.5f||p.y<7.55f||!hero.attachedRigidbody.simulated){
                delay=.45f;flight=0;sight.enabled=bolt.enabled=false;shooter=null;return;
            }
            if(flight>0){
                Vector2 v=bolt.transform.position;
                Vector2 q=v+velocity*dt;
                if(Physics2D.Linecast(v,q,1<<6))flight=0;
                else if(hero.bounds.SqrDistance(q)<.023f){
                    hero.GetComponent<PlayerTestHealth>().TryTakeDamage(v);flight=0;
                }else flight-=dt;
                bolt.transform.position=q;bolt.enabled=flight>0;return;
            }
            delay-=dt;
            if(shooter&&(shooter.IsDead||shooter is StarEnemy hit&&hit.State==StarEnemy.Phase.Hurt)){shooter=null;sight.enabled=false;delay=.4f;}
            if(delay>0)return;
            if(shooter){
                bolt.transform.position=Muzzle(shooter);
                if(shooter is StarEnemy sniper)sniper.TwinPose(true,velocity);
                bolt.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(velocity.y,velocity.x)*Mathf.Rad2Deg);
                FiredMask|=shooter==pair[0]?1:2;
                sight.enabled=false;bolt.enabled=true;flight=1.9f;delay=.55f;Shots++;shooter=null;return;
            }
            for(int k=0;k<2;k++){
                var gun=pair[side];side=1-side;
                if(gun.IsDead||gun is StarEnemy hurt&&hurt.State==StarEnemy.Phase.Hurt)continue;
                Vector2 start=Muzzle(gun),delta=p-start;
                if(delta.magnitude>10||delta.magnitude<.65f||Physics2D.Linecast(start,p,1<<6))continue;
                if(gun is StarEnemy twin)twin.TwinPose(false,delta);
                shooter=gun;velocity=delta.normalized*6.8f;
                sight.transform.position=(start+p)*.5f;
                sight.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
                sight.transform.localScale=new Vector3(delta.magnitude,.035f,1);
                sight.enabled=true;delay=.75f;break;
            }
        }
    }
}
