using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class Adventure {
    // Split the line at the key so the button can be accentuated without
    // inserting rich text into the localized font.
    void FightLine(Battle b,int index,out string head,out string key,out string tail){
        key=tail=null;
        switch(b.level){
            case 1:
                head=Tr("趁它扑空，按住","Hold");key="J";tail=Tr("连续反击","to counter the missed pounce");return;
            case 2:
                head=Tr("面向哑弹，按","Face the dud. Press");key="K";
                tail=b.WuShield?Tr("推回破盾","to break the shield"):Tr("推回去","to launch it");return;
            case 3:
                // A dotted reticle follows the hero. Never advertise E while
                // tracking, during a feint, or after the safe pressure window.
                if(b.SweetSpot&&b.Aligned(index)&&b.Available(index)){
                    head=Tr("绿圈锁定！按","Green lock! Press");key="E";tail=Tr("开阀后撤离","then move away");
                }else head=b.Feint?Tr("假动作，等准星变绿","Feint! Wait for green")
                    :Tr("把准星引到喷口，等它变绿","Lure the reticle here. Wait for green");
                return;
            case 4:
                head=b.NeonLocked?Tr("已锁定，快离开电板！","Locked! Get off the plate!")
                    :Tr("引它跳上电板，锁定后闪开","Lure the slam here. Dodge on lock");return;
            default:
                head=Tr("按住","Hold");key="J";tail=Tr("击碎水晶，打开星门","to break the crystal and open the gate");return;
        }
    }
    static float GuideWidth(string s){
        if(string.IsNullOrEmpty(s))return 0;
        float width=0;
        foreach(char c in s)width+=c>127?20:c==' '?5:"fijlrtI.,!".IndexOf(c)>=0?6:11;
        return Round(width);
    }
    void GuideCutout(float x,float y,float w,float h,int color,float opacity){
        RectFill(x+8,y,w-16,h,color,opacity);
        RectFill(x+4,y+3,4,h-6,color,opacity);RectFill(x+w-8,y+3,4,h-6,color,opacity);
        RectFill(x+1,y+6,3,h-12,color,opacity);RectFill(x+w-4,y+6,3,h-12,color,opacity);
    }
    Battle pinnedEncounter;
    int lastGuide=-1;
    float nearbySince;
    void FightGuideHud(){
        var b=g.b;
        int index=world.nearbyGuide;
        if(b==null||g.won||g.Introducing||g.page!=Page.Play||g.RidingPipe||hudInfo!=null||index<0||b.GuideComplete){
            lastGuide=-1;return;
        }
        if(lastGuide!=index||pinnedEncounter!=b||g.sceneTime<nearbySince){
            pinnedEncounter=b;lastGuide=index;nearbySince=g.sceneTime;
        }
        FightLine(b,index,out string head,out string key,out string tail);
        float first=GuideWidth(head),last=GuideWidth(tail);
        float w=Round(36+first+(key==null?0:48+last)),h=50;
        var anchor=world.guideAnchor;
        var v=world.Cam.WorldToViewportPoint(new Vector3(anchor.x,anchor.y,0));
        float px=Round(640+(v.x-.5f)*layer.Width),py=Round(360-(v.y-.5f)*layer.Height);
        float left=Round(Clamp(px-w/2,660-layer.Width/2,620+layer.Width/2-w));
        // Above the counter timer or crystal HP. Leave solid and hollow
        // reticles in plain view even on very wide displays.
        float lift=b.level==1?189:b.level==5?138:b.level==2?106:b.level==3?140:128;
        float floor=360-layer.Height/2+123;
        float y=Max(floor,py-lift-h+(!lowFX?5*Clamp01(1-(g.sceneTime-nearbySince)/.12f):0));
        y=Round(y);
        for(int j=0;j<4;j++){
            if(layer.LabelSpaceFree(new Rect(left-3,y-3,w+6,h+14)))break;
            if(y-27<floor)return;
            y-=27;
        }
        const int rim=0xffdb84,edge=0x081224,face=0x111d34;
        GuideCutout(left-3,y-3,w+6,h+7,edge,.93f);
        GuideCutout(left,y,w,h,rim,1);
        GuideCutout(left+2,y+2,w-4,h-4,face,.98f);
        float tip=Clamp(px,left+22,left+w-22);
        for(int j=0;j<5;j++){
            float d=15-j*3;
            RectFill(tip-d,y+h-2+j*3,2*d,3,rim);
            if(j<4)RectFill(tip-d+3,y+h-2+j*3,2*d-6,3,face);
        }
        float x=left+18;
        HudLabel(head,x,y,first,h,english?18:20,0xfff5d8,-1);
        if(key!=null){
            x+=first+8;
            RectFill(x,y+9,32,34,0xb5782d);
            RectFill(x,y+8,32,31,0xffdb7a);
            RectFill(x+1,y+8,30,2,0xfff5be);
            layer.Text(key,x,y+7,32,32,21,Col(0x301e2b,1),-1,true);
            HudLabel(tail,x+40,y,last,h,english?18:20,0xfff5d8,-1);
        }
    }
}
}
