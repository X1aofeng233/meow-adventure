using UnityEngine;

namespace Paws {
[ExecuteAlways,SelectionBase,DisallowMultipleComponent,RequireComponent(typeof(BoxCollider2D))]
public sealed class StagePiece:MonoBehaviour {
    public enum Kind { Solid, OneWay, Actor, Draft }
    [Tooltip("实体、单向平台、角色或机关、草图预留")] public Kind kind;
    [HideInInspector] public string id;
    [HideInInspector] public int room;
    [HideInInspector] public string label;
    [Tooltip("接落台允许从下方跳上，但按 S 不会下穿")] public bool noDrop;
    public bool IsTile=>kind==Kind.Solid||kind==Kind.OneWay;
#if UNITY_EDITOR
    void Update(){if(!Application.isPlaying)FitSurface();}
    public void FitSurface(){
        if(!IsTile||transform.childCount==0)return;
        var surface=transform.GetChild(0);
        var sr=surface.GetComponent<SpriteRenderer>();
        if(!sr||!sr.sprite)return;
        var box=GetComponent<BoxCollider2D>();
        var s=sr.sprite.bounds.size;
        var scale=new Vector3(box.size.x/s.x,box.size.y/s.y,1);
        if(surface.localScale!=scale)surface.localScale=scale;
        if(surface.localPosition!=(Vector3)box.offset)surface.localPosition=box.offset;
    }
#endif
    public Rect Area(Transform origin){
        var box=GetComponent<BoxCollider2D>();
        var mat=origin.worldToLocalMatrix*transform.localToWorldMatrix;
        if(Mathf.Abs(mat.m01)+Mathf.Abs(mat.m10)+Mathf.Abs(mat.m02)+Mathf.Abs(mat.m12)>.0001f||mat.m00<=0||mat.m11<=0)
            throw new System.InvalidOperationException("请保留正缩放、无旋转的碰撞体。翻转美术可在子物体上操作。"+name);
        Vector2 lo=mat.MultiplyPoint3x4(box.offset-box.size*.5f);
        Vector2 hi=mat.MultiplyPoint3x4(box.offset+box.size*.5f);
        if(hi.x-lo.x<.01f||hi.y-lo.y<.01f)throw new System.InvalidOperationException("无效的碰撞体 "+name);
        return Rect.MinMaxRect(lo.x,lo.y,hi.x,hi.y);
    }
}
}
