using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws.Editor {
// All children are in local coordinates. The root remains the gameplay anchor.
public static class SceneActors {
    static Color C(uint rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
    static readonly Color Gold=C(0xFFCC56), Ice=C(0x81E8FF), Mint=C(0x72FFCD), Steel=C(0x7192A9);
    static readonly Color[] Links={Ice,Gold,Mint,C(0xFF8DA4),C(0xCA9CFF),C(0xFF9969),C(0x8DBDFF)};

    public static bool Draft(Map map,Node n) => false;

    public static void Place(Map map,Node n,Transform root) {
        bool draft=Draft(map,n),arena=map.boss;
        int l=map.level;
        if(draft)root.name+=" · 草图预留";
        Color Shade(Color c){if(draft)c.a*=.34f;return c;}
        void Art(string key,float h,float w=0,float y=0,float x=0,int order=20,int face=1,bool actor=false,Color? tint=null) {
            SceneArt.Put(root,key,x,y,h,w,order,face,actor,Shade(tint??Color.white));
        }
        void Bar(string name,float x,float y,float w,float h,Color color,int order=16,float angle=0) {
            var sr=SceneArt.Rect(root,name,x,y,w,h,order,Shade(color));
            if(angle!=0)sr.transform.localRotation=Quaternion.Euler(0,0,angle);
        }
        void Dashes(string name,float left,float right,float y,Color color) {
            int count=CeilToInt((right-left)/.34f);
            float pitch=(right-left)/count;
            for(int i=0;i<count;i++)Bar(name,left+(i+.5f)*pitch,y,pitch*.62f,.05f,color);
        }
        if(n.kind=="敌人"){
            var f=new Foe {data=n};
            float h=arena?(l==1?.9f:.85f):f.Elite?1.06f:.81f;
            Art(f.ArtKey(l),h,order:35,face:-1,actor:true);
            return;
        }
        if(n.kind=="首领"){
            Art(l==5?"B05ufo":"B0"+l,l==5?1.38f:l==3?1.7f:1.52f,y:l==5?6.66f:0,order:36,face:-1,actor:true);
            return;
        }
        // Scripted rooms have their own resting poses and interaction heights.
        if(arena)switch(n.name){
            case "落点":Art("idle",.74f,order:40,actor:true,tint:new Color(1,1,1,.65f));return;
            case "能量补给":Art("gem",.35f,y:.16f);return;
            case "炸弹":Art("bomb",.85f);return;
            case "伏击点":
                Battle.WuBushSize(map.tiles,n.x,n.y,out float bushW,out float bushH);
                Art("bush",bushH,bushW);
                return;
            case "管":case "管道":if(l==5){Art("pipe",.74f,.74f,tint:Mint);return;}Art("pipe",l==3?1.13f:1,l==3?1:.95f,tint:l==3?C(0xB5BCCD):Mint);return;
            case "回复大束":Art("mintBig",.74f,y:.16f);return;
            case "夜枭羽毛":case "圆头猫信物":case "同频信物":Art("token"+l,.84f,y:.16f);return;
            case "虫洞":Art("wormhole",2.09f);return;
            case "中央水晶":case "供能水晶":
                Art("starCrystal",.98f,y:.14f);
                for(int i=0;i<6;i++)Bar("耐久",(i-2.5f)*.243f,1.32f,.20f,.115f,Ice);
                return;
            case "定时激光":
                Bar("定时光束",0,.30f,n.w,n.h,C(0xFF614A));
                Bar("光芯",0,.30f,n.w,.11f,C(0xFFF4D3),17);
                foreach(int side in new[]{-1,1})Bar("发射端",side*n.w*.5f,.3f,.18f,.61f,Steel,18);
                return;
            case "九命核心":Art("matching",1.10f);return;
            case "青菱门":case "琥珀门":case "翡翠门":case "紫晶门":
                Art("portal",1.14f,1.2f,tint:n.y>5?(n.x<0?Mint:Links[4]):(n.x<0?Ice:Gold));
                Bar("舱门",0,.54f,.43f,.43f,n.y>5?(n.x<0?Mint:Links[4]):(n.x<0?Ice:Gold),21,45);
                return;
        }
        var d=new Device(n);
        string key=n.name=="拉杆"?"rope":d.key;
        switch(key){
            case "start":Art("idle",.74f,order:40,actor:true);break;
            case "guide":Art("guide",.96f,face:-1);break;
            case "shop":
                Art("shopBack",1.86f,2.1f,order:12,tint:C(0xE1C8BC));
                Art(n.merchantId,1.03f,y:.27f,face:-1,actor:true);
                Art("shop",.52f,1.92f,order:21);
                break;
            case "door":
                Art("door",1.75f,1.55f,tint:C(0xAFAEC0));
                Art("lock",.53f,y:.47f,order:21);
                break;
            case "flag":Art("flag",.94f);break;
            case "shard":
                Art("shard",.66f,y:.16f);
                if(n.requires=="B-pipe-transit")Art("lock",.48f,y:.22f,order:21);
                break;
            case "yarn":Art("yarn",.44f,y:.16f);break;
            case "mint":Art("mint",.55f,y:.16f);break;
            case "box":Art("box",.83f);break;
            case "bell":
                float foot=arena&&l==5?-.48f:0;
                Art("cord"+l,.44f,.085f,foot+.61f,order:17);
                Art("call"+l,.68f,y:foot+.045f);
                break;
            case "button":Art("button"+l,.26f,1.17f);break;
            case "vine":
                for(float y=0;y<n.h;y+=.65f)Art(y==0?"vineEnd":"vine",Min(.69f,n.h-y+.03f),.32f,y);
                Art("vineTop",.48f,.58f,n.h-.44f,order:21);
                break;
            case "barrel":
                float height=arena?1:1.04f;
                Art("rope"+l,.56f,.072f,height-.16f,order:17);
                Art("hook"+l,.36f,y:height+.19f,order:18);
                Art("barrel"+l,height,1.43f);
                break;
            case "rope":
                Art("release"+l,l==4?1.28f:.83f,y:l==4?.16f:.035f);
                break;
            case "portal":case "pipe":
                bool tp=key=="portal";
                char first=n.name[0],last=n.name[n.name.Length-1];
                int index=tp?last-'1':(first>='A'&&first<='G'?first:last)-'A';
                bool locked=l==3&&!tp&&index<2||n.requires=="shard";
                Art(key,tp?1.58f:.83f,tp?1.34f:.84f,tint:locked?C(0xA7A7AE):Links[Clamp(index,0,6)]);
                if(locked)Art("lock",.36f,y:.32f,order:21);
                break;
            case "press":
                Bar("压机吊架",0,.9f,d.w*.8f,.15f,C(0x111C33));
                Bar("液压杆",0,.685f,.23f,.45f,C(0x8699AF));
                Art("press"+l,.72f,d.w);
                break;
            case "gear":
                Dashes("齿轮轨道",-n.travel,n.travel,.7f,Steel);
                Art("gear",d.h,d.w,tint:Steel);
                break;
            case "laser":
                Art("laserCap",.7f,.34f,.1f,-d.w*.5f,face:-1,tint:Steel);
                Art("laserCap",.7f,.34f,.1f,d.w*.5f,tint:Steel);
                break;
            case "pulse":Art("pulse",1.05f,1.05f,-.525f,tint:Steel);break;
            case "spikes":Art("spikes"+l,.22f,d.w,tint:Steel);break;
            case "steam":case "electric":
                Bar("底座",0,.075f,d.w,.15f,C(0x111C33));
                Art(key,d.h,d.w,tint:new Color(1,1,1,.6f));
                break;
            default:throw new System.InvalidOperationException("未匹配的关卡素材 "+n.id+" "+key);
        }
    }
}
}
