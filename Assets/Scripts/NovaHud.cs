using UnityEngine;
using static UnityEngine.Mathf;
namespace Paws {
public sealed partial class Adventure {
    static readonly int[] sectorColors={0x56DBFF,0xFFBE50,0x55EBBE,0xCE9EFF};
    static readonly string[] sectorEnglish={"Diamond","Amber","Jade","Violet"};
    string Sector(int i)=>Tr(Battle.Sectors[i],sectorEnglish[i]);
    void Durability(Battle b){
        Ui("slot_blue",910,12,286,66);
        string n=b.room==0&&!b.Unlocked?Tr("中央水晶","Central crystal"):Sector(b.locks)+Tr("水晶"," crystal");
        Text(n,928,16,168,29,19,Paper,0,true);
        Text(b.Integrity+" / 6",1084,16,92,29,19,Aqua,1,true);
        for(int i=0;i<6;i++){
            RectFill(927+43*i,48,38,15,Ink);
            RectFill(929+43*i,50,34,11,i<b.Integrity?i<3?0xAB92FF:0x5DE6E2:0x394762);
        }
    }
    void CrystalStatus(){
        var b=g.b;
        for(int i=0;i<4;i++){
            int col=sectorColors[i];
            Text(Sector(i),986+67*i,655,62,23,english?12:16,col,-1,true);
            for(int j=0;j<6;j++)RectFill(991+67*i+j*9,681,7,6,b.Crystals[i]>j?col:0x40506A);
        }
        Ui("slot_blue",18,640,349,63);
        int tick=Max(0,b.Beat);
        bool tell=tick<Battle.FireAt;
        bool live=b.Fields.Exists(f=>f.live&&f.key!="trip");
        bool next=!tell&&!live;
        string cmd=english?(b.Pattern==0?"Weave":b.Pattern==1?"Find a gap":"Move out"):b.Pattern==0?"穿过弹隙":b.Pattern==1?"移入空格":"远离圆圈";
        string upcoming=b.Pattern==0?"格栅激光":b.Pattern==1?"区域爆炸":"全屏散弹";
        Text(next?Tr("下一轮    /    ","Next    /    ")+PlayText(upcoming):PlayText(b.AttackName)+"    /    "+cmd,34,645,234,29,18,tell?Gold:live?Red:Aqua,0,true);
        Text(live?english?"Live":b.Pattern==0?"飞行中":b.Pattern==1?"激活中":"引爆中":(Max(1,CeilToInt(((tell?Battle.FireAt:Battle.Interval)-tick)*.2f))*.1f).ToString("0.0")+" s",264,645,85,29,17,Paper,1,true);
        RectFill(35,679,314,9,Ink);
        RectFill(35,679,314*Clamp01(tell?tick/(float)Battle.FireAt:(Battle.Interval-tick)/(float)(Battle.Interval-Battle.FireAt)),9,tell?Gold:live?Red:Aqua);
    }
}
}
