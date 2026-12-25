using System;
using System.Collections;
using UnityEngine;

namespace Meow05
{
    public enum Kind { Portal, Pipe, Release, Bell, Shop, End }
    [Serializable]
    public class Station
    {
        public Transform node;
        public Kind kind;
        public int number;
        public bool exit;
        public Vector2 Landing => (Vector2)node.position + Vector2.up*.56f;
    }

    // All positions are read from the scene. Move an entire platform group or a station in Edit mode.
    public class Route:MonoBehaviour
    {
        public Camera cam;
        public HajimiPlayerController actor;
        public Station[] stations;
        public Transform[] buckets;
        public CombatTestDummy[] targets;
        public GameObject[] locks;
        readonly int[] left=new int[3];
        readonly int[] zoneTotals=new int[3];
        int[] zones;
        public int ZoneOf(int target)=>zones[target];
        public int Remaining(int zone)=>left[zone];
        int Zone(float x)=>x<40?0:x<75?1:2;
        void CheckLocks(bool quiet=false)
        {
            Array.Clear(left,0,left.Length);
            for(int i=0;i<targets.Length;i++)if(targets[i]&&!targets[i].IsDead)left[zones[i]]++;
            for(int i=0;i<locks.Length;i++){
                bool closed=left[i]>0;
                if(locks[i].activeSelf==closed)continue;
                locks[i].SetActive(closed);
                if(!closed&&!quiet)Toast("第 "+(i+1)+" 区已清空，限制解除");
            }
        }
        [HideInInspector] public Transform press;
        public CycleTrap[] traps;
        public TwinGunners guns;
        Rigidbody2D body;
        PlayerExtraActions extra;
        PlayerTestHealth hp;
        Station nearby;
        Font font;
        GUIStyle style;
        Vector2 start;
        Vector3[] bucketStarts;
        readonly bool[] dropped=new bool[3];
        readonly float[] cooldown=new float[8];
        readonly bool[] used=new bool[8];
        string notice;
        float noticeEnd, bellEnd;
        bool finished, snap;
        string[] names;
        int lastPortal;
        void Start()
        {
            body=actor.GetComponent<Rigidbody2D>();extra=actor.GetComponent<PlayerExtraActions>();
            hp=actor.GetComponent<PlayerTestHealth>();start=extra.SpawnPosition; snap=true;
            bucketStarts=Array.ConvertAll(buckets,t=>t.position);
            // Membership stays fixed even if a kick moves a target across a boundary.
            zones=Array.ConvertAll(targets,t=>Zone(t.transform.position.x));
            foreach(int z in zones)zoneTotals[z]++;
            CheckLocks(true);
            names=Array.ConvertAll(targets,t=>t.name.Split(' ')[0]);
            font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","Microsoft YaHei UI","SimHei","Arial"},24);
        }
        void OnDestroy(){if(font)Destroy(font);}
        void Toast(string message,float seconds=2.2f){notice=message;noticeEnd=Time.time+seconds;}
        void Place(Vector2 to)
        {
            actor.ResetTestActions();body.velocity=Vector2.zero;body.position=to;actor.transform.position=to;
            extra.spawnPoint.position=to;nearby=null;snap=true;
        }
        void Restart()
        {
            StopAllCoroutines();extra.spawnPoint.position=start;hp.ResetCombatTest();
            for(int i=0;i<3;i++){dropped[i]=false;buckets[i].position=bucketStarts[i];buckets[i].gameObject.SetActive(true);}
            Array.Clear(used,0,8);Array.Clear(cooldown,0,8);CheckLocks(true);finished=false;bellEnd=0;
            foreach(var h in traps)h.Restart();
            guns.ResetPair();
            lastPortal=0;Place(start);Toast("已回到入口");
        }
        void Update()
        {
            if(Input.GetKeyDown(KeyCode.Backspace)){Restart();return;}
            if(Input.GetKeyDown(KeyCode.R)){
                if(hp.IsDead){Restart();return;}
                extra.ResetAll();Place(extra.SpawnPosition);Toast("返回最近的安全落点");return;
            }
            if(hp.IsDead || extra.IsPitSequence){nearby=null;return;}
            nearby=null;
            float distance=1.18f;
            foreach(var s in stations){
                if(s.kind==Kind.Release&&dropped[s.number])continue;
                float d=Vector2.Distance(body.position,s.Landing);
                if(d<distance){nearby=s;distance=d;}
            }
            if(Input.GetKeyDown(KeyCode.E)&&nearby!=null&&actor.IsGrounded&&!actor.IsAttacking&&!extra.BlocksController)
                Interact(nearby);
            if(body.position.x>162.8f&&actor.IsGrounded&&extra.SpawnPosition.x<162)
                extra.spawnPoint.position=new Vector3(166,4.56f,0);
        }

        void Interact(Station s)
        {
            int i=s.number;
            if(s.kind==Kind.Portal||s.kind==Kind.Pipe){
                if(Time.time<cooldown[i])return;
                Station dest=Array.Find(stations,b=>b.kind==s.kind&&b.number==i&&b.exit!=s.exit);
                if(dest==null||Physics2D.OverlapBox(dest.Landing+new Vector2(.042f,-.26f),new Vector2(.59f,.51f),0,1<<6)){
                    Toast("出口受阻");return;
                }
                Place(dest.Landing);hp.ProtectLanding(.3f);cooldown[i]=Time.time+(i==0?.6f:1.5f);
                if(i>0){used[i]=true;lastPortal=i;}
                Toast((i==0?"双向管道":"TP"+i)+"   /   落点已记录",1.25f);
                Debug.Log("[Meow05] "+s.node.name+" -> "+dest.node.name+" "+dest.Landing);
            }
            else if(s.kind==Kind.Release){
                dropped[i]=true;
                StartCoroutine(Drop(i));
            }
            else if(s.kind==Kind.Bell){bellEnd=Time.time+5;Toast("铃已响，走 TP3 上台放桶");}
            else if(s.kind==Kind.Shop){Toast("商店占位   ·   继续向右测试终点");}
            else if(s.kind==Kind.End){
                finished=true;Debug.Log("[Meow05] End reached");
            }
        }
        IEnumerator Drop(int i)
        {
            Vector3 from=bucketStarts[i];var tr=buckets[i];
            Toast("吊桶下落");
            yield return new WaitForSeconds(.35f);
            for(float f=0;f<1;f+=Time.deltaTime/.35f){tr.position=from+Vector3.down*(3.2f*f*f);yield return null;}
            tr.position=from+Vector3.down*3.2f;int count=0;
            foreach(var t in targets){
                Vector2 d=t.transform.position-tr.position;
                if(!t.IsDead&&Mathf.Abs(d.x)<1.6f&&Mathf.Abs(d.y)<.85f){
                    if(names[Array.IndexOf(targets,t)]=="精英")t.ReceiveHit(1,4);
                    else t.DefeatByEnvironment();
                    count++;
                }
            }
            Toast("吊桶命中 "+count+" 个目标");
            yield return new WaitForSeconds(.25f);tr.gameObject.SetActive(false);
        }
        public bool AtBell(CombatTestDummy t)
        {
            var p=t.transform.position;
            return bellEnd>Time.time && p.x>=47&&p.x<=60&&p.y<=0&&p.y>=-1;
        }
        void FixedUpdate()
        {
            if(bellEnd>Time.time){
                foreach(var t in targets){
                    var b=t.GetComponent<Rigidbody2D>();Vector2 p=b.position;
                    if(t.IsDead||!AtBell(t))continue;
                    float x=bucketStarts[1].x+(t==targets[7]?.4f:-.4f);
                    b.velocity=new Vector2(Mathf.Clamp((x-p.x)*10,-3,3),b.velocity.y);
                }
            }
        }
        void LateUpdate()
        {
            if(!cam||!actor)return;
            CheckLocks();
            Vector3 p=actor.transform.position;
            var desired=new Vector3(p.x+1.3f,p.y+1.18f,-10);
            if(snap||Vector3.Distance(cam.transform.position,desired)>9)cam.transform.position=desired;
            else cam.transform.position=Vector3.Lerp(cam.transform.position,desired,1-Mathf.Exp(-10*Time.deltaTime));
            snap=false;
        }
        string Goal()
        {
            Vector2 p=body.position;
            if(finished)return "已到首领房门口   /   Backspace 重新开始";
            if(p.x<12)return "走近 TP1，按 E 跨过断层";
            if(p.x>162)return "商店右侧是终点，按 E 确认";
            int z=Zone(p.x);
            string count="区域 "+(z+1)+"   剩余 "+left[z]+"/"+zoneTotals[z]+"    ";
            if(left[z]==0)return count+(z==1?"已解锁，沿下层向右穿闸":"已解锁，向右越墙");
            if(p.x<40)return count+(p.y<6?"绿台可上穿，TP2 去上层":"清理上下两层，Tab 查看敌人");
            if(p.x<75){
                if(p.y>8){
                    if(p.x<51&&!dropped[1])return count+"放桶后向右，进入检修道";
                    if(p.x>69)return count+"清敌后，从左边落回铃铛台";
                    return count+"等红光熄灭，再向右通过";
                }
                if(p.x>67)return count+(!targets[5].IsDead?"响铃后走 TP3，右上有守卫":"Tab 查看其余敌人");
                return count+"注意下层压板，走右上方 TP3";
            }
            if(p.x<98){
                if(p.y<4)return count+"沿下层 TP4 去右岛";
                return count+(p.y<10?"向右二段跳，再折返向左上":"走 TP6 到精英台");
            }
            if(p.x<130)return count+(p.y<5?"穿过压板区，走 TP5":"穿过精英台，走 TP7");
            return count+"中台向两翼跳，注意远程瞄准";
        }
        string ActionName(Station s)
        {
            switch(s.kind){
                case Kind.Portal:return "TP"+s.number+"  传送";
                case Kind.Release:return "放下吊桶 "+(s.number+1);
                case Kind.Bell:return "响铃聚怪";
                case Kind.Pipe:return "穿过管道";
                case Kind.Shop:return "查看商店";
                default:return "到达首领房门口";
            }
        }
        static void Block(Rect r,Color c){GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;}
        void Write(Rect r,string text,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft){
            style.fontSize=size;style.normal.textColor=color;style.alignment=align;
            GUI.Label(r,text,style);
        }
        void OnGUI()
        {
            if(!body||!font)return;
            if(style==null)style=new GUIStyle{font=font,clipping=TextClipping.Clip};
            float sc=Mathf.Min(Screen.width/960f,Screen.height/540f);
            float w=Screen.width/sc,h=Screen.height/sc;
            Matrix4x4 old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(sc,sc,1));
            Color dark=new Color(.04f,.08f,.14f,.92f),cyan=new Color(.42f,.91f,1),gold=new Color(1,.83f,.45f);
            for(int i=0;i<targets.Length;i++){
                var t=targets[i];if(t.IsDead)continue;
                Vector3 p=cam.WorldToScreenPoint(t.transform.position+Vector3.up*(t is StarEnemy e&&e.species==25?1.38f:1.02f))/sc;
                if(p.x>0&&p.x<w){
                    var mob=t as StarEnemy;
                    string title=mob?mob.Caption:names[i];
                    bool warning=mob&&mob.State==StarEnemy.Phase.Aim;
                    float width=title=="！"?32:48;
                    var rect=new Rect(p.x-width/2,h-p.y-18,width,17);
                    Block(rect,warning?new Color(.78f,.15f,.15f,.96f):dark);
                    Block(new Rect(rect.x,rect.yMax-1,width*(mob?mob.Durability:t.RemainingHits)/t.hitsToDefeat,2),warning?Color.yellow:gold);
                    Write(rect,title+" "+t.RemainingHits,12,Color.white,TextAnchor.MiddleCenter);
                }
            }
            Block(new Rect(0,0,w,52),dark);
            Write(new Rect(18,0,170,52),"05   /   失落喵星",20,cyan);
            Write(new Rect(200,0,w-480,52),Goal(),18,Color.white);
            for(int i=1;i<=7;i++){
                float x=w-259+i*32;
                Write(new Rect(x,0,30,52),i.ToString("00"),16,used[i]?cyan:Color.gray);
                if(i==lastPortal)Block(new Rect(x,43,20,2),cyan);
            }
            string prompt=null;
            if(hp.IsDead)prompt="生命耗尽   /   R 重试";
            else if(nearby!=null&&!finished){
                int i=nearby.number;
                prompt=(nearby.kind==Kind.Portal&&cooldown[i]>Time.time)?
                    "同组冷却   "+(cooldown[i]-Time.time).ToString("0.0")+" s":"[ E ]   "+ActionName(nearby);
            } else if(Time.time<noticeEnd)prompt=notice;
            if(prompt!=null){
                Block(new Rect(w/2-196,h-107,392,39),dark);
                Write(new Rect(w/2-196,h-107,392,39),prompt,18,gold,TextAnchor.MiddleCenter);
            }
            Block(new Rect(0,h-40,w,40),dark);
            Write(new Rect(18,h-40,w-36,40),"A D  移动    空格  二段跳    E  交互    J  攻击    K  蹬踢    R  回位    Backspace  重来    Tab  地图",16,Color.white);
            Write(new Rect(w-132,h-40,116,40),"生命  "+hp.CurrentLives+"/9",16,cyan,TextAnchor.MiddleRight);
            if(Input.GetKey(KeyCode.Tab)){
                var r=new Rect(16,65,w-32,h-119);Block(r,dark);
                float sx=(w-86)/179,sy=(r.height-91)/25;
                foreach(var floor in FindObjectsOfType<BoxCollider2D>()){
                    if(floor.gameObject.layer!=6)continue;
                    var b=floor.bounds;
                    Block(new Rect(43+(b.min.x+2)*sx,116+(17-b.max.y)*sy,b.size.x*sx,Mathf.Max(3,b.size.y*sy)),new Color(.48f,.59f,.68f));
                }
                foreach(var s in stations){
                    var p=s.node.position;
                    if(s.kind==Kind.Portal)Write(new Rect(28+(p.x+2)*sx,93+(17-p.y)*sy,30,22),s.number.ToString(),17,cyan,TextAnchor.MiddleCenter);
                }
                for(int i=0;i<targets.Length;i++){
                    if(targets[i].IsDead)continue;
                    Vector3 pos=targets[i].transform.position;
                    Block(new Rect(39+(pos.x+2)*sx,110+(17-pos.y)*sy,8,8),new Color(1,.35f,.36f));
                }
                foreach(var trap in traps){
                    var loc=trap.transform.position;
                    Block(new Rect(43+(loc.x+2-trap.Width*.5f)*sx,110+(17-loc.y)*sy,trap.Width*sx,5),new Color(1,.6f,.14f));
                }
                foreach(var gate in locks)if(gate.activeSelf){
                    Bounds b=gate.GetComponent<BoxCollider2D>().bounds;
                    Block(new Rect(43+(b.min.x+2)*sx,116+(17-b.max.y)*sy,b.size.x*sx,b.size.y*sy),new Color(.86f,.2f,.24f));
                }
                Block(new Rect(39+(body.position.x+2)*sx,112+(17-body.position.y)*sy,8,8),gold);
                Write(new Rect(35,72,w-70,25),"路线概览     /     黄色为玩家，红点为敌人，红墙待解锁，数字为传送门",16,gold);
            }
            GUI.matrix=old;
        }
    }
}
