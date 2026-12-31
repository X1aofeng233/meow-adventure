using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class Adventure {
    const int HudMint=0x83ffeb,HudGold=0xffdb8c,HudWhite=0xe6eeff;
    static readonly string[] GearButtons={"hudGear0","hudGear1","hudGear2"};
    float hudInset;
    Vector2 heroScreen;

    // Only called during live play. Input, the game clock and authored levels
    // remain owned by Adventure and Game, including in recorded playbacks.
    void Hud(){
        if(g.ending>0){
            FloatingLabel(Tr("同频呼噜","Purring in harmony"),280,545,720,66,40,Gold,-1);
            return;
        }
        hudInset=Round((layer.Height-720)/2);
        // In transit the physics body stays at the entrance. Fade the HUD around the moving paw.
        var pos=new Vector3(g.p.x,g.p.y,0);
        if(g.RidingPipe)g.trip.path.Sample(g.trip.Distance,out pos.x,out pos.y,out _,out _);
        var feet=world.Cam.WorldToViewportPoint(pos);
        heroScreen=new Vector2(640+(feet.x-.5f)*layer.Width,360-(feet.y-.5f)*layer.Height);
        UpdateHudFocus();
        layer.OffsetY=-hudInset;
        HeroVitals();
        EncounterHud();
        PlayProgress();
        CollectToHud();
        PlayTools();
        layer.OffsetY=hudInset;
        PlayEquipment();
        PawHud();
        PlayFeedback();
        layer.OffsetY=0;
        PlayContext();
        layer.OffsetY=-hudInset;
        EncounterDetail();
        HudDetails();
        layer.OffsetY=0;
    }
    int TerrainGoal=>Max(2,g.L);
    void HeroVitals(){
        var r=g.r;
        bool high=heroScreen.y+hudInset<152&&heroScreen.x<365&&hoverId!="hudHero";
        float fade=high?.38f:1;
        Hit("hudHero",16,13,319,76,KeyCode.None);
        HudShadow("portrait",16,13,76,76,.7f*fade);
        HudArt("portrait",16,13,76,76,fade);
        for(int i=0;i<9;i++){
            float x=100+Round(i*26f);
            string id=i<r.hp?"heart_on":"heart_off";
            float lift=i==r.hp&&g.hitFlash>0?3:0;
            float alpha=i==0&&r.hp<=2?.85f+.15f*Cos(g.visualTime*2*PI):1;
            HudShadow(id,x,26-lift,24,22,.78f*fade);
            HudArt(id,x,26-lift,24,22,fade*alpha);
        }
        bool powered=r.power>0;
        float filled=powered?r.power/(r.Suit==5?20:15):r.energy/100f;
        HudShadow("track",103,55,226,16,.66f*fade);
        RectFill(106,58,220,10,0x111c37,fade);
        if(filled>0)HudBar(powered||r.energy>=100?"gold":"aqua",103,55,226,16,(3+220*filled)/226,fade);
        HudArt("track",103,55,226,16,fade);
    }
    void PlayProgress(){
        const float x=905,y=17;
        Hit("hudProgress",x,y,302,64,KeyCode.None);
        float a=heroScreen.y+hudInset<147&&heroScreen.x>872&&hoverId!="hudProgress"?.34f:1;
        HudShadow("resources",x,y,302,64,.68f*a);
        HudArt("resources",x,y,302,64,a);
        Picture("fish",x+16,y+7,24,24,a);
        HudLabel(g.r.coins.ToString(),x+47,y+5,55,27,18,HudGold,0,a);
        Picture("shard",x+110,y+7,24,24,a);
        float arrival=CounterAge;
        float pulse=arrival>=0&&arrival<.4f?Sin(PI*arrival/.4f):0;
        HudLabel(VisibleShards+"/9",x+139,y+5-2*pulse,47,27,18+RoundToInt(4*pulse),HudMint,0,a);
        HudArt("clock",x+210,y+10,18,18,a);
        HudLabel(Clock(g.time),x+229,y+6,57,26,16,HudWhite,1,a);
        if(g.L==5&&g.b!=null){
            bool locked=!g.won||g.Since("peace")<WorldView.CoreReleaseDelay;
            HudArt(locked?"lock":"tick",x+16,y+40,16,16,a);
            HudLabel(locked?Tr("核心封锁","Locked"):Tr("封锁解除","Released"),x+36,y+36,english?78:68,24,14,locked?HudGold:HudMint,0,a);
        }else{
            HudArt(g.HasMap?"tick":"gem",x+16,y+40,16,16,a);
            bool pending=g.HasMap && g.L<=4 && (!g.won||g.NeedShard||arrival<0);
            HudLabel(pending?Tr("地图碎片","Map shard"):g.HasMap?Tr("碎片齐全","Shards"):Tr("寻找碎片","Find shard"),x+36,y+36,pending?65:english?78:68,24,14,g.HasMap?HudMint:HudGold,0,a);
        }
        HudLabel(Tr("击败","KOs"),x+108,y+36,35,24,14,HudWhite,1,a);
        HudLabel(g.Credited+"/"+g.Need,x+148,y+36,55,24,16,g.HuntComplete?HudMint:HudGold,0,a);
        HudLabel(Tr("地形杀","Traps"),x+208,y+36,49,24,14,HudWhite,1,a);
        HudLabel(g.terrain.ToString(),x+262,y+36,27,24,16,g.terrain>=TerrainGoal?HudMint:HudGold,0,a);
    }
    void PlayTools(){
        Hit("pause",1217,17,46,52,KeyCode.Escape);
        float y=pressedId=="pause"?19:17;
        HudShadow("suspend",1217,y,46,52);
        HudArt("suspend",1217,y,46,52);
        HudArt("pause",1230,y+7,20,20);
        HudLabel("Esc",1217,y+28,46,19,13,hoverId=="pause"?HudMint:HudGold,-1);
        void Key(string id,string cap,KeyCode key,int top){
            Hit(id,1220,top,40,34,key);
            int yy=pressedId==id?top+2:top;
            HudShadow("utility",1220,yy,40,34);
            HudArt("utility",1220,yy,40,34);
            HudLabel(cap,1220,yy,40,34,16,hoverId==id||id=="tips"&&details?HudMint:HudWhite,-1);
        }
        if(g.b==null)Key("map","M",KeyCode.M,76);
        Key("tips","T",KeyCode.T,g.b==null?117:76);
    }
    void PlayEquipment(){
        for(int i=0;i<3;i++){
            int set=g.r.set[i],x=21+59*i;
            string id=GearButtons[i];
            bool active=hoverId==id||HudShow(id);
            float a=heroScreen.y-hudInset>638&&Abs(heroScreen.x-x-25)<62&&!active?.38f:set>0||active?1:.72f;
            Hit(id,x,649,50,50,KeyCode.None);
            HudShadow("slot",x,649,50,50,.7f*a);
            HudArt("slot",x,649,50,50,a);
            if(set>0)Picture(ShopArt(i+3,set),x+7,active?654:656,36,36,a);
            else HudLabel(ShopSlot(i),x+4,649,42,50,13,Grey,-1,.73f*a);
        }
    }
    void PlayFeedback(){
        string message=g.toast>0?g.message:g.L==3&&g.b!=null&&!g.won?g.b.Feedback:null;
        if(string.IsNullOrEmpty(message))return;
        string line=PlayText(message);
        int width=30;
        foreach(char c in line)width+=c>127?15:c==' '?5:8;
        var toast=PawprintType.Find("toast",line);
        width=toast?Clamp((int)toast.bounds.size.x+24,106,500):Clamp(width,106,348);
        int y=heroScreen.x<558&&heroScreen.y-hudInset>540?653:599;
        if(!PawprintType.Draw(layer,toast,542-width*.5f,y+16.5f,width-24,31))
            FloatingLabel(line,554-width,y,width-24,33,16,HudGold,-1);
    }
    void PlayContext(){
        if(g.b!=null||g.transit!=null||g.Crossing)return;
        var scope=NearbyScope();
        if(scope!=null){ScopePrompt(scope);return;}
        var d=g.Closest();
        foreach(var item in g.drops){
            if(!item.taken&&item.shop!=null&&g.Near(item.x,item.y,1)&&(d==null||Abs(item.x-g.p.x)<Abs(d.x-g.p.x))){
                PlayPrompt("equip",KeyCode.E,Tr("比较装备","Compare gear"));
                return;
            }
        }
        if(d==null)return;
        switch(d.key){
            case "shop": PlayPrompt("shop",KeyCode.B,Tr("补给商店","Shop"),g.L==2&&d.a.stop=="end"?d:null);return;
            case "door": PlayPrompt("gate",KeyCode.G,Tr("首领门","Boss gate"),d);return;
        }
        string text=d.key switch {
            "bell"=>Tr("拉铃","Ring bell"),
            "rope"=>Tr(g.L==5?"拨杆放桶":"拉环放桶","Drop bucket"),
            "portal"=>Tr("传送","Portal")+"  "+d.a.name,
            "pipe"=>g.Powered(d)?(g.L==4?Tr(d.a.name[0]+" 管 · 双向","Pipe "+d.a.name[0]+" · Both ways"):Tr("穿管","Use pipe")):d.a.requires=="shard"?Tr("先取碎片","Shard needed"):Tr("先点亮踏钮","Power the pad"),
            "guide"=>Tr("哈基米德 · 教学","Hajimide · Tutorial"),
            _=>Tr("交谈","Talk")
        };
        PlayPrompt("use",KeyCode.E,text);
    }
    void PlayPrompt(string id,KeyCode key,string text,Device anchor=null){
        const float gap=7;
        string name=key.ToString();
        var cap=PawprintType.Find("key",name);
        var glyph=PawprintType.Find("prompt",text);
        float letter=cap?cap.bounds.size.x:13;
        float body=0;
        if(glyph)body=glyph.bounds.size.x;
        else foreach(char c in text)body+=c>127?17:c==' '?5:9;
        // Keep the original generous clickable region around the compact glyphs.
        float w=letter+gap+body+18;
        // The last forest merchant shares a ledge with the gate. Keep both
        // clickable prompts above their own roof as the player walks past.
        float center=heroScreen.x,top=heroScreen.y-119;
        if(anchor!=null){
            var point=world.Cam.WorldToViewportPoint(new Vector3(anchor.x,anchor.y+2.65f,0));
            center=640+(point.x-.5f)*layer.Width;
            top=360-(point.y-.5f)*layer.Height-15;
        }
        float x=Round(Clamp(center-w/2,16,1264-w));
        float y=Round(Clamp(top,121-hudInset,543+hudInset));
        if(heroScreen.y-y<89)y=heroScreen.y+18;
        for(int i=0;i<3&&!layer.LabelSpaceFree(new Rect(x-2,y-2,w+4,34));i++){
            if(y-34<114-hudInset||y>heroScreen.y)y+=34;else y-=34;
        }
        Hit(id,x,y,w,30,key);
        float left=x+9,mid=y+15;
        if(!PawprintType.Draw(layer,cap,left+letter*.5f,mid,letter,32))
            FloatingLabel(name,left,y,letter,30,17,HudGold,-1);
        left+=letter+gap;
        if(!PawprintType.Draw(layer,glyph,left+body*.5f,mid,body,32))
            FloatingLabel(text,left,y,body,30,16,hoverId==id?Paper:HudMint,-1);
    }
}
}
