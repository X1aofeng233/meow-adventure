using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws
{
    public sealed partial class WorldView
    {
        // The first active frame varies by weapon. Keep the simulation's
        // wind-up intact and rescale only the lead-in to the sheet event.
        static float FoeEvent(string actor,bool firing)
        {
            if(firing)return actor=="E02"||actor=="E03"||actor=="E12"?.70f:.81f;
            return actor=="E11"||actor=="E15"?.325f:.45f;
        }

        // Status sheets have a fixed 64px canvas. Scaling each ink box to
        // the same width would cancel the expanding rings and dissolves.
        void FoeOverlay(string key,float x,float y,float size,float clock,int face=1,float angle=0)
        {
            var s=Art.Get(key,clock);
            if(!s)return;
            float scale=size/Art.Reference(s).width;
            Paint(s,x,y,scale,scale,Color.white,face<0,angle);
        }

        void Enemy(Foe f)
        {
            if(!Seen(f.x,f.y,3))return;
            float x=f.x,y=f.y,h=f.Elite?1.06f:.81f;
            float defeat=t-f.defeatedAt,hurt=t-f.hurtAt,block=t-f.blockedAt;
            if(f.Dead&&defeat>=.72f)return;
            string actor=f.ArtKey(g.L);
            if(f.Dead){
                ArtAt(actor+"retreat",x,y,h,0,defeat,f.face,Color.white,true);
                if(effects&&hurt<.18f)FoeOverlay("foe/hit",x,y+h*.55f,1,hurt);
                if(effects&&defeat>=.27f)FoeOverlay("foe/scatter",x,y+h*.62f,h*1.8f,defeat-.27f);
                return;
            }

            int type=f.AttackType(g.L);
            bool shield=type==3,attack=f.wind>0||f.charge>0;
            float reach=shield?4:type==2?2.2f:1.6f;
            float released=t-f.releasedAt,loop=t+f.data.x*.093f;
            bool recovering=f.rest>0&&f.releasedAt>=0&&!f.moving&&f.lure<=0;
            float clock=loop;
            string k=actor;
            if(attack||recovering){
                k+=f.shooting&&type==2?"ranged":"attack";
                float impact=shield?.90f:FoeEvent(actor,f.shooting);
                if(f.wind>0){
                    bool locked=f.wind<=f.LockTime;
                    if(f.shooting){
                        // The first 450 ms track the player. Only stretch
                        // the locked pose for shots with a later release.
                        float tracking=f.WindTime-f.LockTime;
                        clock=locked?impact-(impact-tracking)*f.wind/f.LockTime:f.WindTime-f.wind;
                        float a=f.aim,dx=Cos(a),dy=Sin(a),length=9;
                        if(g.L==5&&g.room>0){
                            // Stop at the same solid boundaries as the launched shot.
                            for(float d=.10f;d<9;d+=.10f){
                                float rayY=y+.4f+dy*d;
                                if(rayY>g.top||!Motor.Clear(g.tiles,x+dx*d,rayY,.07f,.08f)){
                                    length=d;break;
                                }
                            }
                        }
                        Line(x,y+.4f,x+length*dx,y+.4f+length*dy,.036f,locked?Fire:Gold,!locked);
                    }else{
                        clock=Clamp01(1-f.wind/f.WindTime)*impact;
                        Zone(x+reach*.5f*f.face,y,reach,shield?.68f:.7f,false,shield?locked:f.wind<=.18f);
                    }
                }else if(f.charge>0){
                    clock=1.30f-f.charge+.001f;
                    if(effects)ArtAt("fx/dash",x-f.face*.65f,y+.08f,.52f,1.84f,released,f.face,C(0xFF9970));
                }else{
                    float tail=shield?1.30f+(1.8f-f.rest):impact+released;
                    clock=Min(Art.Duration(k)-.001f,tail+.001f);
                }
            }else if(f.moving)k+="walk";
            // Always show an active strike even if a claw also landed this tick.
            if(hurt<.30f&&!attack&&released>.12f){
                k=actor+"hurt";clock=hurt;
            }
            Paint(glow,x,y,.95f,.14f,A(Ink,.78f));
            if(effects&&f.moving)FoeOverlay("foe/step",x-.36f*f.face,y+.14f,.83f,loop,f.face);
            ArtAt(k,x,y,h,0,clock,f.face,f.flash>0?C(0xFF8E7A):f.lure>0?C(0xFFF79E):Color.white,true);
            if(effects&&hurt<.18f)FoeOverlay("foe/hit",x,y+h*.55f,1,hurt);
            if(effects&&block<.24f){
                Halo(x+.36f*f.face,y+.43f,.84f,Ice);
                FoeOverlay("foe/block",x+.36f*f.face,y+.43f,1.36f,block);
            }
            if(effects&&recovering&&!shield){
                if(!f.shooting){
                    string slash=f.Elite?"fx/j3":type==2?"fx/j2":"fx/j1";
                    if(released<Art.Duration(slash))
                        ArtAt(slash,x+reach*.58f*f.face,y+.06f,.62f,reach*.7f,released,f.face,C(0xFF996B),true);
                }else if(released<.39f){
                    string pulse=actor=="E17"||actor=="E20"?"foe/wave":actor=="E23"||actor=="E25"?"foe/ring":null;
                    if(pulse!=null)FoeOverlay(pulse,x+Cos(f.aim)*.66f,y+.4f+Sin(f.aim)*.66f,1.1f,released,1,f.aim*Rad2Deg);
                }
            }

            float w=f.Elite?1.12f:.8f,bar=y+h+.14f;
            RectAt(x,bar,w+.065f,.128f,Ink);
            float fill=w*Clamp01(f.hp/f.max);
            RectAt(x-(w-fill)*.5f,bar,fill,.075f,f.Shield?Ice:f.Elite?Gold:Fire);
            if(f.Elite)FoeOverlay("foe/elite",x-w*.5f-.15f,bar,.53f,loop);
            if(shield)FoeOverlay(f.Shield?"foe/block":"foe/open",x-w*.5f-.15f,bar,.56f,loop);
            if(!f.Elite)foreach(var d in g.devices){
                if(d.key!="barrel"||d.used||!d.Covers(x,y))continue;
                FoeOverlay("foe/bucket",x+w*.5f+.17f,bar,.52f,loop);
                break;
            }
            if(f.wind>0)FoeOverlay("foe/lock",x,bar+.37f,.66f,(1-f.wind/f.WindTime)*.449f);
            else if(f.stun>0)FoeOverlay("foe/stun",x,bar+.29f,.85f,loop);
            else if(f.lure>0)FoeOverlay("foe/lure",x,bar+.3f,.74f,loop);
            else if(t-f.alertedAt<.3f)FoeOverlay("foe/spot",x,bar+.33f,.8f,t-f.alertedAt);
            else if(!attack){
                if(f.data.tutorial)Tag(x,bar+.27f,f.data.x<20?"J  练习":"K  推落",Cream);
                else if(f.Elite)Tag(x,bar+.27f,"精英",Gold);
                else if(shield)Tag(x,bar+.27f,f.Shield?"盾":"破绽",f.Shield?Ice:Mint);
            }
        }

        void DrawShots()
        {
            foreach(var shot in g.shots){
                if(!Seen(shot.x,shot.y))continue;
                var s=Art.Get(shot.art,shot.age);
                if(!s)continue;
                Halo(shot.x,shot.y,.92f,Fire);
                var b=Art.Bounds(s);
                int face=shot.dx<0?-1:1;
                float scale=.27f/b.height,angle=Atan2(shot.dy*face,shot.dx*face);
                float dx=b.center.x*scale*face,dy=b.center.y*scale;
                Paint(s,shot.x-dx*Cos(angle)+dy*Sin(angle),shot.y-dx*Sin(angle)-dy*Cos(angle),
                    scale,scale,Color.white,face<0,angle*Rad2Deg);
            }
        }
    }
}
