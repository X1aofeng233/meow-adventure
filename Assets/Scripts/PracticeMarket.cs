using static System.Math;
using static Paws.Motor;

namespace Paws {
public sealed partial class Game {
    internal Foe marketClaw,marketEdge;
    internal float marketPushAge;
    public bool MarketClawed {get;private set;}
    public bool MarketRolled {get;private set;}
    public bool MarketPushed {get;private set;}
    public float MarketRunnerTime {get;private set;}
    internal float RunnerLocalX=>23.73f-Max(0,MarketRunnerTime-.61f)*4.28f;

    void SetupMarket(){
        // The original yarn collectible stays at the stall. It never enters
        // the roll lesson, whose moving actor cannot be killed with a claw.
        if(!devices.Exists(d=>d.key=="yarn"))
            devices.Add(new Device(new Node{id="market-yarn",name="毛线球",kind="道具",x=LessonX(1.31f),y=LessonY(0)}));
        marketClaw=PracticeCat(20.35f,0);
        marketEdge=PracticeCat(28.17f,0);
    }
    bool BeforeMarket(Keys k)=>false;
    void ResetMarket(){
        MarketRunnerTime=0;
        if(!MarketPushed)ResetMarketTarget(marketEdge);
    }
    static void ResetMarketTarget(Foe cat){
        cat.x=cat.data.x;cat.y=cat.data.y;cat.hp=cat.max;
        cat.respawn=cat.push=cat.vy=cat.flash=cat.stun=0;
        cat.pushed=cat.kicked=cat.tagged=cat.moving=false;
        cat.defeatedAt=cat.hurtAt=-10;
    }
    void StepMarket(Keys k){
        float x=LocalX,y=LocalY;
        if(p.floor!=null){
            if(x>=26.7f&&y<.1f)Checkpoint(27.05f,0);
            else if(x>=20.45f&&y<.1f)Checkpoint(20.6f,0);
            else if(x>=17.35f&&y<.1f)Checkpoint(19.1f,0);
            else if(x>=8&&x<=13.1f&&y>2.55f)Checkpoint(10.1f,2.6f);
            else if(x>=5.5f&&x<13.5f&&y<.1f&&PracticeX<LessonX(8))Checkpoint(6.7f,0);
        }
        if(x>=13.3f&&x<15.95f&&y<-.32f){
            Retry("在条纹棚右端起跳，再跳一次翻墙","Jump twice from the end of the awning.");
            return;
        }
        if(x>29.3f&&y<-.35f){
            Retry("网兜接住啦，向右再跳一次","The net caught you. Jump to the right.");
            return;
        }

        // The claw dummy absorbs the real combo, including both halves of J3.
        // Keep it in range and suppress the old street's automatic respawn.
        if(!MarketClawed){
            marketClaw.x=marketClaw.data.x;marketClaw.push=0;
            if(marketClaw.Dead){
                marketClaw.respawn=0;MarketClawed=true;
                Praise("连抓成功！向右走","Combo complete! Head right.");
            }
        }
        if(!MarketRolled&&MarketRunnerTime==0&&x>=20.45f&&x<23.65f&&p.floor!=null){
            MarketRunnerTime=.001f;Sfx("发现目标");
        }
        if(MarketRunnerTime>0){
            MarketRunnerTime+=Dt;
            if(!MarketRolled&&Abs(x-RunnerLocalX)<.76f&&y<.65f){
                if(act=="roll"&&actTime<=.1801f){
                    MarketRolled=true;
                    Praise("躲开了！","Nice dodge!");
                }else{
                    Checkpoint(20.6f,0);
                    Retry("等敌猫靠近，按 Shift 翻滚","Press Shift as the cat approaches.");
                    return;
                }
            }
            if(RunnerLocalX<17.7f)MarketRunnerTime=0;
        }
        if(MarketPushed){marketPushAge+=Dt;return;}
        if(marketEdge.Dead)return;
        if(marketEdge.kicked&&marketEdge.x>marketEdge.data.x){
            // Only a right-facing K can send this cat into the net. Retire
            // the actor locally rather than triggering a combat pit reward.
            MarketPushed=true;foes.Remove(marketEdge);
            Praise("推得好！向右跳过缺口","Good push! Jump across the gap.");
        }else if(marketEdge.hp<marketEdge.max||marketEdge.kicked){
            marketEdge.hp=0;marketEdge.respawn=1;marketEdge.push=0;
            marketEdge.pushed=marketEdge.kicked=false;marketEdge.defeatedAt=sceneTime;
            Praise("松开 J，站在猫左边按 K","Release J. Push with K from the left.");
        }
    }
    public string MarketTip(bool en){
        float x=LocalX;
        if(x<2.8f)return en?"A / D   Walk to the low step":"A / D 左右移动，靠近矮台";
        if(x<6.5f)return en?"Space   Jump over the step":"空格跳过矮台，继续向右";
        if(x<13.42f&&LocalY<2.55f)return en?"Space twice   Jump onto the awning":"连按两次空格，跳上条纹棚";
        if(x<15.95f)return en?"Double jump from the end of the awning":"从条纹棚右端二段跳，翻过高墙";
        if(x<18.6f)return en?"D   Approach the practice cat":"按 D 靠近练习猫";
        if(x<20.45f&&!MarketClawed)return en?"Hold J for a claw combo":"按住 J 连抓练习猫";
        if(x<20.45f)return en?"D   Walk to the paw":"往右走到爪印处";
        if(x<23.84f&&!MarketRolled)return en?"Shift   Roll past the charging cat":"敌猫迎面跑来，按 Shift 翻滚";
        if(x<25.4f)return en?"Space   Jump over the step":"按空格越过矮台";
        if(!MarketPushed&&x<28.6f)return en?"Push with K from the cat's left":"站到猫左侧，面朝右按 K 推击";
        return en?"Jump across to the alley":"向右跳过缺口，进入后巷";
    }
}

public sealed partial class WorldView {
    void PracticeMarketView(){
        if(!g.MarketClawed)Tag(g.marketClaw.x,g.marketClaw.y+1.35f,"J  练习",Gold);
        float age=g.MarketRunnerTime,runner=g.LessonX(g.RunnerLocalX),ground=g.LessonY(0);
        if((age>0||!g.MarketRolled&&g.LocalX<23.65f)&&Seen(runner,ground)){
            Paint(glow,runner,ground,.95f,.14f,A(Ink,.78f));
            ArtAt(age>.61f?"E01walk":"E01",runner,ground,.81f,0,t,-1,null,true);
            if(age>0&&age<=.61f)ArtAt("foe/spot",runner,ground+.96f,.46f,0,age);
            if(!g.MarketRolled&&age>0)Tag(g.LessonX(22.16f),ground+1.85f,"Shift",Gold);
        }
        if(!g.MarketPushed){
            if(!g.marketEdge.Dead&&g.LocalX>23.3f)Tag(g.marketEdge.x,g.marketEdge.y+1.36f,"K  推落",Gold);
        }else if(g.marketPushAge<1.2f){
            float u=UnityEngine.Mathf.Clamp01(g.marketPushAge/.4f);
            float v=UnityEngine.Mathf.Clamp01((g.marketPushAge-.17f)/.32f);
            float alpha=UnityEngine.Mathf.Clamp01((1.2f-g.marketPushAge)*4);
            ArtAt("E01hurt",g.LessonX(28.17f+u*2.16f),ground-v*v*1.41f,.81f,0,g.marketPushAge,-1,A(Cream,alpha),true);
        }
    }
}
}
