using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class Adventure {
    static readonly string[] HudAreas = {
        "", "Tin Can Night Market", "Mambo Forest", "Abandoned Cannery", "Neon Cat City", "Lost Cat Planet"
    };
    static readonly string[] HudGuardians = {
        "", "Longneck Cat", "Old Wu", "Meowl", "Roundhead Cat", "Alien Kitten"
    };
    static readonly string[] HudSkills = { "冲刺", "撼地", "滑翔", "哈气" };
    static readonly string[] HudSkillsEn = { "Dash", "Slam", "Glide", "Hiss" };

    void Hud(){
        if(g.ending>0){
            Text(Tr("同频呼噜","Purring in harmony"),280,545,720,66,40,Gold,-1,true);
            return;
        }
        float inset=Round((layer.Height-720)/2);
        layer.OffsetY=-inset;
        // On this fixed rooftop view a double jump can reach the HUD.
        // Hide only the one panel that would cover the player.
        bool rooftop=g.L==4&&g.b!=null;
        bool high=rooftop&&g.p.y>6.32f;
        if(!high||g.p.x> -3.8f)HeroVitals();
        if(!high||Abs(g.p.x)>4.65f)Objective();
        Tool("pause","mini_pause",1209,11,KeyCode.Escape);
        Ui("slot_blue",1211,59,48,23);
        Text("Esc",1209,59,52,22,14,Grey,-1,true);
        if(g.b==null){
            Ui(g.Ready?"slot_jade":"slot_blue",910,12,286,66);
            LootRow(910,16);
            Ui(g.HasMap?"mini_tick":"mini_gem",923,46,22,22);
            Text(g.HasMap?Tr("碎片齐全","Shard ready"):Tr("寻找碎片","Find shard"),
                951,42,104,29,16,g.HasMap?Aqua:Paper,0,true);
            Text(Tr("击败  ","KO  ")+g.Credited+" / "+g.Need,1057,42,120,29,17,g.HuntComplete?Aqua:Gold,1,true);
            if(details||g.sceneTime<5&&g.L>1)Hints();
            layer.OffsetY=inset;
            HudAction("map","badge_book",Tr("M  地图","M  Map"),20,150,KeyCode.M);
            HudAction("tips","mini_eye",Tr("T  提示","T  Tips"),176,150,KeyCode.T,details);
            Interaction();
        }else{
            if(!high||g.p.x<3.8f)BossVitals();
            layer.OffsetY=inset;
            Ui("slot_blue",976,650,286,48);
            if(g.L==5&&!g.b.landed)CrystalStatus();else LootRow(976,659);
        }
        for(int i=0;i<4;i++)SkillSlot(i);
        bool workshop=g.L==3&&g.b!=null;
        string toast=g.toast>0?g.message:workshop&&!g.won?g.b.Feedback:"";
        if(!string.IsNullOrEmpty(toast)){
            float y=g.L==5&&g.b!=null?588:workshop||rooftop?583:575;
            Ui("slot_blue",374,y,532,44);
            Text(PlayText(toast),390,y,500,44,18,Gold,-1,true);
        }
        if(workshop&&!g.won){
            Ui("slot_blue",18,650,333,48);
            Text(Tr("E  开阀     J  连抓     Shift  闪避","E  Vent     J  Claw     Shift  Dodge"),29,651,311,44,17,Gold,-1,true);
        }
        if(rooftop){
            Ui("slot_blue",17,638,350,66);
            string top=g.won?Tr("空格  二段跳     S  下穿     E  互动","Space  Jump twice     S  Drop     E  Use"):
                Tr("A / D  移动    空格  跳跃    J  连抓","A / D  Move    Space  Jump    J  Claw");
            string bottom=g.won?(g.token&&!g.tried&&!g.wormhole?Tr("按 4 免费试用圆头哈气","4  Try Hiss for free"):
                Tr("Shift  闪避      Esc  暂停","Shift  Dodge      Esc  Pause")):
                Tr("Shift  闪避     S  下穿     Esc  暂停","Shift  Dodge    S  Drop    Esc  Pause");
            Text(top,26,645,332,25,17,Gold,-1,true);
            Text(bottom,25,670,334,24,16,Grey,-1);
        }
        layer.OffsetY=0;

    }

    void HudMeter(string fill,float x,float y,float width,float fraction){
        Ui("bar_track",x,y,width,16);
        if(fraction>0)Ui(fill,x,y,width*Clamp01(fraction),16);
    }

    void HeroVitals(){
        var r=g.r;
        bool powered=r.power>0, charged=r.energy>=100;
        Ui("slot_blue",51,12,312,66);
        Ui("portrait",15,7,76,76);
        Ui("hajimi",24,16,58,55);
        for(int i=0;i<9;i++)Ui(i<r.hp?"life":"life_empty",99+i*28,19,24,23);

        float charge=powered?r.power/(r.Suit==5?20:15):r.energy/100f;
        HudMeter(powered||charged?"bar_flame":"bar_water",99,50,148,charge);
        if(!powered)for(int j=1;j<5;j++)RectFill(99+Round(j*29.6f),53,2,10,Ink,.42f);
        string energy=powered?r.power.ToString("0.0")+"s":charged?"MAX":r.energy+"%";
        Text(energy,250,43,54,30,16,powered||charged?Gold:Aqua,-1,true);
        if(charged&&!powered)Hit("power",309,42,39,33,KeyCode.F);
        HudKey("F",309,42,39,33,State("power",charged||powered));
    }

    void LootRow(float x,float y){
        Picture("fish",x+14,y+2,26,25);
        Text(g.r.coins.ToString(),x+47,y,51,29,18,Gold,0,true);
        Picture("shard",x+102,y+2,24,25);
        Text(g.r.Count+" / 9",x+132,y,59,29,17,Aqua,0,true);
        Text(Clock(g.time),x+193,y,74,29,16,Grey,1,true);
    }

    void BossVitals(){
        var b=g.b;
        if(g.L==5&&!b.landed){Durability(b);return;}
        bool weak=b.window>0&&(g.L!=2||!b.won);
        bool armored=g.L==2&&b.WuShield;
        Ui(weak?"slot_jade":"slot_blue",910,12,286,66);
        string name=Tr(g.map.name.Replace("首领房","").Trim(),HudGuardians[g.L]);
        if(armored)name+=Tr("   霸体","   Shield");
        Text(name,927,18,156,28,19,armored?Aqua:Paper,0,true);
        Text(CeilToInt(Max(0,b.hp))+" / "+b.maxHp,1084,18,94,28,18,weak?Aqua:Gold,1,true);
        HudMeter(weak||armored?"bar_weak":"bar_boss",926,49,254,b.hp/b.maxHp);
        if(g.L==2){
            for(int i=1;i<16;i++){
                float w=i==8?3:1;
                RectFill(926+Round(i*254f/16)-w*.5f,50,w,14,Ink,.86f);
            }
        }
    }

    void Objective(){
        var b=g.b;
        bool weak=b!=null&&b.window>0&&(g.L!=2||!b.won);
        string title="0"+g.L+"    "+Tr(g.map.name,HudAreas[g.L]);
        if(b!=null){
            title="0"+g.L+"    "+Tr("阶段 ","Phase ")+(b.second?2:1);
            if(g.L==4){
                title=b.second?Tr("阶段 2    感应电板","Phase 2    Electric plates"):
                    Tr("阶段 1    双射手","Phase 1    Twin shooters");
                if(b.NeonState=="Breath"){
                    if(!b.second)title=Tr("阶段 1    贴地哈气","Phase 1    Ground hiss");
                    else title=b.NeonFanLive?Tr("扇形哈气","Cone hiss"):b.FanLocked?
                        Tr("扇形哈气    锁定","Cone hiss    Locked"):Tr("扇形哈气    追踪","Cone hiss    Tracking");
                }
                if(b.NeonState=="Aim"||b.NeonState=="Leap")
                    title=!b.second?Tr("阶段 1    跳压","Phase 1    Jump slam"):b.NeonLocked?
                        Tr("阶段 2    跳压锁定","Phase 2    Slam locked"):Tr("阶段 2    跳压瞄准","Phase 2    Aiming slam");
                if(b.NeonState=="Shift")title=Tr("阶段 2    护盾生成","Phase 2    Shield forming");
            }
            if(g.L==5&&!b.landed){
                title=b.room>0?WorldLabel(b.CabinName)+Tr("    /    本次命中  ","    /    Hits  ")+b.Visit+" / 3":
                    Tr("主舱    /    已击碎  ","Bridge    /    Broken  ")+b.locks+" / 4";
            }else if(g.L==5)title=Tr("05    落地决战","05    Ground duel");
            if(g.L==2){
                title=b.second?Tr("阶段 2    霸体护罩","Phase 2    Shield up"):
                    Tr("阶段 1    见招拆招","Phase 1    Dodge and counter");
                if(b.WuPush)title=Tr("追踪哑弹    已锁定","Homing bomb    Locked on");
                else if(b.WuShield&&b.WuBlock>0)title=Tr("护罩格挡    伤害无效","Blocked    No damage");
                if(weak){
                    float seconds=CeilToInt(b.window*10-.001f)*.1f;
                    title=(b.second?Tr("破盾反击    ","Shield down    Counter    "):Tr("反击    ","Counter    "))+
                        seconds.ToString("0.0")+Tr(" 秒"," s");
                }
            }else if(weak)title=Tr("反击   ","Counter   ")+b.window.ToString("0.0")+" s";
            if(g.won)title=Tr("守护者试炼完成","Guardian cleared");
        }
        Ui(weak?"slot_jade":"slot_blue",399,12,482,66);
        Text(title,414,16,452,26,18,weak?Aqua:Gold,-1,true);
        Text(Goal(),414,42,452,29,18,Paper,-1,true);
    }

    string Goal(){
        if(g.won){
            if(g.trialTime>0)return Tr("试招中 · 结束后恢复状态","Practice · Your stats will be restored");
            if(g.L==2){
                if(!g.token)return Tr("到右岸领取信物，门左侧有猫薄荷","Cross right for the token and catnip.");
                return Tr(g.tried?"到右岸门前按 E 继续":"按 2 试招，右岸门前按 E 继续",
                    g.tried?"E at the right gate to continue":"2  Try skill     E  Exit on the right");
            }
            if(g.L==3&&(g.NeedShard||!g.token))return Tr("二段跳上右台拿羽毛和碎片，左台可回血","Get the feather and shard on the right. Heal on the left.");
            if(g.L==4&&(g.NeedShard||!g.token))return Tr("到中央高台拾取信物和碎片","Get both rewards on the high middle platform.");
            if(!g.token)return Tr("右侧拾取信物，左侧回满生命","Take the token on the right. Heal on the left.");
            if(g.L==5)return Tr("回到核心旁，按 E 同频呼噜","Press E at the core to share");
            if(g.wormhole)return Tr("到右侧虫洞按 E","Press E at the wormhole on the right");
            if(g.L==3&&g.tried)return Tr("到右侧出口按 E","Press E at the right gate");
            if(g.L==3)return Tr($"按 {g.L} 试招，去右侧出口按 E",$"{g.L}  Try skill     E  Exit on the right");
            if(!g.tried)return Tr($"按 {g.L} 免费试招一次，回中央按 E 继续",$"{g.L}  Try skill for free     E  Continue at center");
            return Tr("回中央按 E 继续","Press E at the center to continue");
        }
        if(g.b!=null&&g.L==2){
            var b=g.b;
            if(b.WuPush)return b.WuShield?Tr("哑弹正在追击，准备靠近反击","Bomb in flight. Get ready to move in."):
                Tr("哑弹已发射，注意躲避老吴的攻击","Bomb launched. Dodge Old Wu's attacks.");
            if(b.WuShield&&b.WuBlock>0)
                return Tr("普通攻击无效，按 K 推哑弹破盾","Blocked! Press K by a dud to break the shield.");
            if(b.WuShield&&b.step=="VineSwipe")return b.WuHasDud?
                Tr("面向哑弹按 K，追击荡藤中的老吴","Face the dud. Press K to hit Wu mid-swing."):
                Tr("跳过荡藤，准备躲开坠击","Jump the swing. Prepare to dodge the dive.");
            if(b.WuShield&&b.step=="Rest")return b.WuHasDud?
                PlayText("面向哑弹按 K，自动追踪老吴"):Tr("击败携弹怪，拿到哑弹","Defeat the carrier to get a dud.");
            if(b.step=="Intro")return Tr("躲开横斩和竖劈，收招后按 J 连抓","Dodge both slashes, then hold J to counter.");
            if(b.step=="PalmB")return Tr("避开竖劈，准备反击","Dodge the downward slash, then counter.");
        }
        if(g.b!=null)return PlayText(g.b.hint);
        var p=g.p;
        if(g.L==2&&p.vine?.id=="L2-main-v2-v42")
            return Tr("爬到藤顶，向右蹬离后再跳一次到黄台","Climb to the top. Leap right, then jump again.");
        if(g.L==2&&p.vine!=null)
            return Tr("松手悬停，W 上爬，S 下滑，空格加方向键蹬离","Hang still. W climbs, S slides. Jump left or right to leap off.");
        if(p.floor!=null&&p.floor.noDrop)
            return Tr("青台可从下方跳上，按 S 不会下穿","Jump onto teal platforms. S will not drop you.");
        if(g.L==1&&p.x>61&&p.x<76.45f)return Tr("从左侧黄棚助跑二段跳，向右按 Shift 翻滚","Run off the left awning. Double jump, then Shift to roll.");
        if(g.L==1&&p.x>76.45f&&!g.Ready)return Tr("回程从右墙顶向左二段跳，接 Shift 翻滚","Return from the right wall with a double jump and left roll.");
        if(g.L==3&&g.BPipeCrossed&&p.y<5&&p.x>53&&p.x<67&&g.HasMap)return Tr("沿井底往右，按 E 乘 B 管返回","Go right. Press E at pipe B to return.");
        if(g.L==4&&p.x>162.7f&&p.floor!=null&&!g.Ready)return Tr("商店下方是深坑，向左跳可返回","Pit below. Jump left to go back.");
        if(g.L==5&&p.x>164.65f&&!g.Ready)return Tr("在墙边向左二段跳，回去补足击杀","Double jump left beside the wall to return.");
        if(g.Ready)return Tr("首领门已开启，抵达后按 E","Gate open · Press E at the gate");
        if(g.L==1&&p.x<28){
            if(p.x<6)return Tr("空格跳跃，最高点再跳一次","Press Space to jump, then again at the apex");
            if(p.x<13)return Tr("从黄台向右二段跳，翻过白墙","Double jump right from the awning over the wall.");
            if(p.x<19)return Tr("按住 J 连抓练习猫","Hold J to slash the practice cat");
            return Tr("站在练习猫左侧按 K 推落","Stand on the left and press K to push");
        }
        if(g.L==5&&p.floor?.id=="L5-main-v2-v36"&&g.devices.Exists(d=>d.a.id=="L5-main-v2-v92"&&!d.on&&!d.used))
            return Tr("按 E 放下 3 号桶，削弱右岛精英","Press E to drop bucket 3 on the elite.");
        if(g.HasMap)return Tr($"还需击败 {g.RemainingTotal} 只敌人",RemainingHint());
        if(g.L==1&&p.floor?.id=="market-v2-step")
            return Tr("先从街尾白墙上黄棚，再折返到屋顶取片","Climb from the street wall to the awnings and roof.");
        if(g.L==3&&!g.BPipeCrossed){
            var pipe=g.devices.Find(d=>d.a.id=="L3-main-v2-v69");
            if(pipe!=null&&g.Powered(pipe))
                return Tr("B 管已通，按 E 穿管解锁碎片","Pipe B is on. Press E there to unlock the shard.");
            return Tr("拉 4 号铃点亮踏钮，再穿 B 管解锁碎片","Ring bell 4, then use pipe B to unlock the shard.");
        }
        if(g.L==4&&p.floor?.id=="L4-main-v2-v67")
            return Tr("避开橙色压板区，在右端按 S 下穿","Avoid the orange press area. Drop on the right.");
        var shard=g.devices.Find(d=>d.key=="shard");
        if(shard==null)return Tr("检查已收集的碎片","Check your collected shards");
        float dx=shard.x-p.x,dy=shard.y-p.y;
        bool vertical=Abs(dx)<2;
        string arrow=vertical?(dy>0?"↑":"↓"):(dx>0?"→":"←");
        return Tr("地图碎片  ","Shard  ")+arrow+"   "+Abs(vertical?dy:dx).ToString("0.0")+" U";
    }

    void HudKey(string text,float x,float y,float w,float h,string state){
        Ui("key_"+state,x,y,w,h);
        Text(text,x,y+(state=="down"?0:-2),w,h,17,state=="idle"?Paper:Ink,-1,true);
    }

    void SkillSlot(int i){
        var r=g.r;
        int x=395+i*126, n=i+1, cost=r.Cost(i);
        bool open=r.unlocked>=n, trial=g.won&&g.token&&!g.tried&&!g.wormhole&&g.L==n;
        bool gliding=i==2&&g.glide>0;
        bool ready=open&&(trial||gliding||r.cd[i]<=0&&r.energy>=cost);
        string id="skill"+n, state=State(id,ready,!open);
        if(open)Hit(id,x-6,629,121,76,KeyCode.Alpha1+i);
        float y=637+(state=="down"?3:0);
        Ui("card_"+state,x,637,115,68);
        Ui("skill_"+n,x+11,y+13,36,36,!open?.22f:ready?1:.55f);
        if(open&&!trial&&!gliding&&r.cd[i]>0)
            Picture("fx/cool",x+10,y+12,38,38,.82f,1.599f*Clamp01(1-r.cd[i]/r.Cool(i)));
        if(!open)Ui("mini_lock",x+12,y+13,34,34);
        HudKey(n.ToString(),x-6,y-8,30,29,ready?"focus":"idle");
        Text((english?HudSkillsEn:HudSkills)[i],x+50,y+8,56,23,16,open?Paper:Grey,-1,true);
        string line=!open?Tr("锁定","Locked"):trial?Tr("试招","Try"):gliding?Tr("收起","Stop"):
            r.cd[i]>0?r.cd[i].ToString("0.0")+"s":r.energy<cost?Tr("差 ","−")+(cost-r.energy):
            cost==0?Tr("免费","Free"):Tr("耗 ","EP ")+cost;
        Text(line,x+49,y+31,58,24,15,!open?Grey:ready?Gold:r.cd[i]>0?Aqua:Red,-1,true);
    }

    void HudAction(string id,string icon,string text,int x,int width,KeyCode key,bool active=false){
        Hit(id,x,647,width,55,key);
        string state=State(id,active);
        int y=647+(state=="down"?3:0);
        Ui("action_"+state,x,647,width,55);
        Ui(icon,x+14,y+9,32,32);
        Text(text,x+49,y,width-61,49,18,state=="idle"?Paper:Ink,-1,true);
    }

    void Interaction(){
        var d=g.Closest();
        foreach(var item in g.drops){
            if(!item.taken&&item.shop!=null&&g.Near(item.x,item.y,1)&&(d==null||Abs(item.x-g.p.x)<Abs(d.x-g.p.x))){
                HudAction("equip","badge_gear",Tr("E  比较装备","E  Compare gear"),1026,236,KeyCode.E);
                return;
            }
        }
        if(d!=null&&g.transit==null){
            string label;
            switch(d.key){
                case "shop": HudAction("shop","badge_shop",Tr("B  补给商店","B  Shop"),1026,236,KeyCode.B);return;
                case "door": HudAction("gate","badge_paw",Tr("G  挑战首领","G  Boss gate"),1026,236,KeyCode.G);return;
                case "bell": label=Tr("拉铃","Ring bell");break;
                case "rope": label=Tr(g.L==5?"拨杆放桶":"拉环放桶","Drop bucket");break;
                case "portal": label=Tr("穿过传送门","Use portal");break;
                case "pipe":
                    label=g.Powered(d)?Tr("穿管","Use pipe"):d.a.requires=="shard"?
                        Tr("先取碎片","Shard needed"):Tr("先点亮踏钮","Power the pad");
                    break;
                case "guide": label=Tr("教学","Tutorial");break;
                default: label=Tr("交谈","Talk");break;
            }
            HudAction("use","mini_arrow","E  "+label,1026,236,KeyCode.E);
        }else{
            Ui("slot_blue",1046,650,216,48);
            Ui("mini_flag",1060,659,28,28);
            Text(Tr("地形击败","Trap KOs"),1095,650,106,48,17,Paper,0,true);
            Text(g.terrain.ToString(),1200,650,42,48,19,Gold,1,true);
        }
    }

    // Translate at draw time. Level objects and mechanism names keep their original IDs.
    string WorldLabel(string s){
        if(!english)return s;
        if(g.L==4&&g.b!=null){
            if(s=="感应就绪")return "Ready";
            if(s.StartsWith("蓄电 "))return "Charging "+s.Substring(3);
            if(s.StartsWith("放电 "))return "Live "+s.Substring(3);
        }
        if(g.L==3&&g.b!=null){
            if(s=="夜枭羽毛")return "Feather";
            if(s.Length>4&&s[3]==' '&&s[0]>='A'&&s[0]<='C')
                return s.Substring(0,4)+PlayText(s.Substring(4));
        }
        if(s.Length>3&&s[1]==' '&&s[2]==' '&&(s[0]=='E'||s[0]=='B'||s[0]=='G'||s[0]=='J'||s[0]=='K'||s[0]=='W'||s[0]=='S'))
            return s.Substring(0,3)+WorldLabel(s.Substring(3));
        if(s=="管道")return "Pipe";
        if(s=="先通过 B 管")return "Use pipe B first";
        if(s.Length>=3&&s[1]==' '&&s[2]=='管')
            return "Pipe "+s[0]+s.Substring(3).Replace("先取片","Need shard").Replace("断电","Off")
                .Replace(" · 入"," · In").Replace(" · 出"," · Out");
        if(s.Contains("管")||s.Contains("断电"))
            return s.Replace("断电后开","Open when off").Replace(" · 断电"," · Off").Replace("E 穿管","E Pipe")
                .Replace("管入"," in").Replace("管出"," out").Replace("管道"," Pipe ").Trim();
        if(g.L==5&&g.b!=null){
            if(s=="返回")return "Return";
            if(s=="水晶")return "Crystal";
            for(int i=0;i<4;i++)if(s.StartsWith(Battle.Sectors[i]))return Sector(i)+(s.EndsWith("门")?" gate":s.EndsWith("舱")?" pod":" · Clear");
        }
        if(s.StartsWith("拉铃 "))return "Bell "+s.Substring(3);
        if(s.StartsWith("放桶 "))return "Drop "+s.Substring(3);
        if(s.StartsWith("已放 "))return "Used "+s.Substring(3);
        if(s.StartsWith("吊桶"))return "Bucket "+s.Substring(2);
        if(s.StartsWith("踏钮"))return "Pad "+s.Substring(2);
        if(s.StartsWith("闸门"))return "Gate "+s.Substring(2);
        return s switch {
            "对话"=>"Talk","向导"=>"Guide","哈基米德"=>"Hajimide","毛线球"=>"Yarn ball","练习"=>"Practice","推落"=>"Push","装备"=>"Gear","出口"=>"Exit",
            "药篓花猫" or "铃兰药师猫" or "青瓶医护猫" or "调剂师" or "月露药师猫"=>"Apothecary",
            "金线裁缝猫" or "苔卷皮匠猫" or "铜镜机修猫" or "织造师" or "晶羽装具猫"=>"Outfitter",
            "锁定"=>"Locked","瞄准"=>"Aiming","回击"=>"Counter","站这里"=>"Stand here",
            "携弹怪"=>"Carrier","快撤"=>"Move!","追踪弹"=>"Homing bomb",
            "落羽"=>"Feathers","E 返回"=>"E Return","E 放桶"=>"E Drop","J 解锁"=>"J Unlock","锁"=>"Lock",
            "电桥"=>"Bridge","光束"=>"Beam","已接通"=>"Powered","首领门"=>"Boss gate","缺少碎片"=>"Shard missing",
            "推箱"=>"Push box","抓藤"=>"Climb","九命碎片"=>"Shard","晕"=>"Stunned","引诱"=>"Lured",
            "下穿"=>"Drop","↗ 绕过精英"=>"↗ Bypass elite","↗ 回到主路"=>"↗ Main route","起跳后按 3 滑翔"=>"Jump, then 3 to glide",
            "精英"=>"Elite","盾"=>"Guard","破绽"=>"Open","青菱舱"=>"Diamond pod","琥珀舱"=>"Amber pod",
            "翡翠舱"=>"Jade pod","紫晶舱"=>"Amethyst pod","闪避"=>"Dodge","落区"=>"Drop zone","已聚集"=>"Lured",
            "回复"=>"Heal","信物"=>"Token","唤醒核心"=>"Wake core","九命核心"=>"Core","进入虫洞"=>"Wormhole","继续"=>"Continue",
            _=>PlayText(s)
        };
    }

    string RemainingHint()=>g.RemainingTotal==1?"Defeat 1 more enemy":$"Defeat {g.RemainingTotal} more enemies";

    // Keep the simulation's countdown and progress values when switching languages.
    string PlayText(string s){
        if(!english||string.IsNullOrEmpty(s))return s;
        if(g.L==3&&g.b!=null){
            var steam=s switch {
                "俯冲"=>"Dive",
                "落羽"=>"Falling feather",
                "高温蒸汽"=>"Hot steam",
                "羽毛弹幕"=>"Feather burst",
                "第二阶段  ·  小心假动作与连续俯冲"=>"Phase 2  ·  Feints and double dives",
                "移向 A 口，留意紫色羽毛"=>"Move to A. Watch for purple feathers.",
                "选好喷口，留意落羽和弹幕"=>"Choose a vent and watch for feathers.",
                "先回到地面"=>"Land on the floor first.",
                "靠近喷口，再按 E"=>"Move next to a vent and press E.",
                "喷口过热，换到亮起的喷口"=>"Too hot! Try a lit vent.",
                "本次已经开阀"=>"Already fired this dive.",
                "等准星出现，再准备开阀"=>"Wait for the reticle to appear.",
                "离开红色竖带，避开紫色落点"=>"Dodge the red column and purple marks.",
                "羽毛即将散射，避开紫色落点"=>"Feather burst! Avoid the purple marks.",
                "横移躲开落羽，穿过紫羽间隙"=>"Dodge the column. Slip between feathers.",
                "从羽毛间隙穿过，靠近亮起的喷口"=>"Go between feathers to a lit vent.",
                "落羽贯穿平台，向旁边移动"=>"Move aside! Feathers pierce platforms.",
                "站到 A 口边缘，把准星引过来"=>"Lure the reticle to the edge of A.",
                "选亮起的喷口，留意假动作"=>"Pick a lit vent. Watch for feints.",
                "站到喷口旁，等准星定住"=>"Stand by a vent. Wait for the lock.",
                "还有一扑！移向可用喷口"=>"One more dive! Find another vent.",
                "靠近，面向 Meowl 按住 J 连抓"=>"Get close, face Meowl and hold J.",
                "已开阀，离开喷口"=>"Vent open! Move clear.",
                "假动作！等实心准星再开阀"=>"Feint! Wait for a solid reticle.",
                "把空心准星引到亮起的喷口"=>"Lead the hollow reticle to a lit vent.",
                "继续等，实心准星出现再按 E"=>"Wait for the solid reticle, then press E.",
                "跟踪中，等准星定住再按 E"=>"Tracking. Press E once it locks.",
                "开阀后向外跑，避开蒸汽"=>"Get clear of the steam!",
                "现在按 E 开阀，然后向外跑"=>"Press E now, then move clear!",
                "快离开落点！"=>"Clear the landing zone!",
                "击落！等它落地再出爪"=>"Down! Wait for Meowl to land.",
                "把准星引到喷口"=>"Lead the reticle to a vent.",
                "提前一点开阀"=>"Open the vent a little earlier.",
                "按早了，等准星定住"=>"Too early. Wait for the lock.",
                "换到亮起的喷口"=>"Switch to a lit vent.",
                "实心准星出现时按 E"=>"Press E on the solid reticle.",
                "准备第二扑，换到可用喷口"=>"Next dive! Find another vent.",
                "喷气"=>"Jet",
                "蓄压"=>"Charging",
                "过热"=>"Hot",
                "按 E"=>"E",
                "就位"=>"Ready",
                _=>null
            };
            if(steam!=null)return steam;
        }
        if(s.StartsWith("击败 ")||s.StartsWith("地形击败 "))
            return s.Replace("地形击败","Trap KO").Replace("击败","KO").Replace("鱼干","coins").Replace("能量","energy");
        if(s.StartsWith("还差 "))return RemainingHint();
        if(s.StartsWith("获得信物"))return "Token acquired    Skill "+g.L+" unlocked";
        if(s.StartsWith("鱼干币 +20"))return "+20 coins. Pick up the token.";
        if(s.StartsWith("鱼干币 +24"))return "+24 coins. Find the token on the right bank.";
        if(s=="右侧高台领取羽毛和碎片")return "Find the feather and shard on the right platform.";
        if(s=="中央高台领取信物和碎片")return "Find both rewards on the central platform.";
        if(s=="拾起信物，回到中央交涉")return "Get the token, then return to the center.";
        if(s=="已拾取守护者碎片")return "Guardian shard collected";
        if(s=="精英已削弱，继续攻击！")return "Elite weakened. Keep attacking!";
        if(g.L==5&&g.b!=null){
            if(s.StartsWith("攻击中央水晶"))return "Break the central crystal for the "+Sector(g.b.locks)+" gate";
            if(s.StartsWith("站稳再按")||s.StartsWith("二段跳至"))
                return "Stand at the "+new[]{"lower left","lower right","upper left","upper right"}[g.b.locks]+" gate and press E";
            if(s.StartsWith("强制返航")||s.Contains("水晶已碎")&&!s.Contains("四颗")){
                int heal=s.IndexOf('+');
                string msg=s.StartsWith("强制返航")?"Ejected at 3/6. Use the same gate.":"Crystal shattered!";
                return msg+(heal>=0?"    "+s.Substring(heal,2)+" HP":"");
            }
        }
        if(s.StartsWith("−1  "))return "−1 HP  ·  "+PlayText(s.Substring(4));
        if(s.StartsWith("门不对，"))return "Wrong door! "+PlayText(s.Substring(4));
        int split=s.IndexOf("  ",System.StringComparison.Ordinal);
        string key=split<0?s:s.Substring(0,split);
        string message=key switch {
            "坠落"=>"Fall", "飞弹"=>"Missile", "盾兵冲锋"=>"Shield charge", "近身爪击"=>"Claw strike",
            "首领攻击"=>"Guardian attack", "吊桶"=>"Falling bucket", "下压板"=>"Press", "电板"=>"Electric plate",
            "定时激光"=>"Laser", "伸缩尖刺"=>"Spikes", "往返齿轮"=>"Gear", "引力脉冲"=>"Gravity pulse",
            "炸弹"=>"Bomb", "蒸汽口"=>"Steam vent",
            "等落点锁定，闪开后回身用 J"=>"Dodge after lock-on, then turn and hold J",
            "跳过横斩，躲开竖劈，收招时反击"=>"Jump the sweep, dodge the slam and counter",
            "鱼干币 +24 · 右岸领取信物"=>"+24 coins. Take the token on the right.",
            "将准星引到蒸汽喷口"=>"Lure the reticle to a steam vent",
            "先击败两只射手，音浪锁定后跳开"=>"Beat both shooters. Jump when they lock on.",
            "击败两只射手，红线锁定后跳开"=>"Beat both shooters. Jump when the line turns red.",
            "击败两只射手"=>"Defeat both shooters.",
            "剩余射手 1"=>"One shooter left",
            "射手已清空，等圆头猫落地"=>"Shooters down. Wait for Roundhead to land.",
            "靠近圆头猫，按 J 连抓"=>"Move close to Roundhead and hold J.",
            "跳起躲开贴地哈气"=>"Jump over the ground hiss.",
            "跳压将至，锁定后横移"=>"Slam incoming. Move aside after lock-on.",
            "落点已锁定，快离开"=>"Landing locked! Move away!",
            "圆头猫正在回中"=>"Roundhead is returning to the center.",
            "在电板边等跳压，留意扇形哈气"=>"Wait by a plate. Watch for the cone hiss.",
            "在板边等跳压，扇形变红后躲开"=>"Wait by a plate. Dodge when the cone turns red.",
            "等瞄准圈出现，再把落点引到板上"=>"Wait for the ring, then lure it onto a plate.",
            "扇形正在追踪，等方向锁定"=>"The cone is tracking. Wait for the lock.",
            "方向已锁定，离开扇形或闪避"=>"Locked! Leave the cone or dodge.",
            "扇形哈气！"=>"Cone hiss!",
            "跳压瞄准中，跑上就绪电板"=>"Slam aiming! Run onto a ready plate.",
            "三角已锁定，离开电板"=>"Triangle locked! Run off the plate.",
            "落地时没触电，等下次跳压"=>"No shock. Try again on the next slam.",
            "护盾挡住了攻击，诱导它跳上通电板"=>"Shield blocked! Lure it onto a live plate.",
            "耳机音浪"=>"Sound wave","圆头哈气"=>"Ground hiss","扇形哈气"=>"Cone hiss",
            "感应电板"=>"Electric plate","圆身跳压"=>"Jump slam",
            "破绽！靠近按 J 连击"=>"Move close and hold J to attack",
            "第二阶段"=>"Phase two",
            "准备躲下一招"=>"Prepare to dodge",
            "挑战成功"=>"Guardian cleared",
            "跳过横扫，再避开扑击"=>"Jump the sweep, then dodge the pounce",
            "瞄准中，准备侧移"=>"Aiming... Get ready to move",
            "落点锁定，离开黄框"=>"Locked on! Leave the yellow zone",
            "横斩将至，跳起来"=>"Jump the swipe",
            "竖劈锁定后向侧面撤"=>"Sidestep once the slam locks on",
            "跳过气浪，留意发亮的草丛"=>"Jump the wave and watch the flashing bush",
            "发亮的草丛有伏击，快离开"=>"Ambush! Move away from the flashing bush",
            "霸体护罩开启，按 K 推哑弹破盾"=>"Shield up! Press K by a dud to break it.",
            "面向哑弹按 K，自动追踪老吴"=>"Face the dud. Press K to home in on Old Wu.",
            "点火前用 J 击败携弹怪，取得哑弹"=>"Use J on the carrier before the fuse lights.",
            "避开爆炸，等下一只携弹怪"=>"Dodge the blast. Wait for the next carrier.",
            "护罩炸开！靠近按住 J 连抓"=>"Shield down! Move close and hold J.",
            "护罩即将恢复，抓紧反击"=>"Shield returning! Counter now.",
            "护罩已恢复，再次推哑弹破盾"=>"Shield restored. Launch another dud with K.",
            "对着哑弹按 K，可追击荡藤中的老吴"=>"Face the dud. Press K to hit Wu mid-swing.",
            "避开荡藤，点火前用 J 击败携弹怪"=>"Dodge the swing. Use J on the carrier early.",
            "躲开荡藤，留意坠击落点"=>"Avoid the swing. Watch for the landing zone.",
            "按 K 推弹追击，注意躲开红柱"=>"Launch with K. Avoid the red column.",
            "等光柱变红再撤，留意携弹怪"=>"Dodge on red. Watch for the carrier.",
            "红柱锁定，立刻撤开"=>"Red column locked! Move away!",
            "工帽猫补充中"=>"Worker returning",
            "E 穿管回到工帽猫一侧"=>"E  Use the pipe to return to the worker",
            "已断电，靠近管道按 E"=>"Power off! Press E by the pipe",
            "去右侧按 E 拉铃" or "去右高台按 E 拉铃"=>"Press E at the right bell",
            "去左侧按 E 拉铃" or "去左高台按 E 拉铃"=>"Press E at the left bell",
            "避开落羽，去管道旁等候"=>"Dodge the feathers and wait by the pipe",
            "穿管中"=>"In transit",
            "跳起躲横掠"=>"Jump over the swoop",
            "俯冲蓄力"=>"Preparing to dive",
            "俯冲锁定，向侧面退开"=>"Dive locked! Move to the side",
            "E 拉铃"=>"E  Ring the bell",
            "双印已亮，站在桶外按 E 拉环"=>"Both ready! Step clear and press E at the ring",
            "等两只进桶下，再拉环"=>"Wait for both to gather under the bucket",
            "离开落区！"=>"Leave the drop zone!",
            "再试一次，等两只都到位"=>"Try again once both are in position",
            "跳过哈气"=>"Jump over the hiss",
            "避开桶下的跳压"=>"Dodge the slam below the bucket",
            "全屏散弹"=>"Scatter shot","格栅激光"=>"Laser grid","区域爆炸"=>"Blast zone",
            "靠近中央水晶，按住 J 连击"=>"Approach the central crystal and hold J",
            "登上高台，在管道口按 E 穿过隔墙"=>"Climb to the upper pipe and press E",
            "击中水晶 3 次后自动返航"=>"Hit the crystal 3 times to return",
            "耐久已保留，返回原门再进一次"=>"Use the same gate to finish the crystal",
            "四颗水晶已碎，准备地面战"=>"All crystals broken! Prepare for combat",
            "低扫射，跳起"=>"Low beam! Jump",
            "高扫射，落地"=>"High beam! Stay on the ground",
            "连续两次，跑出星标"=>"Two volleys! Run out of the star marks",
            "越过突进，再跳过回波"=>"Jump over the rush, then jump the echo",
            "跳过回波"=>"Jump the echo",
            "超级猫咪 · 技能免费"=>"Super Cat · Skills are free",
            "尚未获得这枚信物"=>"Skill still locked",
            "冷却中" or "技能冷却中"=>"On cooldown",
            "能量不足"=>"Not enough energy",
            "当前姿态无法施放"=>"Cannot use this move right now",
            "举盾中 · 等冲锋结束或按 K 推"=>"Shield up. Wait for the charge or push with K.",
            "缺少八片，请恢复上一入口"=>"Eight shards required. Reload your checkpoint.",
            "先找齐地图碎片，再回到这里"=>"Find the map shard and come back",
            "先在同层按 E 拉铃，让工帽猫踩稳踏钮"=>"Ring the bell here to lure a worker onto the pad",
            "先经过 B 管，再回来取碎片"=>"Use pipe B, then come back for the shard.",
            "B 管已通过，碎片已解锁"=>"Pipe B crossed. The shard is unlocked.",
            "先取双塔下层的碎片，再用 C 管"=>"Get the shard below the towers to use pipe C.",
            "已取碎片，C 管已接通"=>"Shard collected. Pipe C is open.",
            "附近没有可引来的敌人"=>"No enemies within earshot.",
            "出口有危险，稍后重试"=>"Exit unsafe. Try again later.",
            "这只桶已落下"=>"This bucket has already dropped",
            "落桶！离开标记区"=>"Bucket falling! Leave the marked area",
            "备用线路已接通"=>"Backup circuit connected",
            "铃响了 · 目标抵达后停留 5 秒"=>"Bell rung · Targets wait 5s after arrival",
            "空铃 · 踏钮可走备用线路"=>"No target · Backup circuit available",
            "地图碎片"=>"Map shard  +1",
            "踏钮已点亮，管道双向接通"=>"Pad active · Pipe open in both directions",
            "同桶双杀！"=>"Double bucket KO!",
            "试招结束，已恢复状态"=>"Practice complete · Stats restored",
            "出口被挡，已退回入口"=>"Exit blocked · Returned to entrance",
            "守护者倒下了，拾起右侧信物"=>"Guardian down · Take the token on the right",
            "猫薄荷 · 生命回满"=>"Catnip · HP restored",
            "获得同频信物，回中央按 E 唤醒核心"=>"Token collected · Press E at the core",
            _=>key
        };
        return split<0||key=="地图碎片"?message:message+s.Substring(split);
    }

    void Hints(){
        string route,bonus;
        switch(g.L){
            case 1:
                route=Tr("从街尾白墙跳上黄棚，向右登顶取片","Jump from the street wall to the awnings and roof.");
                bonus=Tr("靠近平台边缘，按 K 把敌人推下去","Press K to push enemies off ledges.");
                break;
            case 2:
                route=Tr("碰到藤蔓自动抓住，按 W 爬升，藤 2 左边取片","Touch vines to grab. W climbs. Go left at vine 2.");
                bonus=Tr("用伸缩刺终结盾兵","Use spikes to finish shield guards.");
                break;
            case 3:
                route=Tr("拉 4 号铃接通 B 管，穿管解锁碎片","Ring bell 4. Use pipe B to unlock the shard.");
                bonus=Tr("拉铃，引敌人走过蒸汽口和压板","Lure enemies through steam and presses.");
                break;
            case 4:
                route=Tr("双塔右侧下穿，拿到碎片后 C 管开放","Drop on the right. The shard opens pipe C.");
                bonus=Tr("等敌人聚到桶下，再拉环放桶","Drop the bucket when enemies group up.");
                break;
            default:
                route=Tr("按 E 穿同号门，3 号桶能削弱右岛精英","Use matching portals. Bucket 3 weakens the elite.");
                bonus=Tr("引敌人进入脉冲区或压板下方","Lure enemies into pulses or under presses.");
                break;
        }
        Ui("slot_blue",18,92,392,74,.94f);
        Text(route,33,101,362,26,16,Paper,0,true);
        Text(bonus,33,129,362,26,16,Aqua);
    }
}
}
