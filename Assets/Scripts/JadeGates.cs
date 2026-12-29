using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    // A01/03/05/07/09 lead to the five bosses. The four even-numbered
    // sheets are the onward routes. The last arena has its own star core.
    const float GateSize=2.52f;
    const int Cell=112, Columns=12, Rows=7;
    readonly Sprite[] gateBackFrames=new Sprite[Columns*Rows];
    readonly Sprite[] gateFrontFrames=new Sprite[Columns*Rows];
    Texture2D gateBackSheet,gateFrontSheet;
    Sprite gateFront;
    int gateNumber;
    float gateX,gateY,gateOpenedAt=-1;
    bool gateAtWormhole;

    void ReleaseGate(){
        gateFront=null;
        gateNumber=0;
        gateOpenedAt=-1;
        ReleaseSheet(gateBackFrames,ref gateBackSheet);
        ReleaseSheet(gateFrontFrames,ref gateFrontSheet);
    }

    static void ReleaseSheet(Sprite[] frames,ref Texture2D sheet){
        for(int i=0;i<frames.Length;i++){
            if(!frames[i])continue;
            if(Application.isPlaying)Destroy(frames[i]);else DestroyImmediate(frames[i]);
            frames[i]=null;
        }
        if(sheet)Resources.UnloadAsset(sheet);
        sheet=null;
    }

    static Sprite GateFrame(Texture2D sheet,Sprite[] frames,int n){
        if(!frames[n]){
            // Aseprite rows start at the top. All 84 frames share the same
            // baseline including the seven pixels of ground reflection.
            var rect=new Rect((n%Columns)*Cell,(Rows-1-n/Columns)*Cell,Cell,Cell);
            frames[n]=Sprite.Create(sheet,rect,new Vector2(.5f,7f/Cell),Cell,0,SpriteMeshType.FullRect);
        }
        return frames[n];
    }

    bool DrawGate(float x,float y,bool ready){
        if(!Seen(x,y+1.1f,1.3f))return true;
        int number=2*g.L-(g.b==null?1:0);
        if(gateNumber!=number){
            ReleaseGate();
            gateNumber=number;
            string path="JadeGates/A"+number.ToString("00");
            gateBackSheet=Resources.Load<Texture2D>(path);
            gateFrontSheet=Resources.Load<Texture2D>(path+"-fx");
        }
        if(!gateBackSheet||!gateFrontSheet)return false;
        gateX=x;gateY=y;
        if(!ready||gateAtWormhole!=g.wormhole)gateOpenedAt=-1;
        gateAtWormhole=g.wormhole;
        // A distant last kill must not consume the opening off camera.
        if(ready&&gateOpenedAt<0&&Seen(x,y+1.1f,0))gateOpenedAt=g.visualTime;
        int frame;
        if(g.Crossing)frame=60+Min(23,FloorToInt(g.GateElapsed*24/Game.GateDuration));
        else if(gateOpenedAt<0)frame=FloorToInt(g.visualTime/.100f)%16;
        else{
            float age=g.visualTime-gateOpenedAt;
            frame=age<.768f?16+Min(11,FloorToInt(age/.064f)):28+FloorToInt((age-.768f)/.075f)%32;
        }
        Paint(GateFrame(gateBackSheet,gateBackFrames,frame),x,y,GateSize,GateSize,Color.white);
        gateFront=GateFrame(gateFrontSheet,gateFrontFrames,frame);
        return true;
    }

    // Follow the approved run/leap poses, relative to the actual approach
    // point. Keep the player's equipment and powered form in the light.
    static readonly int[] EntryX={0,0,2,8,17,29,41,53,66,78,90,100,107,111,114,114,114,114,114};
    static readonly int[] EntryLift={0,0,0,0,0,0,0,0,0,0,0,3,9,16,24,32,38,42,46};
    void DrawGateHero(){
        float pose=g.GateElapsed*24/Game.GateDuration;
        int f=FloorToInt(pose);
        if(f>=EntryX.Length)return;
        int dir=Abs(p.x-gateX)<.04f?p.face:(p.x<gateX?1:-1);
        float along=EntryX[f]/114f;
        float x=Lerp(p.x,gateX,along);
        float y=Lerp(p.y,gateY,along)+EntryLift[f]*(.74f/55);
        bool jump=f>=10||p.floor==null;
        bool run=f>=2&&Abs(p.x-gateX)>.12f;
        string clip=jump?(g.r.power>0?"superJump":"jump"):
                    run?(g.r.power>0?"superRun":"run"):(g.r.power>0?"super":"idle");
        float clock=jump?Min(.12f,Max(0,pose-10)*.064f):pose*.064f;
        DrawDressed(clip,x,y,clock,dir,A(Color.white,Clamp01((18-pose)/7)));
    }
}
}
