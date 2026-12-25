using UnityEngine;

namespace Meow05
{
    public sealed partial class StarFinale
    {
        GUIStyle typography;
        string Instruction()
        {
            switch(Phase){
                case Step.Shield:return "贴近中央飞碟按 J 破盾    下一扇门在"+GateNames[Locks]+(Locks>=2?"    经下层和中继台折返":"    二段跳上台");
                case Step.Choose:
                    if(transit>0)return "传送中";
                    if(!Accepting)return "门已关闭";
                    if(AtGate)return "按 E 进入"+GateNames[Locks]+"舱";
                    return Locks<2?"二段跳到"+GateNames[Locks]+"门，站稳后按 E":"下层门台 → 内侧中继台 → "+GateNames[Locks]+"门    落地按 E";
                case Step.Fault:return "超时关门    重新击破当前护盾";
                case Step.Operate:
                    if(Open){
                        if(Room==2&&!behind)return "走到右侧管口    按 E 穿过隔墙";
                        return "贴近"+(Room==4?"左":"右")+"侧发光的锁扣    面向它按 J";
                    }
                    if(Room>=3)return "按编号依次二段跳上台，站稳按 E 激活    "+Relays+" / "+RelayCount;
                    if(Room==2&&reload>0)return "吊桶补充中    "+reload.ToString("0.0")+" 秒";
                    if(lure<=0)return "靠近铃铛按 E    引导月尘猫靠近中央";
                    if(Room==1)return "让月尘猫踩住踏钮 0.3 秒    看到爪印后去右边";
                    return drop>0?"吊桶下落中":"等猫聚到吊桶下    靠近拉杆按 E 放桶";
                case Step.Return:return Locks==GateCount?"四舱断电    准备迎战外星小猫":"供能锁已解除    下一扇门在"+GateNames[Locks];
                case Step.Land:return "「把它还给你，这里的灯又要灭了。」";
                case Step.Approach:return "等待攻击结束    爪印亮起时用 J 反击";
                case Step.Line:return "双层扫射    先跳过地面光束，再及时落地";
                case Step.Stars:return "双星追点    避开两次落星，再躲进光柱间隙";
                case Step.Rush:return "失重突进    避开冲刺，再跳过回波";
                case Step.Opening:return "破绽    靠近外星小猫，面向它按 J";
                case Step.Bow:return "外星小猫放下了戒备";
                case Step.Reward:return Token?"到中央核心按 E    一起发出同频呼噜":"触碰右侧同频信物    左侧猫薄荷可回满生命";
                case Step.Share:return "同频呼噜    长按 E 一秒跳过演出";
                default:return "两颗星球的灯，一起亮了。";
            }
        }
        void Fill(Rect r,Color tint){GUI.color=tint;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=White;}
        void Text(Rect r,string value,int size,Color tint,TextAnchor align=TextAnchor.MiddleCenter){
            typography.fontSize=size;typography.normal.textColor=tint;typography.alignment=align;
            GUI.Label(r,value,typography);
        }
        void Label(float x,float y,string label,Color c,float w=92){
            Vector3 pos=route.cam.WorldToViewportPoint(new Vector3(Centre+x,y,0));
            var r=new Rect(pos.x*1024-w*.5f,(1-pos.y)*1024/route.cam.aspect-10,w,20);
            Fill(r,Ink);Text(r,label,13,c);
        }
        void OnGUI()
        {
            if(!route||!font)return;
            if(typography==null)typography=new GUIStyle{font=font,clipping=TextClipping.Clip};
            Matrix4x4 old=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(Vector3.one*(Screen.width/1024f));
            float h=1024/route.cam.aspect;
            Color tone=Room==0?White:Tones[Room-1];
            Fill(new Rect(0,0,1024,54),Ink);
            Text(new Rect(20,0,230,51),Room==0?"05   外星小猫":"0"+Room+"   "+GateNames[Room-1]+"舱",20,tone,TextAnchor.MiddleLeft);
            if(Locks<GateCount){
                string status=Phase==Step.Shield?"破盾   "+Charge+" / "+Required:"本体锁定";
                Text(new Rect(270,0,484,42),"供能锁   "+Locks+" / 4         "+status,18,White);
                for(int i=0;i<GateCount;i++){
                    Fill(new Rect(336+90*i,41,82,5),new Color(.18f,.22f,.33f));
                    float pct=i<Locks?1:i==Locks?(float)Charge/Required:0;
                    Fill(new Rect(336+90*i,41,82*pct,5),Tones[i]);
                }
            }else{
                Text(new Rect(340,2,344,27),Life>0?"外星小猫     "+Life+" / 18":"核心碎片     "+Fragments+" / 9",17,White);
                for(int i=0;i<18;i++)Fill(new Rect(334+i*20,34,17,7),i<Life?(Life>9?Ice:Honey):new Color(.2f,.23f,.35f));
            }
            Text(new Rect(806,0,196,51),"生命   "+hp.CurrentLives+" / 9",18,Ice,TextAnchor.MiddleRight);
            if(Room==0&&Locks<GateCount){
                for(int i=0;i<GateCount;i++){
                    string state=i<Locks?"已解除":i!=Locks?"锁定":transit>0?"传送中":Accepting?"E  进入":Phase==Step.Choose?"已关闭":"待破盾";
                    Label(Gates[i].x,Gates[i].y+2.33f,"0"+(i+1)+"  "+state,i<=Locks?Tones[i]:Color.gray,95);
                }
            }
            if(Phase==Step.Choose||Phase==Step.Operate){
                bool choose=Phase==Step.Choose;
                float left=choose?Mathf.Max(0,Remaining-WarpTime):Remaining;
                var c=left<2?Rose:Tones[Locks];
                Fill(new Rect(378,56,268,34),Ink);
                string caption=choose?(transit>0?"传送中":!Accepting?"已关闭":GateNames[Locks]+"    "+left.ToString("0.00")+" s"):"解除供能锁    "+left.ToString("0.0")+" s";
                Text(new Rect(378,56,268,32),caption,17,c);
                Fill(new Rect(378,88,268*left/(choose?duration-WarpTime:duration),2),c);
                if(!choose){
                    Label(LatchX,2,Open?"J  敲开":"锁定",Open?Honey:White,70);
                    if(Room>=3){
                        for(int i=0;i<RelayCount;i++){
                            var p=Relay(Room,i);
                            Label(p.x,p.y+1.55f,(i+1)+(i<Relays?"  已激活":i==Relays?"  E 激活":"  等待"),i<=Relays?tone:Color.gray,76);
                        }
                    }else if(!Open){
                        Label(-3.9f,1.92f,"E  响铃",Ice,68);
                        if(Room==2)Label(-2.05f,1.44f,"E  放桶",Honey,68);
                    }else if(Room==2)Label(behind?5.15f:2.25f,1.53f,"E  管道",Ice,69);
                }
            }
            if(Phase==Step.Reward){
                if(!Token)Label(2.65f,1.72f,"同频信物",Honey);
                if(!healed)Label(-2.65f,1.5f,"回复大束",Ice);
            }
            bool over=hp.IsDead||paused||Phase==Step.End;
            Fill(new Rect(0,h-60,1024,60),Ink);
            Text(new Rect(22,h-60,790,60),toastEnd>elapsed?message:Instruction(),19,Phase==Step.Opening?Ice:White,TextAnchor.MiddleLeft);
            Text(new Rect(785,h-60,216,60),"Esc  暂停     碎片  "+Fragments+"/9",15,Ice,TextAnchor.MiddleRight);
            if(over){
                Fill(new Rect(0,h*.5f-59,1024,118),Ink);
                Text(new Rect(0,h*.5f-45,1024,48),paused?"已暂停":hp.IsDead?"信号中断":"共享结局    9 / 9",28,Honey);
                Text(new Rect(0,h*.5f+4,1024,39),paused?"Esc  继续":hp.IsDead?"R  重试首领战    Backspace  重开第五关":"夜市和喵星同时亮起了灯。    Backspace  重新开始",17,White);
            }
            GUI.matrix=old;
        }
    }
}
