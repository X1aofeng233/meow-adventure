using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class Adventure {
    const int Ink=0x10192F,Night=0x192643,Paper=0xFFF3CF,Gold=0xFFD27D,Aqua=0x86F5EA,Grey=0xBCD7ED,Red=0xFF9982;
    const int BrassInk=0x512036;
    HudLayer layer;
    string Tr(string cn,string en)=>english?en:cn;
    static string Clock(float t)=>((int)t/60).ToString("00")+":"+((int)t%60).ToString("00");
    static Color Col(int c,float a=1)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,(byte)(255*a));
    void RectFill(float x,float y,float w,float h,int color,float a=1)=>layer.Box(x,y,w,h,Col(color,a));
    void Ui(string id,float x,float y,float w,float h,float opacity=1)=>UiArt.Draw(layer,id,x,y,w,h,opacity);
    void Panel(float x,float y,float w,float h,int fill=Ink,int edge=0x394762,float a=.98f){
        Ui(edge==Aqua?"slot_jade":edge==Gold?"slot_gold":"slot_blue",x,y,w,h,a);
    }
    void Text(string s,float x,float y,float w,float h,int size=19,int color=Paper,int align=0,bool bold=false){
        layer.Text(s,x,y,w,h,size,Col(color),align,bold);
    }
    void Picture(string key,float x,float y,float w,float h,float opacity=1,float seconds=0){
        var sp=Art.Get(key,seconds);if(!sp)return;
        var b=Art.Bounds(sp);
        float k=Min(w/b.width,h/b.height);
        layer.Stamp(sp,x+w*.5f-b.center.x*k,y+h*.5f+b.center.y*k,k,k,new Color(1,1,1,opacity));
    }

    void Veil(float a=.66f)=>RectFill(640-layer.Width/2,360-layer.Height/2,layer.Width,layer.Height,0x060B20,a);
    void Backdrop(string id){
        var size=UiArt.Get(id).bounds.size;
        float scale=Max(layer.Width/size.x,layer.Height/size.y);
        float w=size.x*scale,h=size.y*scale;
        Ui(id,640-w/2,360-h/2,w,h);
    }
    void Rule(float x,float y,float w){
        RectFill(x,y,w,1,0xBA8555,.65f);
        RectFill(x+4,y+1,w-8,1,0x0A0E23);
    }
    void Frame(string title,float x,float y,float w,float h){
        Ui("tassel",x+18,y+h-24,20,62);
        Ui("tassel",x+w-38,y+h-24,20,62);
        Ui("frame_gold",x,y,w,h);
        Ui("slot_blue",x+16,y+16,w-32,h-36);
        Ui("cloud",x+36,y+24,104,29,.3f);
        Ui("cloud",x+w-138,y+h-62,104,29,.3f);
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
        if(icon!=null){
            Ui(icon,x+16,top+h/2-17,34,34);
            RectFill(x+56,top+h/2-12,1,24,0xBE8B57,.7f);
        }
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
        else if(g.page==Page.Play&&ScopeAway){ScopeView();layer.End();return;}
        else if(g.page==Page.Play){
            layer.ReserveHero(world.Cam.WorldToViewportPoint(new Vector3(g.p.x,g.p.y,0)));
            world.Labels(layer);
            Hud();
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
        layer.End();
    }
}
}
