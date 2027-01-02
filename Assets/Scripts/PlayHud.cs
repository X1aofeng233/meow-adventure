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

    string Goal(){
        if(g.IsPractice)return g.CourseTip(english);
        if(g.won){
            if(g.L==5){
                if(!g.CoreReady)return Tr("九命核心正在降落","The core is descending");
                return g.CanWakeCore?Tr("按 E 唤醒九命核心","Press E to wake the core"):
                    Tr("靠近中央的九命核心","Approach the core in the center");
            }
            if(g.trialTime>0)return Tr("试招中 · E 提前结束","Practice · E to finish early");
            if(g.NeedShard){
                if(g.DropAge<Game.Touchdown)return Tr("守护者已败退","Guardian defeated");
                if(g.L==2 && g.p.y<g.ShardY-1.05f)
                    return g.ShardX<0?Tr("二段跳到左侧树枝拾取九命碎片","Double jump to the shard on the left branch.")
                        :Tr("二段跳到右侧树枝拾取九命碎片","Double jump to the shard on the right branch.");
                return Tr("靠近拾取九命碎片","Move close to collect the shard");
            }
            if(g.Since("guardianPickup")<1.32f)
                return Tr("已获得九命碎片","Guardian shard collected");
            if(g.L==2){
                if(!g.token)return Tr("到右岸领取信物，门左侧有猫薄荷","Cross right for the token and catnip.");
                return Tr(g.tried?"到右岸门前按 E 继续":"按 2 试招，右岸门前按 E 继续",
                    g.tried?"E at the right gate to continue":"2  Try skill     E  Exit on the right");
            }
            if(g.L==3&&!g.token)return Tr("二段跳上右台拿羽毛，左台可回血","Take the feather on the right. Heal on the left.");
            if(g.L==4&&!g.token)return Tr("到中央高台拾取信物","Get the token on the high middle platform.");
            if(!g.token)return Tr("右侧拾取信物，左侧回满生命","Take the token on the right. Heal on the left.");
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
        if(g.L==1&&p.x>61&&p.x<76.45f)return Tr("从左侧条纹棚助跑二段跳，向右按 Shift 翻滚","Run off the left awning. Double jump, then Shift to roll.");
        if(g.L==1&&p.x>76.45f&&!g.Ready)return Tr("回程从右墙顶向左二段跳，接 Shift 翻滚","Return from the right wall with a double jump and left roll.");
        if(g.L==3&&g.b==null&&p.y<5.8f&&p.x>50&&p.x<67){
            if(!g.HasMap)return Tr("避开蒸汽，从中间跳到右上方拿碎片","Dodge the steam. Jump from the middle to the upper right.");
            if(!g.BPipeCrossed&&!g.devices.Exists(d=>d.key=="pipe"&&d.a.name=="管道B"&&g.Powered(d)))
                return Tr("B 管未通，向左跳回西廊","Pipe B is off. Jump back to the left.");
        }
        if(g.L==3&&g.BPipeCrossed&&p.y<5&&p.x>53&&p.x<67&&g.HasMap)return Tr("沿井底往右，按 E 乘 B 管返回","Go right. Press E at pipe B to return.");
        if(g.L==4&&p.x>162.7f&&p.floor!=null&&!g.Ready)return Tr("下方是深坑，到左侧 D 管按 E 返回","Pit below. Press E at pipe D to return.");
        if(g.L==5&&p.x>164.65f&&!g.Ready)return Tr("在墙边向左二段跳，回去补足击杀","Double jump left beside the wall to return.");
        if(g.Ready)return Tr("首领门已开启，抵达后按 E","Gate open · Press E at the gate");
        if(!g.HasLesson&&g.L==1&&p.x<28){
            if(p.x<6)return Tr("空格跳跃，最高点再跳一次","Press Space to jump, then again at the apex");
            if(p.x<13)return Tr("从条纹棚向右二段跳，翻过高墙","Double jump right from the awning over the wall.");
            if(p.x<19)return Tr("按住 J 连抓练习猫","Hold J to slash the practice cat");
            return Tr("站在练习猫左侧按 K 推落","Stand on the left and press K to push");
        }
        if(g.L==5&&p.floor?.id=="L5-main-v2-v36"&&g.devices.Exists(d=>d.a.id=="L5-main-v2-v92"&&!d.on&&!d.used))
            return Tr("按 E 放下 3 号桶，削弱右岛精英","Press E to drop bucket 3 on the elite.");
        if(g.HasMap)return Tr($"还需击败 {g.RemainingTotal} 只敌人",RemainingHint());
        if(g.L==1&&p.floor?.id=="market-v2-step")
            return Tr("先从街尾高墙上条纹棚，再折返到屋顶取片","Climb from the street wall to the awnings and roof.");
        if(g.L==3&&!g.BPipeCrossed){
            var pipe=g.devices.Find(d=>d.a.id=="L3-main-v2-v69");
            if(pipe!=null&&g.Powered(pipe))
                return Tr("B 管已通，穿管后跳上右侧高台","Take pipe B and jump up to the right ledge.");
            return Tr("从井左侧跳过尖刺，或拉 4 号铃接通 B 管","Jump past the west spikes or ring bell 4 for pipe B.");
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

    // Translate at draw time. Level objects and mechanism names keep their original IDs.
    string WorldLabel(string s){
        // The click target already shows E. Keep the separate bucket count.
        if(s.StartsWith("E  放桶 "))s=s.Substring(3);
        // The focused action already has one clickable prompt by the player.
        if(g.b==null&&g.transit==null&&s.StartsWith("E  "))return null;
        if(!details){
            if(g.b==null&&(s=="毛线球"||s=="九命碎片"||s=="精英"||s.StartsWith("TP")))return null;
            if(g.b!=null&&g.b.window>0&&s.StartsWith("J  ")&&s.EndsWith(" s"))return null;
            if(g.b!=null&&g.L==4&&(s.StartsWith("蓄电 ")||s.StartsWith("放电 ")))return null;
        }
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
        if(s.Length>3&&s[1]==' '&&s[2]==' '&&(s[0]=='E'||s[0]=='J'||s[0]=='K'||s[0]=='W'||s[0]=='S'))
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
            for(int i=0;i<4;i++)if(s.StartsWith(Battle.Sectors[i]))return Sector(i)+(s.EndsWith("门")?" gate":s.EndsWith("舱")?" Pod":" · Clear");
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
                "等准星变绿，再按 E 开阀"=>"Press E when the reticle turns green.",
                "金色准星跟随你，等它锁定"=>"The gold sight follows you. Wait for lock.",
                "落点已锁定！横移到光柱之间"=>"Locked! Move between the beams.",
                "避开四道光柱和紫羽"=>"Avoid the four beams and purple feathers.",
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
                "假动作！等准星变绿再开阀"=>"Feint! Wait for the green lock.",
                "把空心准星引到亮起的喷口"=>"Lead the hollow reticle to a lit vent.",
                "继续等，准星变绿再按 E"=>"Wait for green, then press E.",
                "跟踪中，等准星变绿再按 E"=>"Tracking. Press E when it turns green.",
                "开阀后向外跑，避开蒸汽"=>"Get clear of the steam!",
                "现在按 E 开阀，然后向外跑"=>"Press E now, then move clear!",
                "快离开落点！"=>"Clear the landing zone!",
                "击落！等它落地再出爪"=>"Down! Wait for Meowl to land.",
                "把准星引到喷口"=>"Lead the reticle to a vent.",
                "喷气太晚，下次绿圈时按 E"=>"Too late. Press E on green next time.",
                "按早了，等准星变绿"=>"Too early. Wait for green.",
                "换到亮起的喷口"=>"Switch to a lit vent.",
                "准星变绿时按 E"=>"Press E on the green reticle.",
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
        if(s=="鱼干币 +20" || s=="鱼干币 +24")return "+"+s.Substring(5)+" coins";
        if(s.StartsWith("鱼干币 +20"))return "+20 coins. Pick up the token.";
        if(s.StartsWith("鱼干币 +24"))return "+24 coins. Find the token on the right bank.";
        if(s=="已拾取守护者碎片")return "Guardian shard collected";
        if(s=="精英已削弱，继续攻击！")return "Elite weakened. Keep attacking!";
        if(g.L==5&&g.b!=null){
            if(s.StartsWith("攻击中央水晶"))return "Break the central crystal for the "+Sector(g.b.ActiveCabinIndex)+" gate";
            if(s.StartsWith("站稳再按")||s.StartsWith("二段跳至"))
                return "Stand at the "+g.b.GateDirection(true)+" gate and press E";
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
            "按 E 返回高台，再从上方管道进入"=>"Press E to return, then use the upper pipe",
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
            "请落地后再试招"=>"Land before trying this skill.",
            "上方空间不足"=>"Not enough room to jump.",
            "商店保护区挡住了推击，请向外推"=>"Blocked! Push away from the shop.",
            "当前姿态无法施放"=>"Cannot use this move right now",
            "举盾中 · 等冲锋结束或按 K 推"=>"Shield up. Wait for the charge or push with K.",
            "缺少八片，请恢复上一入口"=>"Eight shards required. Reload your checkpoint.",
            "先找齐地图碎片，再回到这里"=>"Find the map shard and come back",
            "先在同层按 E 拉铃，让工帽猫踩稳踏钮"=>"Ring the bell here to lure a worker onto the pad",
            "先经过 B 管，再回来取碎片"=>"Use pipe B, then come back for the shard.",
            "B 管已通过，可双向返回"=>"Pipe B works in both directions.",
            "先取双塔下层的碎片，再用 C 管"=>"Get the shard below the towers to use pipe C.",
            "已取碎片，C 管已接通"=>"Shard collected. Pipe C is open.",
            "附近没有可引来的敌人"=>"No enemies within earshot.",
            "出口有危险，稍后重试"=>"Exit unsafe. Try again later.",
            "这只桶已落下"=>"This bucket has already dropped",
            "落桶！离开标记区"=>"Bucket falling! Leave the marked area",
            "备用线路已接通"=>"Backup circuit connected",
            "铃响 5 秒 · 可推入敌人"=>"Bell active for 5s · Push enemies into range",
            "铃声结束后目标返回原位"=>"Targets return when the bell falls silent",
            "铃响了 · 目标抵达后停留 5 秒"=>"Bell rung · Targets wait 5s after arrival",
            "空铃 · 踏钮可走备用线路"=>"No target · Backup circuit available",
            "地图碎片"=>"Map shard  +1",
            "踏钮已点亮，管道双向接通"=>"Pad active · Pipe open in both directions",
            "同桶双杀！"=>"Double bucket KO!",
            "试招结束，已恢复状态"=>"Practice complete · Stats restored",
            "出口被挡，已退回入口"=>"Exit blocked · Returned to entrance",
            "守护者倒下了，拾起右侧信物"=>"Guardian down · Take the token on the right",
            "猫薄荷 · 生命回满"=>"Catnip · HP restored",
            _=>key
        };
        return split<0||key=="地图碎片"?message:message+s.Substring(split);
    }

    void Hints(float x,float y,float w){
        string route,bonus;
        switch(g.L){
            case 1:
                route=Tr("从街尾高墙跳上条纹棚，向右登顶取片","Jump from the street wall to the awnings and roof.");
                bonus=Tr("靠近平台边缘，按 K 把敌人推下去","Press K to push enemies off ledges.");
                break;
            case 2:
                route=Tr("碰到藤蔓自动抓住，按 W 爬升，藤 2 左边取片","Touch vines to grab. W climbs. Go left at vine 2.");
                bonus=Tr("用伸缩刺终结盾兵","Use spikes to finish shield guards.");
                break;
            case 3:
                route=Tr("从左侧跳到井内右上台，或走 B 管","Jump in from the left or take pipe B. Climb to the right.");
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
        FloatingLabel(route,x,y,w,25,15,Paper);
        FloatingLabel(bonus,x,y+25,w,25,15,Aqua);
    }
}
}
