using UnityEngine;

namespace Meow05
{
    // E21–E25 use the same hit and push interface as Hajimi's test controller.
    // Patrol limits are read from the actual support after knockback or a fall.
    public sealed class StarEnemy : CombatTestDummy
    {
        public Route route;
        public int species, slot;
        public Sprite[] idle, walk, hurt, fade, strike, ranged;
        public SpriteRenderer aim, projectile;
        public enum Phase { Patrol, Chase, Aim, Dash, Recovery, Hurt, Lured }
        public Phase State { get; private set; }
        // RemainingHits is the rounded number of J strikes. Odd-health traps carry a half.
        bool halfHit;
        public float Durability => IsDead?0:RemainingHits-(halfHit?.5f:0);
        float pushed;
        public bool Guarded => species==24 && State!=Phase.Recovery && State!=Phase.Hurt;
        public int Attacks { get; private set; }
        public bool IsTwin => slot>=16;
        public string Caption => Guarded ? "举盾" : species==24 ? "破绽" :
            State==Phase.Aim ? "！" : species==25 ? "精英" : species==22 ? "远程" : species==23 ? "混合" : "近战";

        Rigidbody2D rb;
        BoxCollider2D player;
        PlayerTestHealth hp;
        Vector2 home, velocity;
        float time, delay, shotTime, flash, anim, death, windup, swing;
        int face, patrol;
        bool shoot, connected;
        Vector2 Center => rb.position+Vector2.up*.04f;
        bool Elite => species==25;

        protected override void Awake()
        {
            rb=GetComponent<Rigidbody2D>();
            home=rb.position;
            player=route.actor.GetComponent<BoxCollider2D>();
            hp=route.actor.GetComponent<PlayerTestHealth>();
            base.Awake();
        }
        public override void ResetForTest()
        {
            base.ResetForTest();
            State=Phase.Patrol;time=anim=shotTime=flash=death=swing=0;
            halfHit=false;pushed=0;delay=.45f;face=-1;patrol=(slot%2==0?1:-1);Attacks=0;
            aim.enabled=projectile.enabled=false;
            visual.sprite=idle[0];visual.flipX=true;
        }
        void StopAim(){aim.enabled=false;time=0;}
        void Hurt(float seconds){
            StopAim();State=Phase.Hurt;time=seconds;flash=.28f;swing=0;
            if(!IsDead) Move(0);
        }
        public override void ReceiveHit(int comboStep,int hitDamage=1)
        {
            if(IsDead)return;
            if(Guarded){flash=.12f;return;}
            base.ReceiveHit(comboStep,hitDamage);
            if(IsDead||(species!=24&&!Elite))Hurt(.32f);
            else flash=.18f;
        }
        public void TrapHit(){
            if(IsDead||Elite)return;
            if(Durability<=hitsToDefeat*.5f){DefeatByEnvironment();return;}
            int damage=hitsToDefeat/2;
            if(hitsToDefeat%2==1){
                if(halfHit)damage++;
                halfHit=!halfHit;
            }
            base.ReceiveHit(0,damage);
            Hurt(.5f);
        }
        public override void Push(int direction,float speed,float upSpeed,PlayerExtraActions source)
        {
            if(IsDead||State==Phase.Dash)return;
            if(Guarded){
                StopAim();State=Phase.Patrol;flash=.12f;delay=.62f;pushed=.5f;
                base.Push(direction,speed,upSpeed,source);return;
            }
            if(Elite){flash=.18f;return;}
            Hurt(.52f);
            base.Push(direction,speed,upSpeed,source);
        }
        void Move(float speed) {rb.velocity=new Vector2(speed,rb.velocity.y);}
        bool Clear(Vector2 end)=>!Physics2D.Linecast(Center,end,1<<6);
        bool Strikeable(Vector2 d)=>Mathf.Abs(d.y)<.77f && Mathf.Abs(d.x)<(Elite?1.65f:1.24f) && d.x*face>-.34f;
        void Rest(float seconds)
        {
            StopAim();State=Phase.Recovery;time=seconds;delay=seconds+.35f;Move(0);
        }
        void Begin(Vector2 d,bool longRange)
        {
            shoot=longRange;
            State=Phase.Aim;time=windup=species==24?.8f:shoot?.72f:Elite?.64f:.48f;
            velocity=d.normalized*(Elite?7.2f:6.25f);
            Vector2 line=shoot?d:Vector2.right*face*(species==24?3.9f:Elite?1.65f:1.22f);
            aim.transform.position=Center+line*.5f;
            aim.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(line.y,line.x)*Mathf.Rad2Deg);
            aim.transform.localScale=new Vector3(line.magnitude,shoot?.036f:.075f,1);
            aim.enabled=true;Move(0);
        }
        void Fire()
        {
            projectile.transform.position=Center;
            projectile.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(velocity.y,velocity.x)*Mathf.Rad2Deg);
            projectile.enabled=true;shotTime=1.45f;
        }
        void TickBolt(float dt)
        {
            if(shotTime<=0)return;
            Vector2 from=projectile.transform.position, to=from+velocity*dt;
            shotTime-=dt;
            if(Physics2D.Linecast(from,to,1<<6))shotTime=0;
            else if(player.enabled&&player.bounds.SqrDistance(to)<.0196f){hp.TryTakeDamage(from);shotTime=0;}
            projectile.transform.position=to;projectile.enabled=shotTime>0;
        }
        public void TwinPose(bool firing,Vector2 direction)
        {
            face=direction.x<0?-1:1;shoot=true;
            if(firing){Attacks++;swing=.26f;}
            else if(State!=Phase.Hurt){State=Phase.Aim;windup=time=.75f;}
        }
        protected override void FixedUpdate()
        {
            if(IsDead){aim.enabled=projectile.enabled=false;return;}
            float dt=Time.fixedDeltaTime;
            time-=dt;delay-=dt;flash-=dt;swing-=dt;anim+=dt;
            TickBolt(dt);
            if(route.AtBell(this)){
                StopAim();State=Phase.Lured;delay=.5f;
                return; // Route steers to separate points under the barrel.
            }
            pushed-=dt;
            if(pushed>0||State==Phase.Hurt&&time>0){base.FixedUpdate();return;}
            if(IsTwin){
                if(time<=0){State=Phase.Patrol;face=player.bounds.center.x<rb.position.x?-1:1;}
                Move(0);return;
            }
            Vector2 p=player.bounds.center,d=p-Center;
            bool awake=!hp.IsDead&&player.enabled&&player.attachedRigidbody.simulated && d.sqrMagnitude<100f;
            if(State==Phase.Recovery&&time>0){Move(0);return;}
            if(State==Phase.Aim){
                if(!awake){Rest(.3f);return;}
                Move(0);
                if(time>0)return;
                Attacks++;StopAim();swing=.28f;
                if(species==24){State=Phase.Dash;time=.52f;connected=false;return;}
                if(shoot)Fire();
                else if(Strikeable(d)&&Clear(p))hp.TryTakeDamage(Center);
                Rest(shoot?1.25f:Elite?1.05f:.85f);return;
            }
            var floor=Physics2D.Raycast(rb.position,Vector2.down,.53f,1<<6).collider;
            if(!floor||Mathf.Abs(rb.velocity.y)>.2f){base.FixedUpdate();return;}
            float left=floor.bounds.min.x+.45f, right=floor.bounds.max.x-.45f;
            float x=rb.position.x;
            if(State==Phase.Dash){
                if(!connected&&awake&&Mathf.Abs(d.x)<.87f&&Mathf.Abs(d.y)<.72f&&Clear(p)){
                    hp.TryTakeDamage(Center);connected=true;
                }
                if(connected||time<=0||x+face*.18f<left||x+face*.18f>right)Rest(1.8f);
                else Move(face*7.2f);
                return;
            }
            bool tracks=awake&&Mathf.Abs(d.y)<.85f&&Mathf.Abs(d.x)<6.5f&&Clear(p);
            bool shoots=awake&&(species==22||species==23||Elite)&&d.magnitude<6.8f&&Mathf.Abs(d.y)<3.45f&&Clear(p);
            if(tracks||shoots){
                State=Phase.Chase;face=d.x<0?-1:1;
                bool close=species!=22&&tracks&&Mathf.Abs(d.x)<(species==24?4.1f:Elite?1.42f:1.02f);
                if(close||shoots){
                    Move(0);
                    if(delay<=0&&shotTime<=0)Begin(d,!close);
                    return;
                }
                float next=x+face*.1f;
                Move(next<left||next>right?0:face*2.45f);return;
            }
            State=Phase.Patrol;
            if(!awake||species==22){Move(0);return;}
            float radius=slot==1||Elite?.65f:1.3f;
            float center=Mathf.Clamp(home.x,left,right);
            if(x>=Mathf.Min(right,center+radius))patrol=-1;
            else if(x<=Mathf.Max(left,center-radius))patrol=1;
            face=patrol;Move(face*1.1f);
        }
        protected override void Update()
        {
            base.Update();
            if(IsDead){
                aim.enabled=projectile.enabled=false;
                death+=Time.deltaTime;
                visual.enabled=death<.49f;
                visual.color=Color.white;visual.sprite=Frame(fade,death*26,false);return;
            }
            visual.flipX=face<0;
            visual.color=flash>0&&Guarded?Color.cyan:Color.white;
            Sprite[] attack=shoot?ranged:strike;
            if(State==Phase.Hurt&&flash>0)visual.sprite=Frame(hurt,(.28f-flash)*28,false);
            else if(State==Phase.Aim)visual.sprite=Frame(attack,3*(1-time/windup),false);
            else if(State==Phase.Dash||swing>0)visual.sprite=Frame(attack,State==Phase.Dash?3:3+(.28f-swing)*7,false);
            else visual.sprite=Mathf.Abs(rb.velocity.x)>.1f?Frame(walk,anim*12):Frame(idle,anim*9);
        }
        static Sprite Frame(Sprite[] frames,float f,bool loop=true)
        {
            int i=Mathf.Max(0,(int)f);
            return frames[loop?i%frames.Length:Mathf.Min(i,frames.Length-1)];
        }
    }
}
