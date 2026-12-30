using System.Collections.Generic;
using UnityEngine;

namespace Paws {
public sealed partial class Adventure {
    struct HitArea {
        public string id;
        public Rect rect;
        public KeyCode key;
        public int index;
        public bool disc;
    }
    readonly List<HitArea> hits=new List<HitArea>(24);
    string hoverId,pressedId,cursorId;
    Vector2 lastPoint;
    KeyCode pointerKey;
    bool stillWater;

    void Hit(string id,float x,float y,float w,float h,KeyCode key,int index=-1){
        hits.Add(new HitArea{id=id,rect=new Rect(x,y+layer.OffsetY,w,h),key=key,index=index});
    }

    void HitDisc(string id,float x,float y,float radius,KeyCode key){
        var rect=new Rect(x-radius,y+layer.OffsetY-radius,radius*2,radius*2);
        hits.Add(new HitArea{id=id,rect=rect,key=key,index=-1,disc=true});
    }

    string State(string id,bool selected=false,bool disabled=false){
        if(disabled)return "off";
        if(hoverId==id)return pressedId==id?"down":"hover";
        return selected?"focus":"idle";
    }

    void ReadPointer(){
        var mouse=Input.mousePosition;
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        if(scale<=0||!Application.isFocused){ClearPointer();return;}
        var point=new Vector2(640+(mouse.x-Screen.width*.5f)/scale,360-(mouse.y-Screen.height*.5f)/scale);
        ResolvePointer(point,Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0),Input.GetMouseButton(0));
        string cursor=pressedId!=null?"paw-press":hoverId!=null?"paw-hover":"paw-idle";
        if(cursorId!=cursor){
            Cursor.SetCursor(Resources.Load<Texture2D>("PawsUI/"+cursor),new Vector2(15,3),CursorMode.Auto);
            cursorId=cursor;
        }
    }

    // Resolve against the last painted screen. A release on a different control cancels the press.
    void ResolvePointer(Vector2 point,bool down,bool up,bool held){
        pointerKey=KeyCode.None;
        HitArea target=default;
        for(int i=hits.Count-1;i>=0;i--){
            var area=hits[i];
            if(!area.rect.Contains(point))continue;
            if(area.disc&&(point-area.rect.center).sqrMagnitude>area.rect.width*area.rect.width*.25f)continue;
            target=area;break;
        }
        if(point!=lastPoint||down||up)hoverId=target.id;
        else if(hoverId!=target.id||Input.anyKeyDown)hoverId=null;
        lastPoint=point;
        if(down)pressedId=target.id;
        bool activate=up&&pressedId!=null&&target.id==pressedId;
        if(up||!held)pressedId=null;
        if(mode=="game"&&g.page==Page.Play)HudPointer(target.id,down,activate);
        if(!activate)return;
        if(mode=="game"&&g.page==Page.Store&&target.index>=0){
            SelectGoods(target.index);
            return;
        }
        if(target.index>=0)selection=target.index;
        if(target.id=="titleSound")ToggleSound();
        else if(target.id=="titleArt"){stillWater=!stillWater;Play("选中");}
        else pointerKey=target.key;
    }

    void ToggleSound(){
        mute=!mute;
        PlayerPrefs.SetInt("sound",mute?0:1);
        PlayerPrefs.Save();
    }
    void ClearPointer(){
        pointerKey=KeyCode.None;
        pressedId=hoverId=null;
        if(cursorId==null)return;
        Cursor.SetCursor(null,Vector2.zero,CursorMode.Auto);
        cursorId=null;
    }
    void OnDisable()=>ClearPointer();
}
}
