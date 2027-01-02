using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Paws.Editor {
// Draw the same two atlas layers as WorldView.DrawGate. A scene's old door
// artwork may be missing, disabled or tinted, so only its anchor carries state.
internal static class JadeGatePreview {
    const int Cell=112, Columns=12, Rows=7;
    const float Size=2.52f;
    static Texture2D back, front;
    static int sheet;
    static Game snapshot;
    static StagePiece anchor;
    static StagePicture[] pictures;
    static Node exit;

    internal static void Clear(){
        // Resources owns the shared textures. Do not unload them under a
        // second scene camera or a player entering Play mode.
        back=front=null;
        sheet=0;
        snapshot=null;
        anchor=null;
        pictures=null;
        exit=null;
    }

    static void Bind(StageLayout layout,Game game){
        snapshot=game;
        anchor=null;
        pictures=null;
        exit=null;
        foreach(var node in game.map.actors){
            if(node.kind!="出口"||node.room!=0)continue;
            // The right-hand wormhole is the path to stage five. The central
            // dialogue prompt is not a second onward gate.
            if(game.map.boss&&game.L==4&&node.name!="虫洞")continue;
            exit=node;
            break;
        }
        if(exit==null)return;
        foreach(var piece in layout.GetComponentsInChildren<StagePiece>(true)){
            if(piece.id!=exit.id)continue;
            anchor=piece;
            pictures=piece.GetComponentsInChildren<StagePicture>(true);
            break;
        }
    }

    static bool Valid(Texture2D texture) =>
        texture && texture.width==Columns*Cell && texture.height==Rows*Cell;

    internal static void Draw(Camera camera,StageLayout layout,Game game,float clock,CommandBuffer foreground){
        // 05B contains crystal cabin portals, never an onward gate.
        if(!camera||!layout||layout.index<0||layout.index>=9||game==null)return;
        var room=layout.rooms[0];
        if(!room||!room.gameObject.activeInHierarchy)return;
        if(snapshot!=game)Bind(layout,game);
        Vector2 foot;
        if(exit!=null){
            if(!anchor||!anchor.isActiveAndEnabled||
               !anchor.GetComponent<BoxCollider2D>().enabled||
               SceneVisibilityManager.instance.IsHidden(anchor.gameObject,false)||
               (camera.cullingMask&(1<<anchor.gameObject.layer))==0)return;
            foot=new Vector2(exit.x,exit.y);
        }else{
            // 01B and 02B have no serialized door. Their reward exits are
            // placed by the battle itself, independent of any old renderer.
            if(!game.map.boss||game.L>2)return;
            foot=new Vector2(game.RewardX,0);
        }
        int number=layout.index+1;
        if(number!=sheet){
            string key="JadeGates/A"+number.ToString("00");
            back=Resources.Load<Texture2D>(key);
            front=Resources.Load<Texture2D>(key+"-fx");
            sheet=number;
        }
        if(!Valid(back)||!Valid(front))return;
        // Exploration opens only after the hunt. In a boss layout show the
        // post-battle exit in its steady open loop, without simulating a win.
        int frame=game.map.boss||game.Ready ? 28+Mathf.FloorToInt(clock/.075f)%32
                                            : Mathf.FloorToInt(clock/.100f)%16;
        var pixels=new Rect(frame%Columns*Cell,(Rows-1-frame/Columns)*Cell,Cell,Cell);
        var center=foot+Vector2.up*(Size*(.5f-7f/Cell));
        var size=Vector2.one*Size;
        var matrix=room.localToWorldMatrix;
        if(pictures!=null)foreach(var part in pictures){
            if(part&&(part.key=="door"||part.key=="lock"||part.key=="wormhole"))
                LiveArtPreview.Mute(part.GetComponent<SpriteRenderer>());
        }
        // Draw both layers above the static stage decorations (notably 02B's bushes).
        PreviewArt.Quad(camera,matrix,back,pixels,center,size,Color.white,3015,buffer:foreground);
        PreviewArt.Quad(camera,matrix,front,pixels,center,size,Color.white,3016,buffer:foreground);
    }
}
}
