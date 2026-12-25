using UnityEngine;

namespace Meow05
{
    public sealed partial class StarFinale
    {
        // Every beam is evaluated from the same clock and dimensions for warning,
        // live sprite and hit test. No separate damage coroutine survives a warp.
        void Beam(bool draw,float age,float warn,float live,float x,float y,float w,float h)
        {
            if(age<0||age>=warn+live)return;
            bool firing=age>=warn;
            bool vertical=h>w;
            if(!draw){
                if(!firing||transit>0)return;
                if(Phase==Step.Shield||Phase==Step.Choose||Phase==Step.Operate){
                    var rect=new Bounds(new Vector3(Centre+x,y,0),new Vector3(w,h,2));
                    if(rect.Intersects(player.bounds))hp.TryTakeDamage(rect.center);
                }else Damage(x,y,w,h);
                return;
            }
            float q=firing?1:age/warn;
            var tint=firing?Rose:Color.Lerp(Honey,Rose,q);
            Bar(x,y,w,h,new Color(1,.14f,.36f,firing?.7f:.09f+q*.12f),2);
            float line=firing?.105f:.025f;
            if(vertical){
                Bar(x,y,line,h,firing?White:tint);
                Bar(x,y-h/2+.055f,w,.11f,tint);
                Bar(x,y+h/2-.055f,w,.11f,tint);
                if(firing)Draw("pulse",x,y+h*(.5f-(age-warn)/live),1.35f,1.7f,6,White,.7f);
                else Bar(x,y+h*(.5f-q),w,.07f,tint);
            }else{
                Bar(x,y,w,line,firing?White:tint);
                Bar(x-w/2+.06f,y,.12f,h,tint);
                Bar(x+w/2-.06f,y,.12f,h,tint);
                if(!firing)Bar(x+w*(q-.5f),y,.09f,h,tint);
            }
        }
        void Curtain(bool draw,float age,bool stagger,float spacing=3)
        {
            if(age<0||age>=1.32f)return;
            for(int i=-4;i<=4;i++){
                float x=(i+(stagger?.5f:0))*spacing;
                if(Mathf.Abs(x)>8.98f)continue;
                Beam(draw,age,1,.32f,x,4.65f,1.04f,9.3f);
            }
        }
        void Sweep(bool draw,float age,bool reverse)
        {
            // Rows ignite in sequence, allowing a stationary jump or a dodge roll.
            for(int i=0;i<9;i++)
                Beam(draw,age-i*.075f,.88f,.26f,(reverse?1:-1)*(8-i*2),.32f,2,.64f);
        }
        void Patterns(bool draw)
        {
            if(Phase==Step.Shield){
                float beat=t%6.4f;
                Curtain(draw,beat-.25f,false);
                Sweep(draw,beat-1.76f,Locks%2==1);
                Curtain(draw,beat-3.64f,true,Locks>=2?2.6f:3);
                if(Locks>=1)Beam(draw,beat-4.92f,.91f,.27f,0,.34f,18,.68f);
                if(Locks>=2)Beam(draw,beat-1.76f,.88f,.26f,0,4.45f,18,.6f);
                if(Locks>=3)Beam(draw,beat-4.92f,.91f,.27f,0,6.55f,18,.6f);
            }else if(Phase==Step.Choose){
                // The target always has a safe landing zone. The crossing lanes don't.
                float side=Gates[Locks].x<0?-1:1;
                Beam(draw,t-.12f,1.04f,.32f,side*4.7f,4.65f,.72f,9.3f);
                if(Locks>=1)Beam(draw,t-1.47f,.98f,.3f,0,.3f,18,.6f);
                if(Locks>=2)Beam(draw,t-2.4f,.96f,.3f,side*3.6f,4.65f,.86f,9.3f);
                if(Locks==3)Beam(draw,t-3.65f,.96f,.28f,0,4.46f,18,.6f);
            }else if(Phase==Step.Operate&&Room>=3){
                float beat=t%4.8f;
                Curtain(draw,beat-.6f,Room==4);
                if(Room==4)Sweep(draw,beat-2.15f,true);
                Beam(draw,beat-3.14f,.98f,.3f,0,2.41f,18,.66f);
            }else if(Phase==Step.Line){
                Beam(draw,t,.85f,.35f,0,.325f,16,.65f);
                Beam(draw,t-.91f,.86f,.32f,0,2.34f,16,2.85f);
                if(fast)Beam(draw,t-.91f,.86f,.32f,0,5.32f,16,3.1f);
            }else if(Phase==Step.Stars){
                Curtain(draw,t-1.13f,fast,fast?2.4f:3);
            }else if(Phase==Step.Rush){
                // Traverse the whole hall, then send a delayed ground wave back.
                Beam(draw,t-1.17f,.82f,.28f,0,.32f,16,.64f);
                if(fast)Beam(draw,t,.95f,.3f,0,3.42f,16,.65f);
            }
        }
    }
}
