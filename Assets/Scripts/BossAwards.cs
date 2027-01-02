namespace Paws {
public sealed partial class Battle {
    internal bool PounceStart=>state==State.Pounce&&t==0;
    internal bool ChaseOpening=>state==State.Open&&Opening=="Jump"&&followUp;
    internal bool SteamLanded=>state==State.Open&&SteamFrame==0;
}

// Temporary progress belongs to the current encounter, never to an entry save.
// Each observation happens on the simulation clock, after the corresponding
// action was accepted. No counters are derived from animation or sound cues.
public sealed partial class Game {
    bool chaseClean,wuCounted,wuActive,canReadFeint,readFeint,downedFirst,damagedThisStep;
    int wuStrikes,plateBits,cleanCabins,cabinHits,cabinStart;
    int oldWuBreaks,oldPlateBreaks,oldShots,oldKnocks,awardRoom;
    bool trueLockBeforeStep,bossRevealed;
    void ResetBossAwards(){
        bossRevealed=chaseClean=wuCounted=wuActive=canReadFeint=readFeint=downedFirst=damagedThisStep=false;
        wuStrikes=plateBits=cleanCabins=cabinHits=cabinStart=0;
    }

    void BossAwardSwing(){wuCounted=false;}
    void RevealBoss(int id){
        if(bossRevealed)return;
        bossRevealed=true;
        Reveal(id);
    }

    // Called only for a real decrease in body HP, never for the archers,
    // followers, a blocked strike, or a crystal contact. A winning hit can
    // close the window inside Strike; still honour that last accepted attack.
    void BossAwardHit(bool claw){
        if(b==null||!AwardPlay||!b.second)return;
        if(L==1&&chaseClean&&claw&&b.ChaseOpening){
            chaseClean=false;
            Unlock(18);
        }
        if(L==2&&wuActive&&!wuCounted&&(claw||act=="dash")){
            wuCounted=true;
            ReportBest(19,++wuStrikes);
            if(wuStrikes==2)Unlock(19);
        }
    }
    void BossAwardCrystal(){
        if(AwardPlay&&room>0&&room!=3)cabinHits++;
    }
    void BossAwardHurt(){
        if(b==null)return;
        damagedThisStep=true;
        chaseClean=canReadFeint=readFeint=downedFirst=false;
        if(L==5&&room>0)cleanCabins&=~(1<<(room-1));
    }
    void BeforeBossAwards(){
        damagedThisStep=false;
        oldWuBreaks=b.WuBreaks;oldPlateBreaks=b.Breaks;
        oldShots=b.Shots;oldKnocks=b.Knockdowns;trueLockBeforeStep=b.Locked;
        awardRoom=room;
    }
    void AfterBossAwards(){
        if(!AwardPlay||r.hp<=0)return;
        switch(L){
            case 1:
                if(!b.second||!b.PounceStart)break;
                if(b.FollowUp)RevealBoss(18);
                else chaseClean=!damagedThisStep;
                break;
            case 2:
                if(b.WuShield&&(b.WuCarrier||b.WuHasDud))RevealBoss(19);
                if(b.WuBreaks>oldWuBreaks){
                    RevealBoss(19);
                    wuActive=true;
                    wuStrikes=0;
                }else if(b.window<=0)wuActive=false;
                break;
            case 3:
                if(!b.second)break;
                if(b.Feint&&b.SteamFrame==0){
                    RevealBoss(20);
                    canReadFeint=!damagedThisStep&&!b.HasShot;
                    readFeint=downedFirst=false;
                }
                if(b.FollowUp){
                    canReadFeint=readFeint=downedFirst=false;
                    break;
                }
                if(b.Shots>oldShots){
                    readFeint=canReadFeint&&trueLockBeforeStep;
                    canReadFeint=false;
                }
                if(b.Knockdowns>oldKnocks)downedFirst=readFeint;
                if(downedFirst&&b.SteamLanded){
                    downedFirst=false;
                    Unlock(20);
                }
                break;
            case 4:
                if(b.second&&b.Shielded)RevealBoss(21);
                if(b.Breaks>oldPlateBreaks&&b.BrokenPlate>=0){
                    if((plateBits&(1<<b.BrokenPlate))!=0)break;
                    plateBits|=1<<b.BrokenPlate;
                    ReportBest(21,plateBits);
                    if(plateBits==3)Unlock(21);
                }
                break;
            case 5:
                if(awardRoom!=room)CabinAwards();
                break;
        }
    }

    // Crew() retains the original list on return, including dead sentries
    // omitted from the next visit. Check that list after the entire last
    // swing; a radial attack can break the crystal and kill a guard together.
    void CabinAwards(){
        int id=room==0?awardRoom:room;
        if(id<=0||id==3)return; // Emerald has no guards.
        int mask=1<<(id-1);
        var crew=crews[id];
        bool intact=crew!=null&&crew.Count>0&&!crew.Exists(f=>f.Dead);
        if(room!=0){
            if(intact)RevealBoss(22);
            cabinStart=b.Crystals[id-1];cabinHits=0;
            if(cabinStart==6&&intact)cleanCabins|=mask;
            return;
        }
        if(!intact||cabinHits!=3||b.Crystals[id-1]!=cabinStart-3)cleanCabins&=~mask;
        if(cabinStart==3&&(cleanCabins&mask)!=0){
            ReportBest(22,mask);
            Unlock(22);
        }
    }
}
}
