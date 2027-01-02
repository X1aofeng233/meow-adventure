using static System.Math;

namespace Paws {
// Short-lived challenge state belongs to a single Game or a specific Foe.
// No damage, timing, equipment, spawn or random-number decisions read it.
public sealed partial class Game {
    enum LandingAttempt { None, Folded, Landed, Palm }
    LandingAttempt landingAttempt;
    int landingTicks, poweredSkills;
    Tile launchedFrom;
    Node launchVine;
    bool poweredFlight, wingMovement, touchedYarn;

    void ResetActionAwards(){
        ActionAwardTransit();
        touchedYarn=false;
        // A continuous transformation may cross an arena gate. A checkpoint
        // creates a new Game and never carries any previously banked moves.
        if(r.power<=0)poweredSkills=0;
    }
    void ActionAwardTransit(){
        launchVine=null;
        launchedFrom=null;
        poweredFlight=wingMovement=false;
        landingAttempt=LandingAttempt.None;
    }
    void ActionAwardHurt(){ActionAwardTransit();}
    void ActionAwardBucket(Foe f){
        if(AwardPlay&&b==null&&L==5&&f.Elite&&f.data.official&&!f.Dead){
            f.bucketChain=1;
            Reveal(12);
        }
    }
    void AwardTransform(){
        if(!AwardPlay)return;
        poweredSkills=0;
        Unlock(14);
        if(r.unlocked>=3)Reveal(15);
    }
    internal int PowerSkillCount{
        get{
            if(r.power<=0||!AwardPlay)return 0;
            int bits=poweredSkills,count=0;
            while(bits!=0){bits&=bits-1;count++;}
            return Min(count,3);
        }
    }
    void AwardSkill(int id){
        if(!AwardPlay||r.power<=0)return;
        int bit=1<<(id-1);
        if((poweredSkills&bit)!=0)return;
        poweredSkills|=bit;
        int count=PowerSkillCount;
        ReportBest(15,count);
        if(count==3)Unlock(15);
    }
    void AwardActionStart(){
        if(!AwardPlay)return;
        // Count the start of the palm, allowing its real contact to land later.
        landingAttempt=act=="slam"&&landingAttempt==LandingAttempt.Landed?
            LandingAttempt.Palm:LandingAttempt.None;
    }
    void AwardFlightStart(){
        if(!AwardPlay)return;
        landingAttempt=LandingAttempt.None;
        poweredFlight=r.power>0&&launchedFrom!=null;
        wingMovement=false;
        if(b==null)Reveal(13);
    }
    void AwardFlightStep(Keys k){
        if(!AwardPlay)return;
        if(landingAttempt==LandingAttempt.Landed&&++landingTicks>75)
            landingAttempt=LandingAttempt.None;
        // The timer ticks down before the input is applied. At expiry there
        // are no wings left to close, even when the player is holding 3.
        if(b==null&&glide>Motor.Dt+.0001f&&k.skill==3&&p.floor==null)
            landingAttempt=LandingAttempt.Folded;
    }
    void AwardMotion(Tile previousFloor,Node previousVine,float oldX,float oldY){
        if(!AwardPlay)return;
        if(p.Jumped){
            if(previousFloor!=null)launchedFrom=previousFloor;
            if(previousVine!=null&&b==null&&L==2)launchVine=previousVine;
            landingAttempt=LandingAttempt.None;
        }
        if(p.vine!=null){
            if(b==null&&L==2&&previousVine!=p.vine){
                Reveal(8);
                if(launchVine!=null&&launchVine!=p.vine)Unlock(8);
            }
            ActionAwardTransit();
            return;
        }
        if(poweredFlight&&glide>0&&(Abs(p.x-oldX)>.001f||Abs(p.y-oldY)>.001f))
            wingMovement=true;
        if(!p.Landed)return;
        if(poweredFlight&&wingMovement&&launchedFrom!=null&&p.floor!=launchedFrom)
            AwardSkill(3);
        launchedFrom=null;
        launchVine=null;
        poweredFlight=wingMovement=false;
        if(landingAttempt==LandingAttempt.Folded){
            landingAttempt=LandingAttempt.Landed;
            landingTicks=0;
        }
    }
    void AwardCombatDamage(){
        if(!powered||r.power<=0)return;
        if(act=="dash")AwardSkill(1);
        else if(act=="slam")AwardSkill(2);
        else if(act=="hiss")AwardSkill(4);
    }
    void AwardFoeDamage(Foe f,bool claw){
        if(!AwardPlay||b!=null||!f.data.official||f.data.tutorial)return;
        AwardCombatDamage();
        if(claw&&f.naturalOpening&&f.rest>0&&f.stun<=0&&f.rushHurts==hurts)
            Unlock(10);
        if(act=="slam"&&landingAttempt==LandingAttempt.Palm){
            Unlock(13);
            landingAttempt=LandingAttempt.None;
        }
        if(L==5&&f.bucketChain==1&&act=="hiss")f.bucketChain=2;
    }
    void AwardFoeDefeat(Foe f,string source){
        if(!AwardPlay||b!=null||!f.data.official||f.data.tutorial)return;
        // A box starts moving only on the grounded K contact. An ordinary
        // pit defeat also needs the kick to have carried it over this edge.
        if(!f.Elite&&(source=="box"||source=="pit"&&f.kickFall))Unlock(11);
        if(L==5&&f.Elite&&source=="claw"&&f.bucketChain==2)Unlock(12);
    }
    void AwardYarn(float reach){
        if(touchedYarn||L!=1||b!=null||won)return;
        // In the joined opening, SetupMarket restores the same static pink
        // ball at the stall. Moving lesson props and practice cats never match.
        foreach(var d in devices){
            if(d.key!="yarn"||d.used||d.a.id!="market-v2-n192"&&d.a.id!="market-yarn")continue;
            float dx=(d.x-p.x)*dir;
            float centerY=d.y+.38f+.072f*(float)Sin(3.6f*sceneTime+d.x);
            if(dx<=0||dx>reach||Abs(centerY-(p.y+.34f))>1.05f||!Sight(p.x,p.y+.34f,d.x,centerY))continue;
            touchedYarn=true;Unlock(23);return;
        }
    }
}
}
