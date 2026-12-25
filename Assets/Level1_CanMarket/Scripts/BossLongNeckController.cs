using System.Collections;
using UnityEngine;
using Level2ManboForest;

namespace Level1CanMarket
{
    // Market guardian, team specification v1.5 section 7.1.
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class BossLongNeckController : CombatTestDummy, IDamageable
    {
        [Header("Long-Neck Guardian Stats")]
        public int maxHits = 15;
        public int phase2Threshold = 8;
        public float WindowLeft { get; private set; }
        public bool Opening => isOpening;
        public bool Switching { get; private set; }
        bool second;
        Sprite[] jump, sweep, rest, jumpFx, sweepFx, turnFx;
        SpriteRenderer fx;
        static Sprite[] Frames(string name,int n)
        {
            var sprites=new Sprite[n];
            for(int i=0;i<n;i++)sprites[i]=Resources.Load<Sprite>("Market/"+name+(i+1).ToString("00"));
            return sprites;
        }
        private const float BaseScale = 1.18f;
        private int facing = -1;
        private bool isOpening;


        private bool defeatedTriggered;

        private HajimiPlayerController player;
        private PlayerTestHealth playerHealth;
        private TextMesh statusText;
        private GameObject telegraphObj;
        private GameObject goldenPawObj;

        public override bool IsDead { get { return initialized && remainingHits <= 0; } }

        protected override void Awake()
        {
            hitsToDefeat = maxHits;
            fallBelowY = -8f;
            gameObject.layer = 7; // Enemy
            gameObject.tag = "Boss";
            if (visual == null)
            {
                visual = GetComponentInChildren<SpriteRenderer>();
                if (visual == null)
                {
                    visual = gameObject.AddComponent<SpriteRenderer>();
                    Sprite art = Resources.Load<Sprite>("Level1Art/BossLongNeck");
                    visual.sprite = art != null ? art : Level2SpriteFactory.GetSquare();
                    visual.sortingOrder = 12;
                }
            }
            originalColor = Color.white;
            visual.color = originalColor;
            base.Awake();
            CreateLabelsAndIndicators();
            jump=Frames("Jump",5);
            sweep=Frames("Sweep",3);
            rest=Frames("Rest",2);
            jumpFx=Frames("FXJump",16);
            sweepFx=Frames("FXSweep",16);
            turnFx=Frames("FXAgain",16);
            fx=new GameObject("Guardian cue").AddComponent<SpriteRenderer>();
            fx.transform.SetParent(transform,false);
            fx.sortingOrder=16;
        }

        private void CreateLabelsAndIndicators()
        {
            GameObject go = new GameObject("LongNeckLabel");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            statusText = go.AddComponent<TextMesh>();
            statusText.anchor = TextAnchor.MiddleCenter;
            statusText.alignment = TextAlignment.Center;
            statusText.fontSize = 24;
            statusText.characterSize = 0.08f;
            statusText.color = new Color(1f, 0.95f, 0.78f, 1f);
            statusText.text = "夜市守护者 · 长颈猫";

            goldenPawObj = new GameObject("GoldenPawWeakspot");
            goldenPawObj.transform.SetParent(transform, false);
            goldenPawObj.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            SpriteRenderer psr = goldenPawObj.AddComponent<SpriteRenderer>();
            Sprite pawArt = Resources.Load<Sprite>("Level1Art/GoldenPaw");
            psr.sprite = pawArt != null ? pawArt : Level2SpriteFactory.GetCircle();
            psr.color = new Color(1f, 0.88f, 0.25f, 1f);
            psr.sortingOrder = 18;
            goldenPawObj.SetActive(false);
        }

        protected override void Start()
        {
            base.Start();
            player = FindObjectOfType<HajimiPlayerController>();
            playerHealth = FindObjectOfType<PlayerTestHealth>();
            GameEvents.RaiseBossHPChanged(remainingHits, maxHits, 1);
            StartCoroutine(GuardianLoop());
        }

        public override void ReceiveHit(int comboStep, int hitDamage = 1)
        {
            if (IsDead) return;
            TakeDamage(Mathf.Max(1, hitDamage), Vector2.zero, false, false);
        }

        public override void Push(int direction, float speed, float upSpeed, PlayerExtraActions source)
        {
            if (IsDead) return;
            flashUntil = Time.time + 0.08f;
        }

        public void TakeDamage(int damage, Vector2 knockback, bool isTerrainKill = false, bool isBomb = false)
        {
            if (IsDead || !isOpening || Switching || Time.timeScale==0) return;
            remainingHits=Mathf.Max(second ? 0 : phase2Threshold, remainingHits-Mathf.Max(1,damage));
            if(!second && remainingHits==phase2Threshold) isOpening=false;
            flashUntil = Time.time + 0.14f;
            int phase = remainingHits <= phase2Threshold ? 2 : 1;
            GameEvents.RaiseBossHPChanged(remainingHits, maxHits, phase);

            if (remainingHits <= 0)
            {
                HandleDefeated();
            }
        }

        private void HandleDefeated()
        {
            if (defeatedTriggered) return;
            defeatedTriggered = true;
            StopAllCoroutines();
            isOpening=false;
            WindowLeft=0;
            fx.enabled=false;
            ClearTelegraph();
            if (goldenPawObj != null) goldenPawObj.SetActive(false);
            if (visual != null) visual.color = new Color(0.75f, 1f, 0.8f, 1f);
            SetStatus("长颈猫铺平摊布，交出夜市信物！");
            Level1DemoUI.ShowHint("击败长颈猫！获得【探爪冲刺】奖励与 +20 鱼干币");
            GameEvents.RaiseLevelCleared("Level1_BossArena");
        }

        protected override void Update()
        {
            if (IsDead) return;
            if (visual != null)
            {
                if (Time.time < flashUntil) visual.color = Color.red;
                else if (isOpening) visual.color = new Color(1f, 0.96f, 0.72f, 1f);
                else visual.color = originalColor;
            }
        }

        protected override void FixedUpdate() { }

        void SetBossFrame(Sprite s, float normMult = 1f)
        {
            if (visual == null || s == null) return;
            visual.sprite = s;
            float sc = BaseScale * normMult;
            transform.localScale = new Vector3(sc, sc, 1f);
            if (fx != null) fx.transform.localScale = new Vector3(1f / sc, 1f / sc, 1f);
        }

        void Pose(float x,float floor=0)
        {
            transform.position=new Vector3(x,floor+1.12f,0);
            visual.flipX=facing<0;
            goldenPawObj.transform.localPosition=new Vector3(facing*.8f,1.02f,0);
            GetComponent<BoxCollider2D>().offset=new Vector2(facing*.8f,-.35f);
        }

        IEnumerator GuardianLoop()
        {
            int side=1, misses=0;
            bool first=true;
            SetBossFrame(sweep[0], 1.0f);
            Pose(side*6.6f);
            yield return new WaitForSeconds(1.2f);
            while(!IsDead)
            {
                facing=-side;
                Pose(side*6.6f);
                if(!first)
                {
                    yield return Sweep();
                    yield return new WaitForSeconds(.65f);
                }
                first=false;
                yield return Dive(false);
                if(second) yield return Dive(true);
                int before=remainingHits;
                isOpening=true;
                goldenPawObj.SetActive(true);
                SetBossFrame(rest[0], 1.0f);
                SetStatus("低头破绽");
                Level1DemoUI.ShowHint("金色爪印亮起   回身连按 J");
                float window=second?2.2f:2f;
                if(misses>=2)
                {
                    fx.sprite=goldenPawObj.GetComponent<SpriteRenderer>().sprite;
                    fx.transform.position=transform.position+new Vector3(facing*.8f,-.82f);
                }
                for(WindowLeft=window;WindowLeft>0 && isOpening;WindowLeft-=Time.deltaTime)
                {
                    SetBossFrame(rest[0], 1.0f);
                    yield return null;
                }
                WindowLeft=0;
                fx.sprite=null;
                isOpening=false;
                goldenPawObj.SetActive(false);
                misses=remainingHits==before?misses+1:0;
                side=-side;
                if(!second && remainingHits==phase2Threshold)
                {
                    second=true;
                    Switching=true;
                    SetStatus("第二阶段");
                    Level1DemoUI.ShowHint("第二阶段   躲过两扑再打");
                    Time.timeScale=0;
                    for(float t=0;t<.8f;t+=Time.unscaledDeltaTime) yield return null;
                    Time.timeScale=1;
                    Switching=false;
                }
                else
                {
                    SetStatus("换边");
                    Level1DemoUI.ShowHint(misses>=2?"等它低头，再抓！":"看横线   准备起跳");
                    facing=-side;
                    Pose(side*6.6f);
                    SetBossFrame(sweep[0], 1.0f);
                    yield return new WaitForSeconds(.9f);
                }
            }
        }

        IEnumerator Sweep()
        {
            SetStatus("摊前横扫");
            Level1DemoUI.ShowHint("横扫   Space 跳过地面红线");
            SetBossFrame(sweep[0], 1.0f);
            float start=-facing*8;
            ShowTelegraph(new Vector2(start+facing*4,.375f),new Vector2(8,.75f),new Color(1,.25f,.1f,.42f));
            yield return new WaitForSeconds(.8f);
            for(float t=0;t<.65f;t+=Time.deltaTime)
            {
                float u=t/.65f,x=start+facing*8*u;
                SetBossFrame(sweep[u<.6f?1:2], 1.0f);
                float edge=Mathf.Lerp(-facing*6.6f,0f,u);
                Pose(edge);
                ShowTelegraph(new Vector2(x,.375f),new Vector2(.8f,.75f),Color.red);
                Effect(sweepFx,u,x,0);
                var bounds=player.GetComponent<BoxCollider2D>().bounds;
                if(bounds.min.y<.75f && Mathf.Abs(bounds.center.x-x)<.75f)
                    playerHealth.TryTakeDamage(transform.position);
                yield return null;
            }
            ClearTelegraph();
            fx.sprite=null;
        }

        void Effect(Sprite[] clip,float u,float x,float y)
        {
            fx.sprite=clip[Mathf.Min(15,(int)(u*16))];
            fx.flipX=facing<0;
            fx.transform.position=new Vector3(x,y+.75f,0);
        }

        IEnumerator Dive(bool turn)
        {
            float wind=turn?.85f:1f, follow=turn?.4f:.5f;
            Vector2 from=transform.position;
            float x=0,y=0;
            SetStatus(turn?"回身再扑":"长颈探扑");
            Level1DemoUI.ShowHint(turn?"再扑一次   Shift 穿过落点":"红圈锁定   移开或 Shift 翻滚");
            for(float t=0;t<wind;t+=Time.deltaTime)
            {
                if(t<follow)
                {
                    x=Mathf.Clamp(player.transform.position.x,-6,6);
                    y=Mathf.Abs(x)>=5.4f && player.transform.position.y>1.5f?1.5f:0;
                    facing=x<from.x?-1:1;
                    Pose(from.x,from.y-1.12f);
                }
                if (t < .1f) SetBossFrame(jump[0], 1.24f);
                else if (t < wind - .1f) SetBossFrame(jump[1], 1.20f);
                else SetBossFrame(jump[2], 1.16f);
                Effect(turn?turnFx:jumpFx,t/wind,x,y);
                ShowTelegraph(new Vector2(x,y+.1f),new Vector2(2.4f,.18f),
                    t<follow?new Color(1,.8f,.15f,.55f):Color.red);
                yield return null;
            }
            ClearTelegraph();
            fx.sprite=null;
            SetBossFrame(jump[3], 1.0f);
            float target=x-facing*.8f;
            for(float t=0;t<.35f;t+=Time.deltaTime)
            {
                float u=t/.35f;
                Pose(Mathf.Lerp(from.x,target,u),Mathf.Lerp(from.y-1.12f,y,u));
                Vector2 head=(Vector2)transform.position+new Vector2(facing*.8f,-.44f);
                if(player.GetComponent<BoxCollider2D>().bounds.Intersects(new Bounds(head,new Vector3(.95f,1,2))))
                    playerHealth.TryTakeDamage(head);
                yield return null;
            }
            Pose(target,y);
            Vector2 point=new Vector2(x,y);
            if(Vector2.Distance(player.GetComponent<BoxCollider2D>().ClosestPoint(point),point)<=1.2f)
                playerHealth.TryTakeDamage(point);
        }

        private void ShowTelegraph(Vector2 center, Vector2 size, Color color)
        {
            if (telegraphObj == null)
            {
                telegraphObj = new GameObject("LongNeckTelegraph");
                SpriteRenderer sr = telegraphObj.AddComponent<SpriteRenderer>();
                sr.sprite = Level2SpriteFactory.GetSquare();
                sr.sortingOrder = 14;
            }
            telegraphObj.transform.position = new Vector3(center.x, center.y, 0f);
            telegraphObj.transform.localScale = new Vector3(size.x, size.y, 1f);
            telegraphObj.GetComponent<SpriteRenderer>().color = color;
        }

        private void ClearTelegraph()
        {
            if (telegraphObj != null)
            {
                Destroy(telegraphObj);
                telegraphObj = null;
            }
        }

        private void SetStatus(string text)
        {
            if (statusText != null) statusText.text = text;
        }
    }
}
