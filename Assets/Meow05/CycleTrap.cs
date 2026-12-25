using System.Collections.Generic;
using UnityEngine;

namespace Meow05
{
    public sealed class CycleTrap : MonoBehaviour
    {
        public enum Mode { Spikes, Laser, Press }
        public enum Phase { Safe, Warning, Active, Reset }
        public Mode mode;
        public Transform moving;
        public SpriteRenderer signal;
        public GameObject preview;
        public float clearance;
        public Route route;
        public float Width => mode==Mode.Spikes?2:mode==Mode.Press?2.5f:6;
        public float Period => mode==Mode.Spikes?3:4;
        public float Safe => mode==Mode.Laser?2:1.5f;
        public float Warning => mode==Mode.Spikes?.6f:.8f;
        public float Danger => mode==Mode.Spikes?.9f:1;
        public Phase Stage {get;private set;}
        float elapsed;
        public float Elapsed=>elapsed;
        bool started;
        readonly HashSet<int> affected=new HashSet<int>();
        PlayerTestHealth hp;
        BoxCollider2D hero;
        static readonly Color red=new Color(1,.26f,.3f), green=new Color(.31f,.91f,.78f);
        void Start(){
            hero=route.actor.GetComponent<BoxCollider2D>();hp=route.actor.GetComponent<PlayerTestHealth>();
            Restart();
        }
        public void Restart(){
            started=mode!=Mode.Laser;elapsed=0;affected.Clear();Render(0);
        }
        void FixedUpdate(){
            if(!started){
                Vector2 diff=hero.bounds.center-transform.position;
                if(Mathf.Abs(diff.x)>6.4f||Mathf.Abs(diff.y)>3.2f)return;
                started=true;
            }
            Advance(Time.fixedDeltaTime);
        }
        public void Advance(float seconds){
            elapsed+=seconds;
            if(elapsed>=Period-.00001f){
                elapsed=Mathf.Max(0,elapsed-Period);affected.Clear();
            }
            Render(elapsed);
            if(Stage!=Phase.Active)return;
            float low=mode==Mode.Laser?.1f:0;
            float high=mode==Mode.Press?moving.localPosition.y+.14f:mode==Mode.Spikes?.8f:1.1f;
            var danger=new Bounds(transform.position+Vector3.up*((low+high)*.5f),new Vector3(Width,high-low,1));
            if(hero.enabled&&hero.attachedRigidbody.simulated&&danger.Intersects(hero.bounds)&&!affected.Contains(-1)){
                if(hp.TryTakeDamage(transform.position)){
                    affected.Add(-1);
                    if(mode==Mode.Press)Eject(hero);
                }
            }
            for(int i=0;i<route.targets.Length;i++){
                var t=route.targets[i];if(t.IsDead||affected.Contains(i)||t.name.StartsWith("精英"))continue;
                if(Mathf.Abs(t.transform.position.x-transform.position.x)>Width*.5f+1)continue;
                var box=t.GetComponent<BoxCollider2D>();
                if(!danger.Intersects(box.bounds))continue;
                affected.Add(i);
                int damage=Mathf.CeilToInt(t.hitsToDefeat*.5f);
                if(t is StarEnemy m)m.TrapHit();
                else if(t.RemainingHits<=damage)t.DefeatByEnvironment();
                else t.ReceiveHit(1,damage);
                if(!t.IsDead&&mode==Mode.Press)Eject(box);
            }
        }
        void Eject(BoxCollider2D box){
            var b=box.attachedRigidbody;
            float dir=b.position.x<transform.position.x?-1:1;
            b.position=new Vector2(transform.position.x+dir*(Width*.5f+.51f),b.position.y);
            b.velocity=Vector2.zero;
        }
        void Render(float t){
            float activeTime=t-Safe-Warning;
            Stage=t<Safe-.00001f?Phase.Safe:activeTime<-.00001f?Phase.Warning:activeTime<Danger-.00001f?Phase.Active:Phase.Reset;
            bool live=Stage==Phase.Active,warn=Stage==Phase.Warning;
            signal.color=live?red:warn?Color.Lerp(Color.yellow,red,.5f+.5f*Mathf.Cos((t-Safe)*Mathf.PI*4/Warning)):green;
            preview.SetActive(warn);
            if(mode==Mode.Laser)moving.gameObject.SetActive(live);
            else if(mode==Mode.Press){
                float down=live?Mathf.Clamp01(activeTime/.4f):Stage==Phase.Reset?1-Mathf.Clamp01((activeTime-Danger)/.7f):0;
                moving.localPosition=Vector3.up*Mathf.Lerp(clearance,.15f,down);
            }else moving.localScale=new Vector3(1,live?1:warn?.23f:.045f,1);
        }
    }
}
