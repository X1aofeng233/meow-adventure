using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class Adventure {
    static readonly string[] titleBadges={"badge_paw","badge_resume","badge_book","badge_trophy","badge_exit"};
    static readonly string[] titleZh={"开始新局","继续游戏","操作说明","成就","退出游戏"};
    static readonly string[] titleEn={"New Game","Continue","Controls","Achievements","Exit Game"};

    void Menu(){
        if(mode=="menu"){TitleScreen();return;}
        if(mode=="resumeConfirm"||mode=="awards"||mode=="controls"&&previous!="pause")
            Backdrop(stillWater?"StillWater":"StarRiver");
        Veil();
        switch(mode){
            case "pause": PauseScreen();break;
            case "controls": Controls();break;
            case "awards": Awards();break;
            default:
                bool abandon=mode=="giveup";
                ConfirmBox(abandon?Tr("放弃本局？","Abandon run?"):Tr("开始新的冒险？","Start a new game?"),
                    abandon?Tr("本局的入口存档会被清除。","This removes your checkpoint."):
                    Tr("新局会替换已有存档，已获得的成就会保留。","Your checkpoint will be replaced. Achievements will stay."));
                return;
        }
        KeyCap("Esc",523,648,72);
        Text(Tr("返回","Back"),608,648,155,36,20,Grey,0,true);
    }

    void TitleScreen(){
        Backdrop(stillWater?"StillWater":"StarRiver");
        float t=Time.unscaledTime;
        if(!lowFX){
            for(int n=0;n<30;n++){
                float a=Sin(t*(.66f+n%8*.11f)+n);
                if(a>.6f)Ui("spark",412+n*133%845,8+n*117%310,8+n%4*3,8+n%4*3,Pow(a,7)*.8f);
            }
            float z=26+8*Sin(t*2);
            float scale=Max(layer.Width/1280,layer.Height/720);
            Ui("spark",640+(stillWater?222:228)*scale-z/2,360-63*scale-z/2,z,z,.8f);
        }

        Hit("titleLanguage",26,24,98,50,KeyCode.L);
        string lang=State("titleLanguage");
        Ui("tool_"+lang,26,24,98,50);
        int dy=lang=="down"?3:0;
        Ui("mini_globe",34,30+dy,32,32);
        Text(Tr("EN","中文"),66,24+dy,48,44,21,lang=="idle"?Paper:BrassInk,-1,true);
        Tool("titleSound",mute?"mini_mute":"mini_sound",130,24,KeyCode.None);
        Tool("titleFull","mini_max",190,24,KeyCode.F11);
        Tool("titleArt","mini_eye",250,24,KeyCode.None);
        string help=hoverId=="titleLanguage"?Tr("切换语言   L","Language   L"):
            hoverId=="titleSound"?(mute?Tr("开启音效","Sound on"):Tr("关闭音效","Sound off")):
            hoverId=="titleFull"?Tr("切换全屏   F11","Fullscreen   F11"):
            hoverId=="titleArt"?Tr("切换背景","Change scenery"):"";
        if(help!=""){
            Ui("slot_blue",313,26,198,42);
            Text(help,322,26,180,42,17,Paper,-1,true);
        }
        float titleY=english?92:86;
        if(!PawprintType.Draw(layer,PawprintType.Title(english),222,titleY+80,384,160))
            Ui(english?"title_en":"title_zh",30,titleY,384,160);
        for(int i=0;i<5;i++){
            string id="front"+i;
            bool inactive=i==1&&resume==null;
            float y=270+i*71;
            if(!inactive)Hit(id,58,y,328,68,KeyCode.E,i);
            bool selected=hoverId!=null&&hoverId.StartsWith("front")?hoverId==id:selection==i;
            string state=State(id,selected,inactive);
            float w=selected?328:314,x=222-w/2,top=y+(state=="down"?3:0);
            Ui("main_"+state,x,y,w,68);
            Ui("coin_"+state,x,y,64,66);
            Ui(titleBadges[i],x+9,top+8,44,44,inactive?.45f:1);
            Text((english?titleEn:titleZh)[i],x+67,top,w-126,62,english?26:28,inactive?Grey:selected?BrassInk:Paper,-1,true);
            if(!selected)continue;
            Ui("koi_pointer",x-43+(lowFX?0:Cos(t*4)*2),y+12,46,40);
            if(!inactive)Ui("glint",x+w-38,y-2,22,22,lowFX?.8f:.8f+.2f*Cos(t*4));
        }
        if((hoverId=="front1"||hoverId==null&&selection==1)&&resume!=null){
            Ui("slot_blue",398,350,280,48);
            Text("0"+resume.level+"    "+Tr(atlas.maps[(resume.level-1)*2].name,HudAreas[resume.level]),410,350,256,48,18,Gold,-1,true);
        }
        KeyCap("↑↓",94,646,58);
        Text(Tr("选择","Move"),164,646,76,35,21,Grey,0,true);
        KeyCap("E",242,646,40);
        Text(Tr("确认","Confirm"),293,646,110,35,21,Grey,0,true);
    }

    void PauseScreen(){
        Frame(Tr("暂停","Paused"),170,77,940,543);
        Tool("back","mini_close",1028,109,KeyCode.Escape);
        string[] list={Tr("继续冒险","Resume"),Tr("操作说明","Controls"),Tr("语言    中文","Language    English"),
            Tr("音效","Sound")+(mute?"    OFF":"    ON"),Tr("动态光效","Lighting")+(lowFX?"    OFF":"    ON"),
            Tr("返回主菜单并保留存档","Menu · Keep checkpoint"),Tr("放弃本局","Abandon run")};
        string[] icons={"badge_play","badge_book","mini_globe",mute?"mini_mute":"mini_sound","mini_eye","badge_home","badge_exit"};
        for(int i=0;i<list.Length;i++)Option(i,list[i],229,138+i*63,375,57,icons[i]);
        Ui("slot_blue",641,168,401,358);
        Text("0"+g.L+"    "+Tr(g.map.name,HudAreas[g.L]),660,181,363,44,24,Gold,-1,true);
        Wardrobe.Preview(layer,g.r,755,228,172,100);
        Text(Tr("本关用时    ","Stage time    ")+Clock(g.time),660,331,363,32,19,Grey,-1,true);
        Rule(680,372,323);
        for(int i=0;i<3;i++){
            int set=g.r.set[i];
            if(set>0)Picture(ShopArt(i+3,set),680,383+40*i,33,33);
            else Ui("notch",690,394+40*i,16,15,.55f);
            Text(Equipment(i),728,382+40*i,288,35,18,set>0?Aqua:Grey);
        }
        if(g.r.Suit>0)Text(Tr("套装 · ","Set · ")+SetEffect(g.r.Suit),650,499,384,24,15,Gold);
        Text(Tr("F11    切换全屏","F11    Fullscreen"),654,535,375,36,18,Grey,-1);
    }

    void Controls(){
        Frame(Tr("操作说明","Controls"),123,94,1034,506);
        Tool("back","mini_close",1072,124,KeyCode.Escape);
        string[] keys={"A / D","Space","S","W / S / ↓","J / K","Shift","1 – 4","F","E / B / G","Tab / R","M / T","Esc"};
        string[] tips=english?new[]{
            "Move left or right","Jump again near the apex","Drop through a gold platform","Forest auto-grab; W up, S down; Space leap","Hold to slash / push on ground","Dodge in the facing direction",
            "Dash, slam, glide, hiss","Transform at full energy","Interact / shop / boss gate","Pick a set / refresh stock","Route map / hints","Pause or go back"
        }:new[]{
            "左右移动","跳跃，最高点附近再按一次","向下穿过一层黄色平台","森林碰藤自动抓住，W 上爬，S 下滑，空格蹬离","按住连抓 / 在地面推击","向前闪避，空中可用一次",
            "冲刺、撼地、滑翔、哈气","满能量变身，技能免费","交互 / 附近商店 / 首领门","商店定向选购 / 刷新","查看地图 / 路线提示","暂停或返回"
        };
        for(int i=0;i<keys.Length;i++){
            int x=183+472*(i/6),y=182+i%6*55;
            KeyCap(keys[i],x,y,112);
            Text(tips[i],x+132,y,316,36,20);
            if(i%6!=5)Rule(x+132,y+44,285);
        }
        Rule(181,517,918);
        Text(Tr("E 或回车确认      L 切换语言      F11 切换全屏","E or Enter to select      L for language      F11 for fullscreen"),181,530,918,36,20,Gold,-1,true);
    }

    void Awards(){
        Frame(Tr("旅程成就","Achievements"),188,80,904,538);
        Tool("back","mini_close",1008,110,KeyCode.Escape);
        string[] icons={"badge_paw","mini_repeat","mini_heart","mini_flag","mini_gem"};
        string[] names={"First steps","Two in one","Untouched","Entrust","Share"};
        string[] tips=english?new[]{"Start a run at the night market","Defeat two enemies with one bucket","Clear a stage without taking a hit","Give the eight shards to Roundhead","Share the power of nine lives"}:
            new[]{"在罐头夜市开始一局冒险","用同一个吊桶击败两只敌人","在一关中全程未受伤","将八枚碎片交给圆头猫","与外星小猫共享九命之力"};
        int count=0;
        for(int i=0;i<5;i++){
            bool ok=PlayerPrefs.GetInt("award-"+trophies[i])>0;
            if(ok)count++;
            int y=177+i*78;
            Ui(ok?"slot_gold":"slot_blue",236,y,808,69);
            Ui(ok?icons[i]:"mini_lock",258,y+15,39,39);
            Text(Tr(trophies[i],names[i]),322,y,185,69,23,ok?Gold:Paper,0,true);
            Text(tips[i],515,y,498,69,20,ok?Paper:Grey);
        }
        Text(Tr("已解锁    ","Unlocked    ")+count+" / 5",252,115,275,40,21,Gold,0,true);
    }

    void ConfirmBox(string title,string message){
        Frame(title,298,202,684,321);
        Ui("badge_paw",610,245,60,60);
        Text(message,341,322,598,48,22,Paper,-1);
        Option(0,Tr("取消","Cancel"),368,402,248,64);
        Option(1,Tr("确认","Confirm"),664,402,248,64);
    }
}
}
