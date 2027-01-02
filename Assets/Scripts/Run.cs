using System;
using static System.Math;
namespace Paws {
[Serializable] public class Run {
    public int level=1,hp=9,coins,energy,mask,unlocked,seed;
    public float power,total;
    public float[] cd=new float[4];
    public int[] set=new int[3],quality=new int[3],stars=new int[5];
    public int Count {get{int n=0;for(int i=0;i<9;i++) if((mask&(1<<i))!=0)n++;return n;}}
    public int Suit=>set[0]==set[1]&&set[0]==set[2]?set[0]:0;
    public float Mod(int suit,int slot)=>set[slot]==suit?1+quality[slot]*.25f:0;
    public void Gain(float e){if(power<=0) energy=Min(100,energy+(int)Floor(e*(1+.10f*Mod(5,2))+.50001f));}
    public int Cost(int i)=>power>0?0:(int)Ceiling(new[]{20,30,25,35}[i]*(1-.1*Mod(5,0)));
    public float Cool(int i)=>(float)Round(new[]{5,7,8,8}[i]*(1-.10*Mod(5,1))*(power>0?.5:1),2);
    public bool Valid=>level>=1&&level<=5&&hp>0&&hp<=9&&mask==(1<<(2*(level-1)))-1&&unlocked==level-1&&energy>=0&&energy<=100&&coins>=0&&cd!=null&&cd.Length==4&&quality!=null&&quality.Length==3&&set!=null&&set.Length==3&&stars!=null&&stars.Length==5;
}
public class Store {
    public static readonly string[] Sets={"空","夜市","森林","工坊","霓虹","喵星"},Slots={"头","颈","尾"},Ranks={"普通","稀有","史诗","传说"};
    public static readonly string[,] Effect={{"","", ""},{"爪击距离 +12%","起手 −10%","收招 −10%"},{"地面加速 +20%","空中加速 +20%","落地恢复 −25%"},{"推距 +20%","推击恢复 −20%","机关回能 +25%"},{"闪避冷却 −12%","闪避距离 +10%","闪避擦击 0.5"},{"技能耗能 −10%","技能冷却 −10%","回能 +10%"}};
    public static readonly int[] Heal={1,3,5}, Prices={6,15,22,12,20,32,48},Weights={55,30,12,3};
    public static int Quality(Random random,int min=0){
        int total=0;for(int i=min;i<4;i++)total+=Weights[i];
        int draw=random.Next(total);for(int i=min;i<4;i++){draw-=Weights[i];if(draw<0)return i;}return 3;
    }
    public int[] set=new int[3],rank=new int[3];
    public bool[] sold=new bool[6];
    public bool special,free;
    public int freeSlot=-1;
    public int rolls;
    Random rng;
    Run run;
    public Store(Run r,int seed){rng=new Random(seed);run=r;Fill();}
    void Fill(){for(int i=0;i<3;i++){rank[i]=Quality(rng,run.quality[i]);set[i]=rng.Next(1,6);if(run.set[i]==set[i]&&rank[i]==run.quality[i])set[i]=set[i]%5+1;sold[i+3]=false;}}
    public bool Refresh(){
        if(rolls>=2||run.coins<4*(1+rolls)||free)return false;
        run.coins-=4*(++rolls);Fill();return true;
    }
    public enum Refusal { None, Invalid, Sold, Full, Equipped, Used, Poor }
    public (int set,int rank) Offer(int item,int target){
        if(item<3||item>=6||target<0||target>5)return (0,0);
        int slot=item-3;
        return target!=0&&!sold[item]?(target,run.quality[slot]):(set[slot],rank[slot]);
    }
    public int Price(int item,int target=0){
        if(item<0||item>=6||target<0||target>5||item<3&&target!=0)return -1;
        if(free)return item>=3&&item-3==freeSlot&&target==0?0:-1;
        if(item<3)return Prices[item];
        int q=Offer(item,target).rank;
        return q>=0&&q<4?Prices[3+q]:-1;
    }
    public Refusal Check(int item,int target=0){
        int cost=Price(item,target);
        if(cost<0||run.hp<=0)return Refusal.Invalid;
        if(sold[item])return Refusal.Sold;
        if(target!=0&&special)return Refusal.Used;
        if(item<3){
            if(run.hp>=9)return Refusal.Full;
        }else{
            var (s,q)=Offer(item,target);
            if(s<1||s>5||q<0||q>3)return Refusal.Invalid;
            if(run.set[item-3]==s&&run.quality[item-3]==q)return Refusal.Equipped;
        }
        return run.coins<cost?Refusal.Poor:Refusal.None;
    }
    public bool Buy(int item,int target=0){
        if(Check(item,target)!=Refusal.None)return false;
        int slot=item-3,cost=Price(item,target);
        if(item<3)run.hp=Min(9,run.hp+Heal[item]);
        else {
            var (s,q)=Offer(item,target);
            // Keep the sold card tied to the transaction, even after reopening
            // the shop or changing gear elsewhere. Refresh repopulates the slot.
            if(target!=0){set[slot]=s;rank[slot]=q;}
            run.set[slot]=s;run.quality[slot]=q;special|=target!=0;
        }
        sold[item]=true;run.coins-=cost;return true;
    }
}
public class Foe {
    internal bool naturalOpening,kickFlight,kickFall;
    internal int rushHurts=-1,bucketChain;
    internal bool lostToPit;
    // Contact pose and skid samples never influence the motor or the shield rule.
    internal float pushedAt=-10,pushOrigin,firstHurt=-10,lastContact=-10;
    internal int hitSide,bodyYield;
    internal bool metalSkid;
    public Node data;
    // A presentation sample only. The firing direction is still given by aim.
    public float lockX,lockY;
    public bool hasBellOrigin;
    public float bellOriginX,bellOriginY;
    public float x,y,vy,hp,max,rest,wind,charge,push,lure,wait,aim,sy,flash,stun,danger,respawn,forget;
    public bool escaping,avoidTraps;
    public float refuge,lureCooldown;
    public Device heardBell;
    public float alertedAt=-10,releasedAt=-10,hurtAt=-10,blockedAt=-10,defeatedAt=-10;
    public int face=-1,hit,action;
    public bool aware,shooting,moving,pushed,kicked,knocked,tagged,fromSuper;
    public bool Elite=>data.type==4;
    public bool Shield=>data.type==3&&rest<=0&&stun<=0;
    public bool Dead=>hp<=0;
    public string ArtKey(int level)=>"E"+((level-1)*5+data.type+1).ToString("00");
    public int AttackType(int level)=>Elite?(level<=3?0:level==4?1:2):data.type;
    public float WindTime=>data.type==3?.90f:shooting?.70f:.45f;
    public float LockTime=>data.type==3?.45f:shooting?.25f:.45f;
}
public class Drop {public float x,y;public int slot;public Store shop;public bool taken;}
public class Shot {public float x,y,dx,dy,life,age;public string art;}
public class Device {
    public Node a;
    public string key;
    public float x,y,w,h,t,cd,fall,vy,slideEnd;
    public bool on,used,awake;
    public int phase,iteration,playerHit=-1,inside;
    public float warn,active,reset,safe;
    public float Period=>warn+active+reset+safe;
    public readonly System.Collections.Generic.HashSet<Foe> hits=new System.Collections.Generic.HashSet<Foe>();
    public Device(Node n){
        a=n;x=n.x;y=n.y;w=2;h=.8f;string s=n.name??"";
        if(n.kind=="陷阱"){
            key=s.Contains("尖刺")?"spikes":s.Contains("蒸汽")?"steam":s.Contains("压板")?"press":s.Contains("电板")?"electric":s.Contains("齿轮")?"gear":s.Contains("激光")?"laser":"pulse";
            switch(key){
                case "press":Cycle(.8f,1,.7f,1.5f,2.5f,2.1f);x=n.tx;y=n.ty;break;
                case "steam":Cycle(.7f,.8f,.3f,1.7f,1.5f,2.8f);break;
                case "gear":Cycle(.6f,1.5f,0,.9f,1.4f,1.4f);break;
                case "electric":Cycle(.9f,1.1f,.2f,1.8f,3,.5f);awake=true;t=n.offset;break;
                case "pulse":Cycle(1.2f,.3f,.5f,2.5f,4,2);break;
                case "laser":Cycle(.8f,1,.2f,2,6,1);y+=.1f;break;
                default:Cycle(.6f,.9f,0,1.5f,2,.8f);break;
            }
        }else if(n.kind=="传送")key=s.StartsWith("TP")?"portal":"pipe";
        else if(n.kind=="商人")key="shop";
        else if(n.kind=="出口")key="door";
        else if(n.kind=="闸门")key="flag";
        else if(n.kind=="道具")key=s.Contains("碎片")?"shard":s.Contains("毛线")?"yarn":"mint";
        else if(n.kind=="角色") key=s.Contains("向导")||s.Contains("德")?"guide":"start";
        else if(s.Contains("铃"))key="bell";
        else if(s.Contains("吊桶")){key="barrel";x=n.tx;y=n.ty;w=2.5f;h=1.6f;}
        else if(s.Contains("拉环")||s.Contains("放桶")||s=="拉杆")key="rope";
        else if(s.Contains("踏钮"))key="button";
        else if(s.Contains("推箱"))key="box";
        else if(s.Contains("藤"))key="vine";
        else key="flag";
    }
    void Cycle(float warning,float live,float recovery,float idle,float width,float height){
        warn=warning;active=live;reset=recovery;safe=idle;w=width;h=height;
    }
    // Temporary player collision while the press is down.
    public Tile pressBlock;
    public const float PressHeight=.72f;
    public float HitHalfWidth=>w*.5f+.18f;
    public bool Covers(float px,float py){
        if(key=="pulse")return (px-x)*(px-x)+(py-y)*(py-y)<=4.001f;
        return Abs(px-x)<HitHalfWidth&&py<y+h&&py+.5f>y;
    }
    public bool Usable=>key=="door"||key=="bell"||key=="rope"||key=="pipe"&&!a.exitOnly||key=="portal"||key=="shop"||key=="guide";
}
}
