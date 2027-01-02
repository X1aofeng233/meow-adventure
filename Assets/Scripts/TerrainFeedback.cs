using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class Game {
    internal float fallPan;
    bool MarketWater=>L==1&&b==null;

    // A push is cancelled as soon as the feet leave the ledge. The remaining
    // motion is vertical. Test every lower floor, not just walkable refuges:
    // a trap, a one-way tile or a narrow lip can still stop this fall.
    void NoteTerrainFall(Foe f){
        foreach(var tile in tiles)
            if(tile.y<f.y&&f.x+.03f>tile.x&&f.x-.03f<tile.x2)return;
        var cue=MarketWater?"waterFall":"cliffFall";
        Fx(cue,f.x,f.y);
        fallPan=Motor.Clamp((f.x-p.x)*.12f,-.48f,.48f);
        FoeSound(cue,f.x,f.y);
    }

    // Reward placement can move to the player on deep falls. Keep the water
    // and the exit trail at the actual point of loss instead.
    void NoteTerrainDefeat(Foe f,string source){
        f.lostToPit=source=="pit";
        if(!f.lostToPit)return;
        if(!MarketWater){Fx("cliffLost",f.x,f.y);return;}
        Fx("waterSplash",f.x,bottom-1.87f);
        fallPan=Motor.Clamp((f.x-p.x)*.12f,-.48f,.48f);
        FoeSound("waterSplash",f.x,f.y);
    }
}

public sealed partial class WorldView {
    // Terrain.js on its original two-pixel grid, at 25 fps. Each bank contains
    // splash (24), full and reduced bucket impacts (12 each), and entry (6).
    readonly Sprite[] terrainFrames=new Sprite[108];
    Texture2D terrainSheet;
    void ReleaseTerrainFeedback(){
        foreach(var frame in terrainFrames)if(frame)DisposeInk(frame);
        terrainSheet=null;
    }
    void TerrainCel(int index,float x,float y){
        if(!effects)index+=54;
        if(!terrainSheet)terrainSheet=Resources.Load<Texture2D>("CombatInk/Terrain");
        if(!terrainSheet)return;
        if(!terrainFrames[index]){
            const int w=256,h=112;
            var rect=new Rect(index%8*w,terrainSheet.height-(1+index/8)*h,w,h);
            terrainFrames[index]=Sprite.Create(terrainSheet,rect,new Vector2(.5f,26f/h),69,0,SpriteMeshType.FullRect);
        }
        Paint(terrainFrames[index],x,y,1,1,Color.white);
    }

    void DropTrace(float x,float y,float a,bool last){
        int n=effects?3:1;
        for(int i=0;i<n;i++){
            float u=(a-i*.023f)/(last?.105f:.22f);
            if(u<0||u>=1)continue;
            float h=(last?.38f:.55f)*Sin(u*PI);
            float tx=x+(i==0?.21f:i==1?-.18f:.03f);
            float ty=y+(last?.58f:.72f)-u*(last?.63f:1.18f);
            RectAt(tx,ty,.028f,h,C(i==1?0x84BBD2:0xF3D3AC,.72f*(1-u)));
        }
    }

    void DrawTerrainFeedback(){
        foreach(var cue in g.cues){
            if(cue.room!=g.room||!Seen(cue.x,cue.y,3))continue;
            float age=g.visualTime-cue.at;
            if(age<0)continue;
            int frame=FloorToInt(age*25f+.0001f);
            switch(cue.id){
                case "waterFall":case "cliffFall":
                    if(age<.28f)DropTrace(cue.x,cue.y,age,false);
                    break;
                case "waterSplash":
                    if(frame<24)TerrainCel(frame,cue.x,cue.y);
                    break;
                case "bucket":
                    if(frame<12)TerrainCel((cue.dir<0?36:24)+frame,cue.x,cue.y);
                    break;
                case "cliffLost":
                    if(age<.16f)DropTrace(cue.x,cue.y,age,true);
                    break;
            }
        }
        if(g.L!=1||g.b!=null)return;
        float water=g.bottom-1.87f;
        foreach(var f in g.foes){
            if(f.Dead||f.vy>=0||!f.pushed||f.y>water+.50f||!Seen(f.x,water))continue;
            int stage=Clamp(FloorToInt((water+.50f-f.y)*11f),0,5);
            TerrainCel(48+stage,f.x,water);
        }
    }
}
}
