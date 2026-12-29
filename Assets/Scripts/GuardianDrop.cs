namespace Paws {
public sealed partial class Game {
    public const float Release=.42f, Touchdown=1.32f, RewardReveal=1.54f, ReadyAt=1.72f;
    public float DropAge{get;private set;}
    public float ShardX{get;private set;}
    public float ShardY{get;private set;}
    public float StartX{get;private set;}
    public float StartY{get;private set;}
    // Each level has two distinct bits. Devices owns the map bit, this is the other.
    int GuardianBit=>1<<(2*L-1);
    public bool NeedShard=>won && b!=null && L<=4 && page!=Page.Gift && (r.mask&GuardianBit)==0;
    public bool ShowingRewards=>!NeedShard || DropAge>=RewardReveal;

    void ReleaseShard(){
        DropAge=0;
        StartX=b.x; StartY=b.y+.70f;
        // Mirror the landing for a finish on the opposite side of the room.
        // Wu's platforms are above the river. The other drops land on the floor.
        float x=L switch {
            1=>b.x<0?-4.48f:4.48f,
            2=>b.x>0?5.8f:-5.8f,
            3=>b.x<9?9.48f:16.52f,
            _=>b.x<0?-2.62f:2.62f
        };
        var floor=Motor.Ground(tiles,x,L==2?3.6f:0);
        if(floor==null){
            floor=p.floor??Motor.Ground(tiles,RewardX,0);
            x=floor==null?RewardX:Motor.Clamp(p.x,floor.x+.4f,floor.x2-.4f);
        }
        ShardX=x;
        ShardY=floor?.y??0;
        if(L<=2)Tell("鱼干币 +"+(L==1?"20":"24"),1.45f);
        else toast=0;
    }
    void AdvanceShard(){
        if(!NeedShard)return;
        var last=DropAge;
        DropAge+=Motor.Dt;
        if(last<Touchdown && DropAge>=Touchdown)Sfx("星晶_01");
    }
    void CheckShard(){
        if(!NeedShard || DropAge<ReadyAt || !Near(ShardX,ShardY,.78f))return;
        r.mask|=GuardianBit;
        Fx("guardianPickup",ShardX,ShardY);
        Sfx("九命碎片");
        toast=0;
    }
}
}
