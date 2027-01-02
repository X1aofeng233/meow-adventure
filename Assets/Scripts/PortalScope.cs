using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
// Mounting sides are art direction only. A gate's live, reciprocal link is
// the sole source of the remote location, even after moving either endpoint.
internal static class PortalScope {
    internal static int Index(Device gate)=>gate.a.name[2]-'1';
    internal static bool Left(Device gate)=>gate.x<gate.a.tx;
    internal static float X(Device gate){
        if(gate.a.id=="lesson-blue1")return gate.x-1.03f;
        if(gate.a.id=="lesson-gold1")return gate.x-1.18f;
        // X offsets from each footprint. Leave space for the rim, switches,
        // short ledges and the wall above the third gate.
        switch(Index(gate)){
            // TP1 shares the first platform with the guide. TP2's lower
            // landing has a pulse on its left and a solid wall to the right.
            case 0: return gate.x+(Left(gate)?.96f:1.45f);
            case 1: return gate.x+(Left(gate)?1.45f:-.93f);
            case 2: return gate.x-(Left(gate)?1.40f:1.08f);
            case 3: return gate.x-(Left(gate)?1.40f:1.07f);
            case 4: return gate.x-1.40f;
            default:return gate.x+(Left(gate)?-1.40f:1.40f);
        }
    }
}

public sealed partial class Adventure {
    const float ScopeDelay=.24f;
    Device scopeSource,scopeDestination;
    float scopeAge,scopeDuration,scopeReturnTime,scopeReturnFrom,scopeReturnDuration;
    bool returning,scopePointer;
    bool ScopeAway=>scopeSource!=null&&(scopeAge>=ScopeDelay||returning);
    Device NearbyScope(){
        if(mode!="game"||g.L!=5||g.b!=null||g.page!=Page.Play||g.Crossing||g.RidingPipe||
            g.transit!=null||g.p.floor==null||g.stun>0||g.glide>0||g.ending>0||
            g.act!=""||g.r.hp<=0)return null;
        if(g.IsPractice){
            var portal=g.PlanetPortal();
            if(portal==null||!PortalScope.Left(portal))return null;
            float dx=Abs(g.p.x-PortalScope.X(portal));
            return dx<.53f&&dx<Abs(g.p.x-portal.x)?portal:null;
        }
        Device nearest=null;
        float distance=.86f;
        foreach(var d in g.devices){
            if(d.key!="portal"||g.LessonGate(d)||Abs(d.y-g.p.y)>.24f)continue;
            float dx=Abs(g.p.x-PortalScope.X(d));
            if(dx>=distance||dx>=Abs(g.p.x-d.x))continue;
            nearest=d;distance=dx;
        }
        if(nearest==null)return null;
        // Leave priority for all non-portal interactions and equipment drops
        // exactly as in Use. The near half of the gate retains immediate E.
        var action=g.Closest();
        if(action!=null&&action!=nearest)return null;
        foreach(var drop in g.drops)
            if(!drop.taken&&drop.shop!=null&&g.Near(drop.x,drop.y,1)&&
                (action==null||Abs(drop.x-g.p.x)<Abs(action.x-g.p.x)))return null;
        return nearest;
    }
    bool ReadScope(){
        if(g.L!=5||g.b!=null)return false;
        bool click=pressedId=="scopeHold"&&Input.GetMouseButtonDown(0);
        if(click)scopePointer=true;
        bool down=Input.GetKeyDown(KeyCode.E)||click;
        bool holding=Input.GetKey(KeyCode.E)||scopePointer&&Input.GetMouseButton(0);
        if(!Input.GetMouseButton(0))scopePointer=false;
        return UpdateScope(down,holding,Min(Time.unscaledDeltaTime,.08f));
    }
    bool UpdateScope(bool down,bool heldE,float dt){
        if(scopeSource==null){
            if(!down)return false;
            var gate=NearbyScope();
            if(gate==null)return false;
            var to=g.devices.Find(d=>d.a.id==gate.a.link);
            if(to==null||to==gate||to.key!="portal"||to.a.link!=gate.a.id||to.a.name!=gate.a.name)
                return false;
            scopeSource=gate;scopeDestination=to;
            scopeAge=0;returning=false;
            // Consume only this interaction. Leave simulation, attack/jump
            // queues and the fractional fixed step untouched during the pan.
            held.use=false;
            float distance=world.BeginScope(gate,to);
            scopeDuration=Clamp(.43f+distance*.016f,.54f,1.12f);
        }
        if(!returning&&!heldE){
            if(world.ScopePan<=.0001f){
                // A quick release beside a training scope is still a gate tap.
                // Once observation starts, release only restores the camera.
                if(g.IsPractice&&scopeAge<ScopeDelay&&g.PlanetPortal()==scopeSource)held.use=true;
                CancelScope();return true;
            }
            returning=true;
            scopeReturnTime=0;scopeReturnFrom=world.ScopePan;
            scopeReturnDuration=Max(.12f,scopeDuration*.68f*Sqrt(scopeReturnFrom));
        }
        if(returning){
            scopeReturnTime+=dt;
            world.ScopePan=SmoothStep(scopeReturnFrom,0,scopeReturnTime/scopeReturnDuration);
            if(scopeReturnTime>=scopeReturnDuration)CancelScope();
        }else{
            bool focusing=scopeAge<ScopeDelay+scopeDuration;
            scopeAge+=dt;
            world.ScopePan=SmoothStep(0,1,(scopeAge-ScopeDelay)/scopeDuration);
            if(focusing&&scopeAge>=ScopeDelay+scopeDuration)
                g.ObservedGate(scopeSource,scopeDestination);
        }
        world.scopeClock+=dt;
        return true;
    }
    void CancelScope(){
        if(scopeSource==null)return;
        scopeSource=scopeDestination=null;
        returning=false;scopeAge=0;
        scopePointer=false;
        world.EndScope();
    }
    void OnApplicationFocus(bool focused){
        if(!focused)CancelScope();
    }
    void OnApplicationPause(bool paused){if(paused)CancelScope();}

    Vector2 ScopeScreen(float x,float y){
        var v=world.Cam.WorldToViewportPoint(new Vector3(x,y,0));
        return new Vector2(640+(v.x-.5f)*layer.Width,360-(v.y-.5f)*layer.Height);
    }
    static int ScopeInk(Device gate){
        Color32 c=WorldView.ScopeColor(PortalScope.Index(gate));
        return (c.r<<16)|(c.g<<8)|c.b;
    }
    void ScopePrompt(Device gate){
        var at=ScopeScreen(gate.x,gate.y+1.43f);
        float x=Clamp(Round(at.x)+(PortalScope.X(gate)<gate.x?-248:67),10,1066);
        float y=Clamp(Round(at.y)-24,110-hudInset,545+hudInset);
        for(int tries=0;tries<3&&!layer.LabelSpaceFree(new Rect(x,y,196,42))&&y>160-hudInset;tries++)y-=36;
        bool lit=scopeSource!=null;
        Hit("scopeHold",x,y,198,44,KeyCode.None);
        Ui(lit?"key_focus":"key_idle",x,y,42,42);
        Text("E",x,y-3,42,42,21,lit?BrassInk:Paper,-1,true);
        FloatingLabel(g.IsPractice?Tr("长按观察 · 点按穿门","Hold to see · Tap to warp"):
            Tr("长按查看另一端","Hold to look"),x+49,y-4,156,42,g.IsPractice?15:19,ScopeInk(gate));
        if(lit)HudBar("gold",x+49,y+32,124,4,scopeAge/ScopeDelay);
    }
    void ScopeView(){
        var goal=scopeDestination;
        int ink=ScopeInk(goal);
        float inset=Round((layer.Height-720)/2);
        string title=returning?Tr("返回角色","Returning"):goal.a.name+
            (PortalScope.Left(goal)?Tr("  ·  左侧传送门","  ·  Left portal"):Tr("  ·  右侧传送门","  ·  Right portal"));
        FloatingLabel(title,380,30-inset,520,44,25,ink,-1);
        if(!returning)FloatingLabel(scopePointer?Tr("松开返回","Release to return"):
            Tr("松开 E 返回","Release E to return"),390,642+inset,500,50,23,Paper,-1);
        if(world.ScopePan>.82f){
            var at=ScopeScreen(goal.x,goal.y+2.04f);
            FloatingLabel(goal.a.name,at.x-55,at.y-20,110,32,20,ink,-1);
        }
    }
}

public sealed partial class WorldView {
    internal float ScopePan,scopeClock;
    Device scopeFrom,scopeTo;
    Vector2 scopeOrigin;
    internal float BeginScope(Device from,Device to){
        scopeOrigin=new Vector2(cx,cy);
        scopeFrom=from;scopeTo=to;ScopePan=0;
        return Vector2.Distance(scopeOrigin,new Vector2(to.x,to.y+.96f));
    }
    internal void EndScope(){
        ScopePan=0;scopeFrom=scopeTo=null;
        cx=scopeOrigin.x;cy=scopeOrigin.y;
        Cam.transform.position=new Vector3(cx,cy,-10);
    }
    bool UpdateScopeCamera(){
        if(scopeTo==null)return false;
        // Apply before normal follow's snap threshold and the visibility pass.
        // Use the normal edge limits. TP1's outer landing is less than
        // half a viewport from the start of the authored sky.
        float targetX=Clamp(scopeTo.x,g.left+hw-1.6f,g.right-hw+1.6f);
        cx=Lerp(scopeOrigin.x,targetX,ScopePan);
        cy=Lerp(scopeOrigin.y,scopeTo.y+.96f,ScopePan);
        Cam.orthographicSize=hh;
        Cam.transform.position=new Vector3(cx,cy,-10);
        return true;
    }
    internal static Color ScopeColor(int index)=>Doors[index];
    static readonly string[] ScopeGates={"scopeGate1","scopeGate2","scopeGate3","scopeGate4","scopeGate5","scopeGate6","scopeGate7"};
    static readonly string[] ScopeIdle={"scope1Ready","scope2Ready","scope3Ready","scope4Ready","scope5Ready","scope6Ready","scope7Ready"};
    static readonly string[] ScopeLit={"scope1Focus","scope2Focus","scope3Focus","scope4Focus","scope5Focus","scope6Focus","scope7Focus"};
    void DrawScope(Device d,Color color){
        if(g.LessonGate(d)&&!PortalScope.Left(d))return;
        float x=PortalScope.X(d),y=d.y;
        bool lit=d==scopeFrom||d==scopeTo&&ScopePan>.72f;
        const float pixel=.03f; // 28x36 -> 56x72 at the 1280x720 camera size
        Paint(glow,x,y,.94f,.15f,A(Ink,.95f));
        Halo(x,y+.60f,lit?1.8f:1.12f,A(color,lit?.8f:.4f));
        Strip((lit?ScopeLit:ScopeIdle)[PortalScope.Index(d)],x,y+17*pixel,28*pixel,36*pixel,t+scopeClock);
        if(d!=scopeTo||ScopePan<.80f)return;
        float lockOn=SmoothStep(0,1,(ScopePan-.80f)/.20f);
        float size=1.15f-.22f*lockOn+.023f*Sin(4*scopeClock);
        var mark=Art.Get("scopeMark");
        for(int i=0;i<4;i++){
            float sx=(i==0||i==3)?-1:1,sy=i<2?1:-1;
            Paint(mark,d.x+sx*size,d.y+.85f+sy*(size+.04f),2.25f,2.25f,
                A(color,lockOn),false,-90*i);
        }
    }
}
}
