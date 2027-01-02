using System.Collections.Generic;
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
            if(effects){
                if(key=="foe/stun"){LightAt(GlowKey.KStun,x,y+.03f,1,angle:5*Sin(clock*10));return;}
                if(key=="foe/lure")LightAt(GlowKey.KLure,x,y,.93f);
                if(key=="foe/bucket"||key=="foe/elite"||key=="foe/lock"||key=="foe/open"||key=="foe/block")
                    Halo(x,y,.55f,A(key=="foe/bucket"?Rose:key=="foe/block"?Ice:key=="foe/lock"?Fire:Gold,.38f));
            }
            var s=Art.Get(key,clock);
            if(!s)return;
            float scale=size/Art.Reference(s).width;
            Paint(s,x,y,scale,scale,Color.white,face<0,angle);
        }

        // Fixed 27 x 35 Aseprite canvas. The dot ends two pixels above the bottom.
        // Art.Get loops, so reject expired clocks before requesting a frame.
        readonly List<(Vector2 center, Sprite frame, float light)> discoveries =
            new List<(Vector2, Sprite, float)>(8);
        float AlertPixel => Min(2*hh/720f,2*hw/1280f);
        void Discovery(float x,float bottom,float age)
        {
            const string key="foe/spot";
            if(age<0 || age>=Art.Duration(key))return;
            var sprite=Art.Get(key,age);
            if(!sprite)return;
            float unit=AlertPixel;
            float y=bottom+15.5f*unit;
            // Keep simultaneous discoveries distinct even when two actors converge.
            foreach(var other in discoveries)
                if(Abs(x-other.center.x)<26*unit && Abs(y-other.center.y)<34*unit)
                    y=other.center.y+35*unit;
            float fade=1-SmoothStep(0,1,(age-.63f)/.30f);
            float peak=1-SmoothStep(0,1,(age-.095f)/.20f);
            discoveries.Add((new Vector2(x,y),sprite,(.29f+.17f*peak)*fade));
        }
        void DrawDiscoveries()
        {
            // Draw once above attacks and particles, below the HUD. Pixel-snap the canvas
            // origin rather than jumping between each frame's changing visible bounds.
            if(discoveries.Count==0)return;
            float unit=AlertPixel, screenPixel=2*hh/Max(1,Cam.pixelHeight);
            foreach(var icon in discoveries){
                float dx=cx-hw+13.5f*unit,dy=cy-hh+17.5f*unit;
                float x=dx+Round((icon.center.x-dx)/screenPixel)*screenPixel;
                float y=dy+Round((icon.center.y-dy)/screenPixel)*screenPixel;
                if(effects)Paint(glow,x,y,30*unit,37*unit,C(0xFF2830,icon.light));
                LightAt(GlowKey.KSpot,x,y,icon.light*2);
                float scale=27*unit/Art.Reference(icon.frame).width;
                Paint(icon.frame,x,y,scale,scale,Color.white);
            }
        }

        // Keep the sight on the target sampled at lock, even if the player
        // jumps away. No presentation data enters the simulation or save.
        void MobAim(Foe f,int type,float q,bool locked)
        {
            float x=f.x,y=f.y+.4f;
            var target=locked?new Vector2(f.lockX,f.lockY):new Vector2(p.x,p.y+.3f);
            // Same velocity, lifetime decrements and solid tile checks
            // as Game.Enemies. A removed projectile never deals contact damage.
            float speed=type==2?6.5f:6f;
            float dx=(float)System.Math.Cos(f.aim)*speed*Motor.Dt;
            float dy=(float)System.Math.Sin(f.aim)*speed*Motor.Dt;
            float ex=x,ey=y;
            for(float life=9f/speed-Motor.Dt;life>0;life-=Motor.Dt){
                float nx=ex+dx,ny=ey+dy;
                if(g.ShotBlocked(nx,ny))break;
                ex=nx;ey=ny;
            }
            float length=Sqrt((ex-x)*(ex-x)+(ey-y)*(ey-y));
            if(length<=0)return;
            float along=((target.x-x)*(ex-x)+(target.y-y)*(ey-y))/length;
            WarnRay(x,y,ex,ey,q,locked,Clamp(along,0,length));
        }

        float ChargeLimit(Foe f)
        {
            // The shield checks distance BEFORE each Walk, even on the tick
            // blocked by a wall. Twenty checks therefore have nineteen gaps.
            float end=f.x;
            for(float left=.4f-Motor.Dt;left>.0001f;left-=Motor.Dt){
                float next=end+f.face*.20f;
                if(!Motor.Clear(g.tiles,next,f.y,.29f,.72f)||Motor.Ground(g.tiles,next,f.y,.03f)==null)break;
                if(g.ShopBlocks(end,f.y,next))return end;
                end=next;
            }
            return end;
        }

        void MobWarning(Foe f,int type,float released)
        {
            bool launch=f.releasedAt>=0&&released==0;
            float q=Clamp01(1-f.wind/f.WindTime);
            if(f.shooting){
                if(f.wind>0)MobAim(f,type,q,f.wind<=f.LockTime);
                return;
            }
            if(type==3){
                if(f.wind>0||launch){
                    float end=ChargeLimit(f);
                    WarnBox("dash",(f.x+end)*.5f,f.y-.68f,Abs(end-f.x)+1.6f,1.36f,
                        q,f.wind<=f.LockTime,false,f.face,true);
                }else if(f.charge>0||f.rest==1.8f&&released>0&&released<.43f){
                    // On a blocked step the shield did not move. The last
                    // damaging step also sets the 1.8s recovery timer.
                    float before=f.moving?f.x-.20f*f.face:f.x;
                    WarnBox("dash",before,f.y-.68f,1.6f,1.36f,1,true,true,f.face,true);
                }
            }else if(f.wind>0||launch){
                float reach=type==2?2.2f:1.6f;
                WarnBox("melee",f.x+f.face*(reach-.18f)*.5f,f.y-.7f,reach+.18f,1.4f,
                    q,f.wind<=f.LockTime,launch,f.face,true);
            }
        }

        // Light converges at the casting paw or shield rim. The warning area
        // and lock remain visible independently of this optional detail.
        void MobFocus(Foe f,float height)
        {
            float q=Clamp01(1-f.wind/f.WindTime);
            float angle=f.shooting?f.aim:f.face<0?PI:0;
            bool shield=f.data.type==3;
            float swing=SmoothStep(0,1,(q-.667f)/.072f);
            float x=f.x+(f.shooting?.44f*Cos(angle):f.face*height*(shield?.55f:.07f+.44f*swing));
            float y=f.y+(f.shooting?.4f+.44f*Sin(angle):height*(shield?.33f+.04f*q:
                .31f+.29f*SmoothStep(0,1,q/.49f)+.23f*swing));
            float lockTime=f.LockTime;
            float snap=f.wind>lockTime?0:Clamp01(1-Abs(lockTime-f.wind-.048f)/.076f);
            float size=height*.45f,heat=.18f+.34f*SmoothStep(0,1,q)+.38f*SmoothStep(0,1,(q-.6f)/.4f);
            for(int i=0;i<(f.Elite?6:4);i++){
                float seed=Repeat(.618f*(i+1),1),v=(q-.35f*seed)/(.56f+.19f*(1-seed));
                if(v<=0||v>=1)continue;
                float a=angle+(i%2==0?1:-1)*(.38f+seed*1.63f+.85f*(1-v));
                float r=size*((1.04f+.46f*seed)*SmoothStep(1,0,v)+.07f);
                float bx=x+Cos(a)*r,by=y+Sin(a)*r;
                Line(bx,by,bx+Cos(a)*.065f,by+Sin(a)*.065f,.032f,C(0xFFDA8B,.9f*Sin(PI*v)));
            }
            Halo(x,y,size*1.8f,C(0xFF7B32,.11f+.34f*heat+.2f*snap));
            float flare=size*(.67f+.4f*heat+.23f*snap);
            WarnStamp(3,x,y,flare,flare*.83f,SmoothStep(0,1,q),.47f+.53f*Clamp01(q*6));
            if(snap>.1f)WarnStamp(4,x,y,size*1.19f,size*.38f,1,.74f*snap,angle*Rad2Deg);
        }

        void Enemy(Foe f)
        {
            if(f.Dead&&f.lostToPit)return;
            if(!f.Dead&&Seen(f.x,f.y,10))MobWarning(f,f.AttackType(g.L),t-f.releasedAt);
            if(!Seen(f.x,f.y,3))return;
            float x=f.x,y=f.y,h=f.Elite?1.06f:.81f;
            float defeat=t-f.defeatedAt,hurt=t-f.hurtAt;
            if(f.Dead&&defeat>=.72f)return;
            string actor=f.ArtKey(g.L);
            if(f.Dead){
                float scatter=BellCurve((defeat-.27f)/.45f,.36f);
                if(defeat>=.27f)LightAt(GlowKey.KEnemyretreat,x,y+.41f,scatter,f.face,layer:0,drift:defeat);
                ArtAt(actor+"retreat",x,y,h,0,defeat,f.face,Color.white,true);
                if(defeat>=.27f)LightAt(GlowKey.KEnemyretreat,x,y+.41f,scatter,f.face,layer:1,drift:defeat);
                return;
            }

            int type=f.AttackType(g.L);
            bool shield=type==3,attack=f.wind>0||f.charge>0;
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
                    }else{
                        clock=Clamp01(1-f.wind/f.WindTime)*impact;
                    }
                }else if(f.charge>0){
                    clock=1.30f-f.charge+.001f;
                }else{
                    float tail=shield?1.30f+(1.8f-f.rest):impact+released;
                    clock=Min(Art.Duration(k)-.001f,tail+.001f);
                }
            }else if(f.moving)k+="walk";
            // Always show an active strike even if a claw also landed this tick.
            bool direct=f.hurtAt==f.lastContact;
            float shift=0,shove=t-f.pushedAt;
            if(hurt<.30f&&!attack&&released>.12f&&(!f.moving||hurt<.12f)){
                k=actor+"hurt";
                // A quick graze and the following heavy hit share one exposure.
                clock=direct?Min(.295f,t-f.firstHurt):hurt;
                if(direct&&hurt<.18f){
                    float strength=hurt<.04f?-.5f:hurt<.1f?1:Clamp01((.18f-hurt)/.08f);
                    shift=f.hitSide*AlertPixel*Round(strength*(f.Elite?1:f.bodyYield));
                }
            }else if(shove<.2f&&!attack&&Abs(f.x-f.pushOrigin)>.01f&&f.vy==0){
                shift=Sign(f.x-f.pushOrigin)*AlertPixel*Round((f.Elite?1:3)*Clamp01(1-shove/.2f));
                if(f.stun>0){k=actor+"hurt";clock=.12f+shove*.6f;}
            }
            Paint(glow,x,y,.95f,.14f,A(Ink,.78f));
            if(shove<.22f)Skid(f);
            else if(effects&&f.moving&&f.charge<=0)LightAt(GlowKey.KEnemystep,x,y+.41f,.74f+.24f*Cos(loop*18),f.face);
            if(effects)MobAction(f,released,0);
            ArtAt(k,x+shift,y,h,0,clock,f.face,f.flash>0&&!direct&&!attack?C(0xFFAC89):f.lure>0?C(0xFFF79E):Color.white,true);
            MobAction(f,released,1);
            if(effects&&hurt>=0&&hurt<.18f&&!f.Shield)
                LightAt(GlowKey.KEnemyhurt,x,y+.41f,BellCurve(hurt/.18f,.29f),f.face);
            if(effects&&f.Shield&&(f.flash>0||shove<.145f))
                LightAt(GlowKey.KEnemyblock,x,y+.41f,f.flash>0?1:1-shove/.145f,f.face);
            if(effects&&f.wind>0)MobFocus(f,h);

            float w=f.Elite?1.12f:.8f,bar=y+h+.14f;
            RectAt(x,bar,w+.065f,.128f,Ink);
            float fill=w*Clamp01(f.hp/f.max);
            RectAt(x-(w-fill)*.5f,bar,fill,.075f,f.Shield?Ice:f.Elite?Gold:Fire);
            if(f.Elite)FoeOverlay("foe/elite",x-w*.5f-.15f,bar,.53f,loop);
            if(shield){
                float down=f.rest>0?1.8f-f.rest:shove;
                float ease=f.Shield?0:1-InverseLerp(0,.12f,down);
                FoeOverlay(f.Shield?"foe/block":"foe/open",x-w*.5f-.15f,bar+.14f*ease,.56f,loop,1,16*ease*f.face);
            }
            if(!f.Elite)foreach(var d in g.devices){
                if(d.key!="barrel"||d.used||!d.Covers(x,y))continue;
                FoeOverlay("foe/bucket",x+w*.5f+.17f,bar,.52f,loop);
                break;
            }
            float age=t-f.alertedAt;
            bool spotted=f.aware && age>=0 && age<Art.Duration("foe/spot");
            if(spotted){
                // Leave the attack lane free for attacks that start during the pop.
                bool busy=attack || recovering || f.stun>0 || f.lure>0;
                // For a closing melee foe raise the icon gradually before the claw
                // can wind up (at 1.28 units), instead of jumping on the attack tick.
                float lane=busy || type!=0 ? 1 : f.rest+age>=Art.Duration("foe/spot") ? 0 :
                    1-SmoothStep(0,1,(Abs(p.x-x)-1.28f)/.9f);
                Discovery(x,bar+Lerp(.15f,.71f,lane),age);
            }
            if(f.wind>0)FoeOverlay("foe/lock",x,bar+.37f,.66f,(1-f.wind/f.WindTime)*.449f);
            else if(f.stun>0)FoeOverlay("foe/stun",x,bar+.29f,.85f,loop);
            else if(f.lure>0)FoeOverlay("foe/lure",x,bar+.3f,.74f,loop);
            else if(!attack&&!spotted){
                if(f.data.tutorial&&!g.HasLesson)Tag(x,bar+.27f,f.data.x<20?"J  练习":"K  推落",Cream);
                else if(f.Elite)Tag(x,bar+.27f,"精英",Gold);
                else if(shield)Tag(x,bar+.27f,f.Shield?"盾":"破绽",f.Shield?Ice:Mint);
            }
        }

        // Cels are local to the current pose, never to a recorded room. Sample
        // timers after the motor step and snap away accumulated float error.
        static float MobClock(float seconds)=>Round(seconds/Motor.Dt)/50f;
        void MobAction(Foe f,float released,int layer)
        {
            int k=(g.L-1)*5+f.data.type,face=f.face;
            if(f.wind>0){
                if(!effects)return; // MobWarning still draws the threat.
                float cx=f.x,cy=f.y+.4f;
                if(f.shooting){
                    float arm=f.Elite?.42f:.32f;
                    cx+=arm*(Cos(f.aim)-face);
                    cy+=.30f*Sin(f.aim);
                }
                Vfx((f.shooting?125:100)+k,MobClock(f.WindTime-f.wind),cx,cy,face,layer:layer);
                return;
            }
            if(f.releasedAt<0||released<0)return;
            released=MobClock(released);
            if(f.data.type==3){
                // Reaching a ledge or wall starts the brake immediately. A
                // full charge lasts 20 steps, not necessarily every charge.
                bool rush=f.charge>0;
                if(!rush&&(f.rest<=1.48f||released>.74f))return;
                float age=MobClock(rush?.40f-f.charge:1.8f-f.rest);
                if(!rush&&age>=.32f)return;
                Vfx((rush?150:275)+k,age,f.x-.96f*face,f.y+.40f,face,layer:layer);
            }else if(f.shooting){
                if(!effects||layer!=0||released>=.20f)return;
                float angle=Atan2(face*Sin(f.aim),face*Cos(f.aim))*Rad2Deg;
                Vfx(250+k,released,f.x+.35f*Cos(f.aim),f.y+.4f+.35f*Sin(f.aim),face,angle:angle,layer:0);
            }else if(released<.48f){
                Vfx(150+k,released,f.x+.80f*face,f.y+.45f,face,layer:layer);
            }
        }

        void ShotDebris()
        {
            if(!effects)return;
            foreach(var cue in g.cues){
                if(cue.room!=g.room||(cue.id!="mob/wall"&&cue.id!="mob/fade"&&cue.id!="mob/contact"))continue;
                float age=MobClock(g.visualTime-cue.at);
                if(age<0||age>=.32f||!Seen(cue.x,cue.y,2))continue;
                int k=Abs(cue.dir)-1,face=cue.dir<0?-1:1;
                // The final step removed the body. Keep the loose wake at the
                // preceding live centre, with the same signed angle as flight.
                float step=(k%5==2||k==24?6.5f:6f)*Motor.Dt;
                float x=cue.x-step*face*Cos(cue.size),y=cue.y-step*face*Sin(cue.size);
                Vfx(200+k,age,x,y,face,angle:cue.size*Rad2Deg,layer:0);
                if(cue.id=="mob/contact")continue; // the shared hurt cue provides the impact
                if(cue.id=="mob/fade"){
                    Vfx(225+k,age,x,y,face,angle:cue.size*Rad2Deg,layer:1);
                    continue;
                }
                // Resolve the local debris normal against the same solid tile
                // bounds as Clear. A diagonal ceiling impact sheds chips down.
                float angle=0,hitX=cue.x,hitY=cue.y;
                foreach(var tile in g.tiles){
                    if(tile.one||cue.x+.07f<=tile.x+.001f||cue.x-.07f>=tile.x2-.001f||
                       cue.y>=tile.y-.001f||cue.y+.08f<=tile.y-tile.h+.001f)continue;
                    if(y+.08f<=tile.y-tile.h+.001f){angle=90;face=1;hitY=tile.y-tile.h;}
                    else if(y>=tile.y-.001f){angle=-90;face=1;hitY=tile.y;}
                    else hitX=face==1?tile.x:tile.x2;
                    break;
                }
                Vfx(200+k,age,hitX,hitY,face,angle:angle,layer:1);
            }
        }

        void DrawShots()
        {
            ShotDebris();
            foreach(var shot in g.shots){
                if(!Seen(shot.x,shot.y))continue;
                int face=shot.dx<0?-1:1;
                float angle=Atan2(shot.dy*face,shot.dx*face);
                int weapon=Game.MobWeapon(shot.art);
                // On reduced effects the actual projectile stays visible.
                // Original art is a fallback only if this cel is unavailable.
                if(weapon>0&&Vfx(174+weapon,MobClock(shot.age),shot.x,shot.y,face,
                    angle:angle*Rad2Deg,layer:effects?-1:1))continue;
                var s=Art.Get(shot.art,shot.age);
                if(!s)continue;
                Halo(shot.x,shot.y,.92f,Fire);
                var b=Art.Bounds(s);
                float scale=.27f/b.height;
                float dx=b.center.x*scale*face,dy=b.center.y*scale;
                Paint(s,shot.x-dx*Cos(angle)+dy*Sin(angle),shot.y-dx*Sin(angle)-dy*Cos(angle),
                    scale,scale,Color.white,face<0,angle*Rad2Deg);
            }
        }
    }
}
