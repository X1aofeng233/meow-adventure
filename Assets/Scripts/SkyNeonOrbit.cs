using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    // The rain and stars are fixed samples, independent of simulation RNG.
    static Vector4[] EveningSamples(uint state,int size){
        float Sample(){
            state=unchecked(1664525u*state+1013904223u);
            return state*(1f/4294967296f);
        }
        var values=new Vector4[size];
        for(int i=0;i<size;i++)values[i]=new Vector4(Sample(),Sample(),Sample(),Sample());
        return values;
    }
    static readonly Vector4[] showers=EveningSamples(40405,174),dustSky=EveningSamples(864,410);
    static float EveningEase(float v){v=Clamp01(v);return v*v*(3-2*v);}
    // Ease the left margin into the original camera path. Both the lesson
    // and the authored decks see the same continuously moving panorama.
    float EveningPan(float start,float length){
        float x=cx-start;
        if(g.HasLesson){
            float margin=start-g.LessonX(0);
            if(margin>0&&x<margin*.4f)
                x=.4f*margin*Pow(Clamp01((x+margin)/(1.4f*margin)),3.5f);
        }
        return Clamp01(x/length);
    }
    void EveningVeil(float x,float y,float rx,float ry,int color,float alpha){
        SkyPool(x,y,2*rx,2*ry,color,alpha,false);
    }
    Battle eveningFight;
    float sunsetAt;
    float Sunset(Battle battle){
        if(battle!=eveningFight||!g.won){
            eveningFight=battle;
            sunsetAt=skyTime;
        }
        return Max(0,skyTime-sunsetAt);
    }
    void SkyNeon(){
        float now=skyTime,wind=Sin(.122f*now)*71,danger=0,deep=0;
        var b=g.b;
        if(b!=null){
            // Dim passing rain near the boss during attacks.
            var step=b.NeonState;
            if(!g.won&&(step=="Aim"||step=="Leap"||step=="Breath"||step=="Drop")){
                danger=step=="Leap"||step=="Drop"?1:EveningEase(b.NeonFrame/11f);
                if(step=="Breath"||step=="Drop")danger*=EveningEase(b.remaining/.2f);
            }
            SkyImage("Neon/Station",0,0,1280,720);
            float calm=EveningEase((Sunset(b)-.4f)/2.8f);
            SkyImage("Neon/StationHaze",0,0,1280,720,1-calm,0,true);
            SkyImage("Neon/StationRest",0,0,1280,720,calm,0,true);
            float train=Round(Repeat(38*now+545,1570))-174;
            if(train>136&&train<1240){
                float fade=EveningEase((train-136)/129)*EveningEase((1240-train)/123)*(1f-(.36f/.82f)*danger);
                SkyImage("Neon/Metro",train-147,369,174,34,fade);
            }
        }else{
            float u=EveningPan(6.6f,165.2f),z=Clamp01((cy-1.1f)/13.21f);
            deep=EveningEase((6.1f-cy)/5.36f);
            float x=Round(-1168*(u-.118f*Sin(PI*u)));
            float y=Round(-85+74*EveningEase(z)-43*EveningEase((u-.165f)/.19f)*(1-EveningEase((u-.457f)/.195f))*EveningEase(z*1.9f));
            SkyImage("Neon/Sky",x,y,2448,816);
            SkyImage("Neon/WheelLight",x+1117,y+148,502,404,effects?.32f+.018f*Sin(.9f*now):.32f,0,true);
            float water=y+691;
            // Source slices never change with the camera. At most 62 cached
            // strips share the panorama texture, not a captured screen image.
            if(effects)for(int i=0;water+i<720&&i<124;i+=2){
                float row=water+i;
                float offset=Round((.42f+Min(2.3f,i/48f))*(Sin(.42f*row+1.72f*now)+Cos(.27f*row-1.46f*now)));
                if(offset!=0)SkyCrop("Neon/Sky",0,691+i,2448,2,x+offset,row,2448,2);
            }
            SkyImage("Neon/Mist",Round(-156+.77f*x+wind),Round(y+245+17*z),2460,298,.126f*.44f);
            SkyImage("Neon/Mist",Round(-239+1.16f*x+wind*.69f),Round(y+443+37*z),3116,263,.137f*.58f);
            SkyImage("Market/SoftFalloff",0,0,1280,720);
        }
        if(!effects)return;
        float scroll=b==null?cx:0,rise=b==null?cy:0;
        foreach(var drop in showers){
            float x=Repeat(drop.x*1410-scroll*(7+19*drop.w)-(49+69*drop.z)*now,1410)-64;
            float y=Repeat(drop.y*830+rise*(6+17*drop.w)+now*(176+222*drop.z),830)-64;
            if(y<0||y>695||x<0||x>1300)continue;
            float size=4+11*drop.w,light=Sin(drop.x*44+now*1.74f);
            float fade=(1-.72f*deep)*(1-EveningEase((y-478)/217))*(.38f+.62f*light*light);
            float hush=1-.77f*danger*EveningEase((x-202)/130)*EveningEase((1090-x)/130);
            SkyBox(x-.15f*size,y+.5f*size,drop.z>.88f?1.3f:.8f,size*1.044f,0xADDEF5,fade*(b!=null?.172f:.232f*.58f)*hush,16.7f);
        }
    }

    static readonly Vector3[] planetSilhouettes={
        new Vector3(868,379,333),new Vector3(566,143,16),
        new Vector3(1257,171,16),new Vector3(2674,438,424)
    };
    static readonly Vector2[] dustRing={
        new Vector2(437,377),new Vector2(582,331),new Vector2(704,298),new Vector2(846,267),new Vector2(960,240),
        new Vector2(1073,218),new Vector2(1185,193),new Vector2(1305,166),new Vector2(1394,143)
    };
    static bool BehindPlanet(float x,float y,bool trail){
        foreach(var s in planetSilhouettes){
            float k=trail?-.35f+1.35f*Clamp01((423*(x+148-s.x)+179*(s.y-y+63))/(1.35f*(423*423+179*179))):0;
            float dx=x-423*k-s.x,dy=y+179*k-s.y,r=s.z+(trail?7:0);
            if(dx*dx+dy*dy<r*r)return true;
        }
        return false;
    }
    void Starlight(float scroll,float drop,bool inCabin){
        if(!effects)return;
        float now=skyTime;
        int count=inCabin?46:dustSky.Length;
        for(int i=0;i<count;i++){
            var p=dustSky[i];
            float ax=Round(p.x*(inCabin?1280:3881)),ay=Round((inCabin?44:-60)+p.y*(inCabin?474:447));
            float x=ax-scroll,y=ay+drop;
            if(x<0||x>1280||y<14||y>720)continue;
            if(inCabin?(x>712&&y<390||y<117):BehindPlanet(ax,ay,false))continue;
            float pulse=(.38f+.3f*Cos(now*(.61f+p.z*.53f)+p.w*42))*(inCabin?.63f:.72f);
            bool glint=p.z>.866f;
            int size=glint?2:1,color=p.w>.77f?0xFFE7C2:0xDCF7FF;
            SkyBox(x+.5f*size,y+.5f*size,size,size,color,pulse);
            if(!glint)continue;
            SkyBox(x+1,y+.5f,6,1,color,pulse*.68f);
            SkyBox(x+.5f,y+.5f,1,9,color,pulse*.68f);
            SkyGlow(x+.5f,y+.5f,26,26,0x9DBDFF,pulse*.85f);
        }
        if(inCabin)return;
        int cycle=FloorToInt((now+1.32f)/8.72f);
        float age=(now+1.32f)-cycle*8.72f;
        if(age>1.15f)return;
        var seed=dustSky[(cycle+25)%dustSky.Length];
        float u=age/1.15f,x0=491+seed.x*3361,y0=43+seed.y*274;
        float sx=x0-scroll-u*423,sy=y0+drop+179*u;
        if(sx< -183||sx>1300||BehindPlanet(x0,y0,true))return;
        float light=EveningEase(u/.21f)*EveningEase((1-u)/.42f);
        for(int i=0;i<18;i++){
            float f=(i+.5f)/18,dist=147*f;
            SkyBox(sx+.921f*dist,sy-.389f*dist,8.55f,2.4f*(1-f),i<3?0xE6FBFF:0xFFD4BA,.72f*light*(1-f)*(1-f),-22.92f);
        }
        SkyGlow(sx,sy,42,42,0xFFCDA9,.68f*light);
    }

    static readonly string[] cabinWindows={"Orbit/Cabin0","Orbit/Cabin1","Orbit/Cabin2","Orbit/Cabin3","Orbit/Cabin4"};
    static readonly Vector2[] cabinLights={Vector2.zero,new Vector2(336,227),new Vector2(888,179),new Vector2(334,334),new Vector2(764,229)};
    static readonly Vector2[] starCat={
        new Vector2(133,76),new Vector2(158,91),new Vector2(190,91),new Vector2(214,73),new Vector2(224,106),
        new Vector2(215,134),new Vector2(176,151),new Vector2(141,138),new Vector2(126,110)
    };
    void OrbitWindow(Battle b){
        int r=g.room,tint=r==0?0xA78FFF:StarCrystals.RGB(r-1);
        float now=skyTime,slow=.5f+.5f*Sin(now*.64f),shine=EveningEase(Sunset(b)/1.45f);
        // Both approved main cabin paintings include the constellation.
        // Crossfade once on the original victory clock, below the combat mask.
        if(r!=0||shine<1)SkyImage(cabinWindows[r],0,0,1280,720);
        if(r==0){
            SkyImage("Orbit/CabinLit",0,0,1280,720,shine);
            SkyImage("Orbit/CabinHaze",0,0,1280,720,1-shine,0,true);
        }
        float danger=0;
        if(!g.won){
            if(b.landed)danger=.17f;
            else if(!b.Unlocked&&b.Beat<=82)danger=.26f*EveningEase(b.Beat/21f)*EveningEase((83-b.Beat)/16f);
        }
        if(danger>0){
            SkySprite(SkyAsset("Orbit/Mask"),640,360,1280,720,C(0x040C22,danger),0,false);
        }
        float light=1-danger;
        int gate=b.OpenGateIndex;
        if(r==0){
            float alpha=(.86f+.11f*shine)*light;
            if(effects)for(int i=0;i<starCat.Length;i++){
                float x=421+(starCat[i].x-175)*1.6f,y=228+(starCat[i].y-112)*1.6f;
                float shimmer=EveningEase(Sin(now*.86f+i*1.75f));
                SkyGlow(x,y,36,36,shine>.01f?0xFFD297:0xAADFFF,shimmer*alpha*.23f);
            }
            if(gate>=0)SkyGlow(SkyX(b.GateX(gate)),SkyY(b.GateY(gate))-27,504,358,StarCrystals.RGB(gate),.31f);
            Starlight(0,0,true);
        }else{
            SkyGlow(cabinLights[r].x,cabinLights[r].y,284,172,tint,(.07f+.052f*slow)*light);
            if(b.room==r)SkyGlow(SkyX(b.TargetCX),SkyY(b.TargetCY),336,236,tint,.105f);
        }

        // Physical chamber order is independent of the encounter sequence.
        SkyOrder(-20);
        // Side-cabin and lit-deck lights use the authored cutouts.
        if(r==0&&shine<1)for(int i=0;i<2;i++){
            float x=i==0?63:1217;
            SkyGlow(x,163,150,172,tint,(.18f+.03f*Sin(now*1.1f))*(1-shine));
            SkyGlow(x,333,196,422,tint,.091f*(1-shine));
        }
        if(r==0&&gate>=0)SkyGlow(b.GateX(gate)>0?1176:104,SkyY(b.GateY(gate))-35,250,378,StarCrystals.RGB(gate),.24f);
        float yDeck=SkyY(b.Deck);
        if(r==0&&shine<1)SkyGlow(640,yDeck,680,44,0x96CAFF,.19f*(1-shine));
    }
    void HarborBeacon(float x,float y,float radius,float intensity,float scroll,float drop){
        if(x-scroll< -radius||x-scroll>1280+radius)return;
        float pulse=.88f+.092f*Sin(1.31f*skyTime+x)+.026f*Sin(2.93f*skyTime);
        SkyGlow(x-scroll,y+drop,radius*2,radius*2.32f,0xFFB775,intensity*pulse);
    }
    void OrbitLights(){
        // Painted hulls and shops now use their own soft lamp cutouts.
        SkyOrder(-20);
        // Lesson hulls use the same material but are drawn by the pooled
        // practice renderer rather than by the authored SpriteRenderers.
        foreach(var deck in g.LessonTiles){
            float x=SkyX(deck.x),w=SkyX(deck.x2)-x;
            if(x+w<0||x>1280)continue;
            SkyGlow(x+.46f*w,SkyY(deck.y)+5,Min(498,w*1.36f),34,0xFFCEAD,.124f);
        }
        foreach(var d in g.MapDevices){
            if(d.key!="portal"||d.cd>0||Abs(d.x-cx)>hw+1)continue;
            var color=(Color32)Doors[Clamp(d.a.name[d.a.name.Length-1]-'1',0,Doors.Length-1)];
            int rgb=color.r<<16|color.g<<8|color.b;
            float x=SkyX(d.x),y=SkyY(d.y);
            SkyGlow(x,y,226,38,rgb,.34f+.045f*Sin(skyTime*2.4f+d.x));
            SkyGlow(x,y-55,288,298,rgb,.143f);
        }
    }
    void SkyOrbit(){
        if(g.b!=null){OrbitWindow(g.b);return;}
        float u=EveningPan(6,163),z=Clamp01((cy-.2f)/20.5f),depth=Sin(PI*u);
        float x=Round(2576*(u+.037f*depth)+174*EveningEase(u/.085f)*(1-EveningEase((u-.09f)/.16f))-39*EveningEase((u-.86f)/.13f));
        float drop=Round(35+31*z-28*EveningEase((u-.045f)/.29f)+25*EveningEase((u-.45f)/.34f));
        SkyImage("Orbit/Harbor",-x,drop-86,3881,856);
        float cloud=Sin(PI*x/2601f);
        SkyImage("Orbit/Drift",-Min(2601,x+Round(84*cloud)),624+drop-Round(10*cloud),3881,146);
        Starlight(x,drop,false);
        HarborBeacon(724,589,47,.29f,x,drop);
        HarborBeacon(1535,486,57,.35f,x,drop);
        HarborBeacon(3417,332,74,.51f,x,drop);
        HarborBeacon(3373,480,44,.29f,x,drop);
        if(effects&&x>880)for(int i=0;i<dustRing.Length;i++){
            float px=1840+dustRing[i].x-x;
            if(px<0||px>=1280)continue;
            float glint=EveningEase((Sin(.89f*skyTime-i*1.91f)-.44f)/.56f);
            if(glint>.015f)SkyGlow(px,dustRing[i].y+drop,28,20,0xFFE0A6,.30f*glint);
        }
        for(int i=0;i<12;i++){
            float px=Round(i*425-1.29f*x+31*Sin(.097f*skyTime+i));
            if(px< -408||px>1688)continue;
            float py=Round(635+drop+37*Sin(skyTime*.137f+i*1.9f));
            SkyGlow(px,py,816,148,i<4||i>8?0xF3B5AA:0xADB9FF,.062f+.019f*Cos(skyTime*.21f+i*2));
        }
        if(cx<17)SkyGlow(SkyX(1.6f),SkyY(2.34f),490,370,0x9CAAFD,.16f);
        if(Abs(cx-76.5f)<15){
            EveningVeil(SkyX(76.5f),SkyY(3),371,331,0x17224D,.47f);
            SkyGlow(SkyX(76.5f)-25,SkyY(3),462,450,0xFFAC66,.29f);
        }
        if(u>.82f)EveningVeil(SkyX(171.3f),SkyY(5.7f),312,304,0x161A45,EveningEase((u-.82f)/.13f)*.36f);
        SkyImage("Orbit/Wash",0,0,1280,720);
        OrbitLights();
    }
}
}
