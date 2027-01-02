using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class Adventure {
    const int Ink=0x10192F,Night=0x192643,Paper=0xFFF3CF,Gold=0xFFD27D,Aqua=0x86F5EA,Grey=0xBCD7ED,Red=0xFF9982;
    const int BrassInk=0xFFF6D8;
    HudLayer layer;
    string Tr(string cn,string en)=>english?en:cn;
    static string Clock(float t)=>((int)t/60).ToString("00")+":"+((int)t%60).ToString("00");
    static Color Col(int c,float a=1)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,(byte)(255*a));
    void RectFill(float x,float y,float w,float h,int color,float a=1)=>layer.Box(x,y,w,h,Col(color,a));
    void Ui(string id,float x,float y,float w,float h,float opacity=1){
        // Small prompts over a bright playfield need their own ink backing.
        if((id=="slot_blue"||id=="slot_gold")&&((mode=="game"&&g.page==Page.Play&&!ComicActive)||mode=="menu")){
            RectFill(x+3,y+2,w-6,h-4,0x061427,opacity*.74f);
        }
        UiArt.Draw(layer,id,x,y,w,h,opacity);
    }
    void Panel(float x,float y,float w,float h,int fill=Ink,int edge=0x394762,float a=.98f){
        Ui(edge==Aqua?"slot_jade":edge==Gold?"slot_gold":"slot_blue",x,y,w,h,a);
    }
    void Text(string s,float x,float y,float w,float h,int size=19,int color=Paper,int align=0,bool bold=false){
        layer.Text(s,x,y,w,h,size,Col(color),align,bold);
    }
    void Picture(string key,float x,float y,float w,float h,float opacity=1,float seconds=0){
        if(key=="guide"&&g!=null&&g.page==Page.Guide)MoonHalo(x+w*.5f,y+h*.45f,98,82,0xffba74,.22f);
        var sp=Art.Get(key,seconds);if(!sp)return;
        var b=Art.Bounds(sp);
        float k=Min(w/b.width,h/b.height);
        layer.Stamp(sp,x+w*.5f-b.center.x*k,y+h*.5f+b.center.y*k,k,k,new Color(1,1,1,opacity));
    }

    void Veil(float a=.66f)=>RectFill(640-layer.Width/2,360-layer.Height/2,layer.Width,layer.Height,0x050D1D,a);
    void Backdrop(string id){
        var size=UiArt.Get(id).bounds.size;
        float scale=Max(layer.Width/size.x,layer.Height/size.y);
        float w=size.x*scale,h=size.y*scale;
        Ui(id,640-w/2,360-h/2,w,h);
    }
    void Rule(float x,float y,float w){
        MoonMark("thread",x+w*.5f,y+1,w,4,0xa0bfc3,.4f);
    }
    void Frame(string title,float x,float y,float w,float h){
        MoonHalo(x+w/2,y+h*.5f+8,w*.75f,h*.83f,0x010817,.64f);
        Ui("frame_gold",x,y,w,h);
        Ui("slot_blue",x+16,y+16,w-32,h-36);
        Ui("ribbon",x+w/2-202,y-24,404,64);
        Text(title,x+w/2-136,y-23,272,54,29,Paper,-1,true);
    }
    void KeyCap(string label,float x,float y,float w=54){
        Ui("key_idle",x,y,w,40);
        Text(label,x+4,y-3,w-8,40,19,Paper,-1,true);
    }
    void Tool(string id,string icon,float x,float y,KeyCode key){
        Hit(id,x,y,52,50,key);
        string state=State(id);
        Ui("tool_"+state,x,y,52,50);
        Ui(icon,x+9,y+(state=="down"?8:5),34,34);
    }
    void Option(int i,string label,float x,float y,float w,float h,string icon=null){
        string id=mode+(mode=="game"?g.page.ToString():"")+i;
        Hit(id,x,y,w,h,KeyCode.E,i);
        string state=State(id,selection==i);
        Ui("action_"+state,x,y,w,h);
        float top=y+(state=="down"?1:-2);
        float inset=icon==null?14:62;
        if(icon!=null)Ui(icon,x+16,top+h/2-17,34,34,state=="idle"?.77f:1);
        Text(label,x+inset,top,w-inset-14,h,21,state=="idle"?Paper:BrassInk,-1,true);
    }
    void PaintUI(){
        if(layer==null)layer=new HudLayer(world.Cam){LabelText=WorldLabel};
        layer.Begin(world.Cam);
        hits.Clear();
        if(ComicActive){DrawComic();layer.End();return;}
        if(mode=="route")RoutePanel();
        else if(mode!="game")Menu();
        else if(g.page==Page.Guide)GuidePanel();
        else if(g.Introducing)EntranceHud();
        else if(g.page==Page.Play&&ScopeAway){ScopeView();layer.End();return;}
        else if(g.page==Page.Play){
            layer.ReserveHero(world.Cam.WorldToViewportPoint(new Vector3(g.p.x,g.p.y,0)));
            world.Labels(layer);
            Hud();
            if(g.b!=null)FightGuideHud();
            if(g.EnteringBoss)EntranceSkipButton();
        }
        else Overlay();
        if(noticeTime>0){
            float y=mode=="game"&&g.page==Page.Play?510:mode=="menu"?635:653;
            if(mode=="game"&&g.page==Page.Play)FloatingLabel(notice,406,y,468,48,19,Gold,-1);
            else {
                Ui("slot_gold",390,y,500,48);
                Text(notice,406,y,468,48,19,Gold,-1,true);
            }
        }
        DrawEarned();
        AwardDemoCaption();
        layer.End();
    }
    partial void AwardDemoCaption();
}
}
