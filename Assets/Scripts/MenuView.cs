using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class Adventure {
    static readonly string[] titleBadges={"badge_paw","badge_resume","badge_book","badge_trophy","badge_exit"};

    void Menu(){
        if(mode=="menu"){TitleScreen();return;}
        if(mode=="resumeConfirm"||mode=="awards"||mode=="controls"&&previous!="pause")
            Backdrop(stillWater?"StillWater":"StarRiver");
        Veil();
        switch(mode){
            case "pause": PauseScreen();break;
            case "controls": Controls();break;
            case "awards": Awards();return;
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
        MoonArtBackdrop(stillWater?"StillWater":"StarRiver");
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
        Ui(english?"wordmark_en":"wordmark_zh",0,72,444,184);
        for(int i=0;i<5;i++){
            string id="front"+i;
            bool inactive=i==1&&resume==null;
            float y=270+i*71;
            if(!inactive)Hit(id,58,y,328,68,KeyCode.E,i);
            bool selected=hoverId!=null&&hoverId.StartsWith("front")?hoverId==id:selection==i;
            string state=State(id,selected,inactive);
            float w=selected?328:314,x=222-w/2,top=y+(state=="down"?3:0);
            // A keyboard cursor can still reach Continue without a checkpoint.
            Ui(selected&&inactive?"main_focus":"main_"+state,x,y,w,68,inactive?.52f:1);
            MoonMenuRow(i,x,top,w,selected,inactive);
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
            Tr("打击震动","Impact shake")+(world.impactShake?"    ON":"    OFF"),
            Tr("返回主菜单并保留存档","Menu · Keep checkpoint"),Tr("放弃本局","Abandon run")};
        string[] icons={"badge_play","badge_book","mini_globe",mute?"mini_mute":"mini_sound","mini_eye","badge_play","badge_home","badge_exit"};
        for(int i=0;i<list.Length;i++)Option(i,list[i],229,138+i*55,375,51,icons[i]);
        Ui("slot_blue",641,168,401,358);
        Text("0"+g.L+"    "+Tr(g.map.name,HudAreas[g.L]),660,181,363,44,24,Gold,-1,true);
        MoonHalo(841,284,152,72,0x4ea693,.21f);
        MoonHalo(841,311,121,10,0x020919,.67f);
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

    void ConfirmBox(string title,string message){
        Frame(title,298,202,684,321);
        MoonHalo(640,276,80,51,0xf59b45,.2f);
        Ui("badge_paw",610,245,60,60);
        Text(message,341,322,598,48,22,Paper,-1);
        Option(0,Tr("取消","Cancel"),368,402,248,64);
        Option(1,Tr("确认","Confirm"),664,402,248,64);
    }
}
}
