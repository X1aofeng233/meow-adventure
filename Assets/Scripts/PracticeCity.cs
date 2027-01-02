using UnityEngine;
using static UnityEngine.Mathf;
namespace Paws {
public sealed partial class Game {
    bool cityFlying,cityFolded;
    public bool CityLanded {get;private set;}
    void StepCity(bool fold){
        if(p.floor!=null&&LocalY<.01f){
            CityLanded=false;
            cityFlying=cityFolded=false;
            if(LocalX>4.5f)Checkpoint(4.92f,0);
        }
        if(glide>0)cityFlying=true;
        if(fold)cityFolded=true;
        if(LocalY<-.48f){
            if(CityLanded){
                Checkpoint(19.3f,3.7f);Retry("回到远台，继续向右","Return to the far ledge and walk right.");return;
            }
            Checkpoint(4.92f,0);
            if(r.energy<PracticeEnergy&&!cityFlying)
                Retry("冲刺不够远，二段跳后按 3 向右上飞","A dash falls short. Double jump and fly with 3.");
            else Retry("在岸边二段跳，按 3 向右上飞","Double jump at the edge. Fly up and right with 3.");
            cityFlying=cityFolded=false;
        }
        if(p.floor!=null&&LocalY>3.6f&&!CityLanded){
            CityLanded=true;Checkpoint(19.3f,3.7f);
            if(cityFolded)Praise("收翅落稳了！","Perfect landing!");
            else Praise("落稳了！飞行中再按 3 可以收翅","Press 3 in flight to fold your wings.");
        }
    }
    string CityTip(bool en){
        if(glide>0){
            if(LocalY<4.22f)return en?"Hold Up + Right to clear the ledge":"按住 ↑ 和 → 向右上飞，高过对岸";
            if(LocalX<18.4f)return en?"Hold Right to fly over the paw":"只按 → 平飞到爪印上方";
            return en?"Release the arrows and press 3 to fold":"松开方向键，再按 3 收翅";
        }
        if(CityLanded)return en?"Follow the platform right":"沿平台继续向右走";
        if(cityFolded)return en?"Aim for the paw as you fall":"收翅下落，对准金色爪印";
        if(LocalX<4.68f&&p.floor!=null)return en?"D   Go to the paw at the edge":"靠近边缘，在金色爪印处起跳";
        if(p.jumps<2)return en?"Hold D and jump twice with Space":"按住 D，空格二段跳，尽量跳高";
        return en?"3   Open wings and fly up and right":"按 3 展翅，再向右上飞";
    }
}
public sealed partial class WorldView {
    void CoursePaw(float x,float y,float size=.42f){
        x=g.LessonX(x);y=g.LessonY(y);
        if(!Seen(x,y))return;
        y+=.04f*Sin(3*t+x);
        Halo(x,y+.25f,.88f,A(Gold,.6f));
        ArtAt("fx/paw",x,y+.08f,size,0,.03f);
    }
    void PawTrail(float x1,float y1,float x2,float y2,float rise,int count=6){
        x1=g.LessonX(x1);x2=g.LessonX(x2);y1=g.LessonY(y1);y2=g.LessonY(y2);
        for(int i=1;i<count;i++){
            float f=(float)i/count;
            float x=Lerp(x1,x2,f),y=Lerp(y1,y2,f)+rise*Sin(PI*f);
            if(Seen(x,y))ArtAt("fx/paw",x,y-.11f,.24f,0,.03f,1,A(Cream,.68f+.28f*Sin(t*4-i*.82f)));
        }
    }
    void PracticeNet(float a,float b,float y){
        a=g.LessonX(a);b=g.LessonX(b);y=g.LessonY(y);
        if(a>cx+hw||b<cx-hw)return;
        float Bow(float u)=>y-.26f*Sin(PI*u);
        for(int i=0;i<9;i++){
            float u=i/9f,v=(i+1)/9f,x=Lerp(a,b,u),x2=Lerp(a,b,v);
            Line(x,Bow(u),x2,Bow(v),.048f,Gold);
            Line(x,Bow(u),x2,Bow(v)-.22f,.023f,Mint);
            Line(x2,Bow(v),x,Bow(u)-.22f,.023f,Mint);
            Line(x,Bow(u)-.22f,x2,Bow(v)-.22f,.03f,Gold);
        }
    }
    // Loop each edge of the training net round the nearest pile, below the
    // deck. These ties disappear with the net when the lesson ends.
    void MarketNet(float a,float b,float y){
        PracticeNet(a,b,y);
        void Tie(float rim,float post){
            float x=g.LessonX(post),edge=g.LessonX(rim),top=g.LessonY(y);
            if(!Seen(x,top,1))return;
            float mid=top-.11f;
            Line(edge,top,x,mid,.048f,Gold);
            Line(edge,top-.22f,x,mid,.038f,Gold);
            RectAt(x,mid,.19f,.19f,Ink,45);
            RectAt(x,mid,.13f,.13f,Gold,45);
            RectAt(x,mid,.068f,.068f,Ink,45);
        }
        Tie(a,a-.22f);
        Tie(b,b+.22f);
    }
    void PracticeLandmarks(){
        switch(g.L){
            case 1:
                MarketNet(13.35f,15.95f,-.66f);MarketNet(29.35f,31.45f,-1.13f);
                if(g.LocalX<7.7f){CoursePaw(4.98f,1.05f);PawTrail(5.64f,1.26f,8.8f,2.85f,.68f);CoursePaw(9,2.6f);}
                if(g.LocalX<16.2f){PawTrail(12.01f,2.85f,16.38f,4.5f,1.62f);CoursePaw(16.57f,4.3f);}
                PracticeMarketView();break;
            case 2:
                PracticeNet(6.4f,9.85f,-1.4f);
                if(!g.ForestDashed){CoursePaw(6.11f,0);CoursePaw(10.2f,0);PawTrail(6.6f,.34f,9.8f,.34f,0,5);}
                PracticeForestView();break;
            case 3:PracticeWorksView();break;
            case 4:
                if(!g.CityLanded){
                    CoursePaw(5.08f,0,.49f);
                    if(g.LocalX<5.45f)PawTrail(5.18f,.25f,8.54f,4.53f,.46f);
                    PawTrail(8.54f,4.53f,18.5f,4.53f,.2f,10);CoursePaw(18.85f,3.7f,.56f);
                }
                if(g.glide>0){
                    RectAt(p.x,p.y-.24f,1.05f,.13f,Ink);
                    float left=g.glide/3;
                    RectAt(p.x-.48f+left*.48f,p.y-.24f,.96f*left,.065f,g.glide<.55f?Gold:Mint);
                }
                break;
            case 5:PracticePlanetView();break;
        }
    }
}
}
