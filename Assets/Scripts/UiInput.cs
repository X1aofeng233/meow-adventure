using System.Collections.Generic;
using UnityEngine;

namespace Paws {
public sealed partial class Adventure {
    struct HitArea {
        public string id;
        public Rect rect;
        public KeyCode key;
        public int index;
    }
    readonly List<HitArea> hits=new List<HitArea>(24);
    string hoverId,pressedId,cursorId;
    Vector2 lastPoint;
    KeyCode pointerKey;
    bool stillWater;

    void Hit(string id,float x,float y,float w,float h,KeyCode key,int index=-1){
        hits.Add(new HitArea{id=id,rect=new Rect(x,y+layer.OffsetY,w,h),key=key,index=index});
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
            if(hits[i].rect.Contains(point)){target=hits[i];break;}
        }
        if(point!=lastPoint||down||up)hoverId=target.id;
        else if(hoverId!=target.id||Input.anyKeyDown)hoverId=null;
        lastPoint=point;
        if(down)pressedId=target.id;
        bool activate=up&&pressedId!=null&&target.id==pressedId;
        if(up||!held)pressedId=null;
        if(!activate)return;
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
