using UnityEngine;

namespace Meow05
{
    // Coordinates inside a room are relative to its centre, with the deck at y=0.
    public sealed partial class StarFinale : MonoBehaviour
    {
        public enum Step { Shield, Choose, Fault, Operate, Return, Land, Approach, Line, Stars, Rush, Opening, Bow, Reward, Share, End }
#if UNITY_EDITOR
        public bool PreviewOnly {get;set;}
#endif
        public Step Phase {get; private set;}
        public int Room {get; private set;} // 0 main hall, 1..4 isolated chambers
        public int Locks {get; private set;}
        public int Life {get; private set;}
        public int Fragments => Phase==Step.End ? 9 : 8;
        public bool Token {get; private set;}
        public bool Open {get; private set;}
        public float Remaining => Mathf.Max(0,duration-t);
        public const float Hall=246, Offset=30;
        public float Centre => Hall+Room*Offset;
        public float X => body.position.x-Centre;
        public const int GateCount=4;
        const float WarpTime=.15f;
        // Floor positions are shared by visuals, effectors and interaction tests.
        public static readonly Vector2[] Gates={
            new Vector2(-7,2.08f),new Vector2(7,2.08f),
            new Vector2(-7,6.24f),new Vector2(7,6.24f)
        };
        static readonly string[] GateNames={"左下 · 青菱","右下 · 琥珀","左上 · 翡翠","右上 · 紫晶"};
        static readonly float[] Windows={6,5.5f,7,6.5f};
        static readonly float[] Budgets={10,12,11,13};
        public int Charge {get;private set;}
        public int Required => 3+Locks;
        public int Relays {get;private set;}
        int RelayCount => Room-1;
        public static Vector2 Relay(int room,int index){
            float sign=room==3?1:-1;
            return new Vector2(sign*(index==1?1.95f:-1.95f),2.08f*(index+1));
        }
        public bool Accepting => Phase==Step.Choose && transit<=0 && Remaining+1e-5f>=WarpTime;
        public bool AtGate => Accepting && OnPlatform(Gates[Locks]);
        bool OnPlatform(Vector2 p)=>Mathf.Abs(X-p.x)<.98f&&Mathf.Abs(Foot-p.y)<.095f&&actor.IsGrounded;
        float Foot => player.bounds.min.y;
        float t,duration,elapsed,transit,transferX,toastEnd,skip,press,drop,reload,lure,flash;
        int toRoom,attempts,slot,face;
        float enemyX,origin,star1,star2;
        bool hit,paused,fast,behind,usedBell,secondMarked,healed;
        float normalSize,oldScale;

        readonly float[] revive=new float[2];
        readonly StarEnemy[] adds=new StarEnemy[2];
        string message;
        Step last;
        Route route;
        Rigidbody2D body;
        PlayerTestHealth hp;
        PlayerExtraActions extra;
        HajimiPlayerController actor;
        BoxCollider2D player;
        SpriteRenderer hero;
        SignalTarget boss,clasp;
        public void Begin(Route source)
        {
            route=source;actor=route.actor;body=actor.GetComponent<Rigidbody2D>();
            hp=actor.GetComponent<PlayerTestHealth>();player=actor.GetComponent<BoxCollider2D>();
            hero=actor.GetComponentInChildren<SpriteRenderer>();extra=actor.GetComponent<PlayerExtraActions>();
            normalSize=route.cam.orthographicSize;
            Build();
            StartFight();
        }
        // The shared controller resets all combat dummies when restoring health.
        // Keep that reset local to the player during an encounter.
        internal bool RestoringHealth {get;private set;}
        void RestoreLives()
        {
            Vector2 pos=body.position;
            RestoringHealth=true;
            try {hp.ResetCombatTest();}
            finally {RestoringHealth=false;}
            body.position=pos;
            actor.transform.position=pos;
            Physics2D.SyncTransforms();
        }
        void RetryFight()
        {
            if(!hp.IsDead)return;
            RestoreLives();
            StartFight();
        }
        void StartFight()
        {
            ClearAdds();Locks=attempts=0;Life=18;Open=behind=Token=healed=false;
            elapsed=toastEnd=transit=flash=skip=0;face=-1;enemyX=4;
            Charge=Relays=0; SetPlatforms(true);
            actor.enabled=true;hero.enabled=true;
            ResetShield();
        }
        public void Leave()
        {
            if(paused)Pause();
            route.cam.orthographicSize=normalSize;actor.enabled=true;hero.enabled=true;
            gameObject.SetActive(false);Destroy(gameObject);
        }
        void OnDestroy(){if(paused)Time.timeScale=oldScale;if(font)Destroy(font);}
        void Tell(string text,float seconds=1.15f){message=text;toastEnd=elapsed+seconds;}
        void Warp(int room,float x)
        {
            Room=room;extra.CancelForDamage();actor.ResetTestActions();
            Vector2 point=new Vector2(Centre+x,.56f);
            actor.transform.position=point;body.position=point;body.velocity=Vector2.zero;
            extra.spawnPoint.position=point;hp.ProtectLanding(.30f);Physics2D.SyncTransforms();
        }
        void ResetShield()
        {
            Charge=0;Relays=0;Open=false;flash=0;
            Warp(0,-2.15f);Next(Step.Shield,float.PositiveInfinity);
        }
        void Next(Step phase,float length)
        {
            Phase=phase;t=0;duration=length;hit=false;
            switch(phase){
                case Step.Shield: Sound("sky");break;
                case Step.Choose:toastEnd=0;Sound(Locks%2==0?"aqua":"amber");break;
                case Step.Land:Sound("change");actor.enabled=false;break;
                case Step.Line:case Step.Rush:face=X>=enemyX?1:-1;origin=enemyX;Sound("aim");break;
                case Step.Stars:star1=X;secondMarked=false;Sound("mark");break;
                case Step.Bow:Sound("change");break;
                case Step.Share:actor.enabled=false;hero.enabled=false;Sound("share");break;
                case Step.End:
#if UNITY_EDITOR
                    if(PreviewOnly)break;
#endif
                    PlayerPrefs.SetInt("Meow05.SharedEnding",1);PlayerPrefs.Save();break;
            }
            if(phase==Step.Shield)boss.transform.position=new Vector3(Centre,.87f,0);
            if(phase==Step.Opening)boss.transform.position=new Vector3(Centre+enemyX,.66f,0);
            if(phase==Step.Operate)clasp.transform.position=new Vector3(Centre+LatchX,.565f,0);
            boss.gameObject.SetActive(phase==Step.Shield||phase==Step.Opening);
            clasp.gameObject.SetActive(phase==Step.Operate);
        }
        bool Near(float x)=>Mathf.Abs(X-x)<=1.08f && Foot<.25f;
        bool CanUse=>actor.enabled&&actor.IsGrounded&&!actor.IsAttacking&&!extra.BlocksController&&!hp.ControlsBlocked&&transit<=0&&!paused;
        void Transfer(int destination,float x)
        {
            toRoom=destination;transferX=x;transit=WarpTime;
            actor.enabled=false;body.velocity=Vector2.zero;Sound("warp");
        }
        public void Use()
        {
            if(!CanUse)return;
            if(Phase==Step.Choose){
                if(!Accepting)return;
                if(!AtGate){Tell("只有亮起的 "+GateNames[Locks]+" 门能通过",.7f);return;}
                Transfer(Locks+1,RoomSpawn(Locks+1));
            }
            else if(Phase==Step.Operate){
                if(Room>=3){
                    if(!Open&&OnPlatform(Relay(Room,Relays))){
                        Relays++;Open=Relays==RelayCount;
                        Sound(Open?"unlock":"chime");
                    }
                    return;
                }
                if(Near(-3.9f)&&!Open&&(Room==1||X< -2.975f)){
                    Sound("chime");usedBell=true;lure=4.8f;
                    for(int i=0;i<Room;i++)if(adds[i]&&!adds[i].IsDead){
                        adds[i].enabled=false;
                        adds[i].aim.enabled=false;
                    }
                    Tell(Room==1?"等踏钮亮起爪印":"等月尘猫走到吊桶下");
                }else if(Room==2&&Near(-2.05f)&&!Open&&drop==0&&reload==0){
                    drop=.70f;Sound("drop");
                }else if(Room==2&&Near(behind?5.15f:2.25f)){
                    if(!Open){Tell("先落桶击败一只月尘猫");return;}
                    behind=!behind;Transfer(2,behind?5.15f:2.25f);
                }
            }else if(Phase==Step.Reward&&Near(0)){
                if(!Token){Tell("接住小猫递来的光，再一起唤醒核心",2);return;}
                Warp(0,-.77f);Next(Step.Share,2);
            }
        }
        float RoomSpawn(int room)=>room==4?5.6f:-5.6f;
        void EnterChamber()
        {
            usedBell=Open=behind=false;press=drop=lure=reload=0;Relays=0;
            revive[0]=revive[1]=0;
            Warp(toRoom,RoomSpawn(toRoom));
            Next(Step.Operate,Budgets[Locks]+(attempts>=2?4:0));
            if(Room<=2){Spawn(0);if(Room==2)Spawn(1);}
        }
        void Expire()
        {
            // An expired warp may never be committed by the following physics tick.
            transit=0;actor.enabled=true;ClearAdds();attempts++;Charge=Relays=0;Open=false;
            Warp(0,-2.15f);Next(Step.Fault,.9f);
            Sound("aim");Tell("时间到，门已关闭。重新击破护盾",1.2f);
        }
        void Spawn(int i)
        {
            if(adds[i])Destroy(adds[i].gameObject);
            // Clone under an inactive parent so even a defeated exploration actor
            // supplies a fully restored collider and animation set before Awake.
            var m=Instantiate((StarEnemy)route.targets[0],pool);
            m.name="侧舱召唤 · E21 "+(i+1);
            m.transform.position=new Vector3(Centre+(i==0?1:2.35f),.42f,0);
            m.gameObject.SetActive(true);
            m.GetComponent<BoxCollider2D>().enabled=true;
            m.GetComponent<Rigidbody2D>().simulated=true;
            m.visual.enabled=true;m.visual.color=Color.white;m.route=route;
            m.transform.SetParent(transform,true);adds[i]=m;revive[i]=0;
        }
        void ClearAdds()
        {
            for(int i=0;i<2;i++)if(adds[i]){
                adds[i].gameObject.SetActive(false);Destroy(adds[i].gameObject);adds[i]=null;
            }
        }
        // Bells steer only summoned cats. Restore regular AI when the lure expires.
        void SteerSummons()
        {
            for(int i=0;i<Room;i++){
                var cat=adds[i];
                if(!cat||cat.enabled)continue;
                if(lure<=0||cat.IsDead){cat.enabled=true;continue;}
                var rb=cat.GetComponent<Rigidbody2D>();
                float dx=Centre+(Room==1?0:i==0?-.38f:.38f)-rb.position.x;
                rb.velocity=new Vector2(Mathf.Clamp(dx/Time.fixedDeltaTime,-3.5f,3.5f),rb.velocity.y);
                var frames=Mathf.Abs(dx)>.05f?cat.walk:cat.idle;
                if(Mathf.Abs(dx)>.05f)cat.visual.flipX=dx<0;
                cat.visual.sprite=frames[(int)(elapsed*12)%frames.Length];
            }
        }
        void Operate(float dt)
        {
            if(Room<=2){lure-=dt;SteerSummons();}
            if(!Open&&Room<=2){
                for(int i=0;i<Room;i++){
                    if(!adds[i].IsDead)continue;
                    if(revive[i]<=0)revive[i]=2;
                    if((revive[i]-=dt)<=0)Spawn(i);
                }
                reload=Mathf.Max(0,reload-dt);
                if(Room==1){
                    var cat=adds[0];
                    bool on=usedBell&&lure>0&&!cat.IsDead&&Mathf.Abs(cat.transform.position.x-Centre)<.56f&&cat.transform.position.y<.6f;
                    press=on?press+dt:0;
                    if(press>=.2999f){Open=true;Sound("aqua");}
                }else if(drop>0&&(drop=Mathf.Max(0,drop-dt))==0){
                    foreach(var cat in adds)if(usedBell&&lure>0&&!cat.IsDead&&Mathf.Abs(cat.transform.position.x-Centre)<1.16f&&cat.transform.position.y<1){
                        cat.DefeatByEnvironment();Open=true;
                    }
                    if(!Open){reload=2;Tell("吊桶落空，2 秒后补桶");}
                    else Sound("amber");
                }
            }
            if(Remaining<=0)Expire();
        }
        public void Strike(SignalTarget target,int damage)
        {
            if(hp.IsDead||paused||transit>0||Remaining<=0)return;
            if(target==boss&&Phase==Step.Shield&&Locks<GateCount){
                Charge=Mathf.Min(Required,Charge+Mathf.Max(1,damage));flash=.12f;
                if(Charge==Required)Next(Step.Choose,Windows[Locks]);
                return;
            }
            if(target==clasp&&Phase==Step.Operate){
                if(!Open||Room==2&&!behind){Tell("供能仍在运转");return;}
                Locks++;Charge=0;attempts=0;toastEnd=0;ClearAdds();Sound("unlock");Warp(0,0);
                if(Locks==GateCount)SetPlatforms(false);
                Next(Step.Return,.9f);
            }else if(target==boss&&Phase==Step.Opening&&Locks==GateCount){
                Life=Mathf.Max(0,Life-Mathf.Max(1,damage));flash=.13f;
                if(Life==0)Next(Step.Bow,1.05f);
            }
        }
        void Damage(float x,float y,float width,float height)
        {
            if(hit)return;
            var area=new Bounds(new Vector3(Centre+x,y,0),new Vector3(width,height,2));
            if(area.Intersects(player.bounds)&&hp.TryTakeDamage(area.center))hit=true;
        }
        void Star(float x,float age){
            if(age<.85f||age>=1.05f||hit)return;
            Vector2 p=new Vector2(Centre+x,.04f);
            if(player.bounds.SqrDistance(p)<=1.21f&&hp.TryTakeDamage(p))hit=true;
        }
        void GroundAttack()
        {
            if(slot==0)fast=Life<=9;
            if(slot==0)Next(Step.Line,2.12f);
            else if((slot==1)==fast)Next(Step.Rush,2.28f);
            else Next(Step.Stars,2.48f);
        }
        void Opening(float seconds){last=Phase;Next(Step.Opening,seconds);}
        void Tick(float dt)
        {
            elapsed+=dt;t+=dt;flash-=dt;
            if(transit>0){
                if(Phase==Step.Choose && t-dt+transit>duration+.0001f){Expire();return;}
                transit=Mathf.Max(0,transit-dt);
                if(transit==0){
                    actor.enabled=true;
                    // Order the two events by their actual deadlines, even if both
                    // fall inside the same fixed update.
                    if(Phase==Step.Choose){EnterChamber();return;}
                    if(Phase==Step.Operate&&Remaining>0)Warp(toRoom,transferX);
                }
            }
            bool done=Remaining<.0001f;
            Patterns(false);
            switch(Phase){
                case Step.Shield:break;
                case Step.Choose:if(done)Expire();break;
                case Step.Fault:if(done)ResetShield();break;
                case Step.Operate:Operate(dt);break;
                case Step.Return:
                    if(done){if(Locks<GateCount)ResetShield();else Next(Step.Land,1.6f);}break;
                case Step.Land:
                    if(done){actor.enabled=true;slot=0;enemyX=3.25f;Next(Step.Approach,.8f);}break;
                case Step.Approach:
                    if(Mathf.Abs(X-enemyX)>3)enemyX=Mathf.MoveTowards(enemyX,X,dt*2.6f);
                    face=X<enemyX?-1:1;
                    if(done)GroundAttack();break;
                case Step.Line:
                    if(t<.45f)face=X<enemyX?-1:1;
                    if(done)Opening(1.6f);break;
                case Step.Stars:
                    if(t>=.65f&&!secondMarked){star2=X;secondMarked=true;}
                    Star(star1,t);if(secondMarked)Star(star2,t-.65f);
                    if(done)Opening(1.8f);break;
                case Step.Rush:
                    if(t<.45f)face=X<enemyX?-1:1;
                    if(t>=.95f&&t<1.53f){
                        enemyX=Mathf.Lerp(origin,DashEnd,Mathf.Clamp01((t-.95f)/.54f));
                        Damage(enemyX,.5f,1.3f,1);
                    }
                    if(done)Opening(2.2f);break;
                case Step.Opening:if(done){slot=(slot+1)%3;Next(Step.Approach,.8f);}break;
                case Step.Bow:if(done){enemyX=.95f;Next(Step.Reward,float.PositiveInfinity);}break;
                case Step.Reward:
                    if(!Token&&Near(2.65f)){Token=true;Sound("aqua");Tell("已习得同频呼噜，回到核心旁按 E");}
                    if(!healed&&Near(-2.65f)&&!hp.IsDead&&hp.CurrentLives<PlayerTestHealth.MaxLives){
                        RestoreLives();healed=true;Sound("amber");
                    }
                    break;
                case Step.Share:
                    skip=Input.GetKey(KeyCode.E)?skip+dt:0;
                    if(done||skip>=1)Next(Step.End,0);break;
            }
        }
        float DashEnd=>face*7.15f;
        void Pause()
        {
            if(!paused){oldScale=Time.timeScale;Time.timeScale=0;actor.enabled=false;}
            else {Time.timeScale=oldScale;actor.enabled=Phase!=Step.Share&&Phase!=Step.End&&Phase!=Step.Land&&transit<=0;}
            paused=!paused;
        }
        void Update()
        {
            if(Input.GetKeyDown(KeyCode.Escape)&&!hp.IsDead&&Phase!=Step.End)Pause();
            if(paused)return;
            if(hp.IsDead){
                if(Input.GetKeyDown(KeyCode.R))RetryFight();
                return;
            }
            if(Input.GetKeyDown(KeyCode.E)&&Remaining>0)Use();
        }
        void FixedUpdate(){if(!hp.IsDead&&!paused&&Phase!=Step.End)Tick(Time.fixedDeltaTime);}
    }
}
