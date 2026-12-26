using UnityEngine;
namespace Paws {
// Keep the placed sprite and its local art adjustments when an action changes animation frames.
[DisallowMultipleComponent]
public sealed class StagePicture:MonoBehaviour {
    [HideInInspector] public string key;
    [HideInInspector] public Sprite original;
    [HideInInspector] public Vector3 rest,scale;
    [HideInInspector] public Color tint;
    [HideInInspector] public bool flip;
    [System.NonSerialized] public SpriteRenderer target;
    [System.NonSerialized] public Sprite replacement;
    [System.NonSerialized] public Vector3 offset,ratio;
    [System.NonSerialized] public Color custom;
    [System.NonSerialized] public bool flipX,visible;
    [System.NonSerialized] public Quaternion turn;
    public void Prepare(){
        target=GetComponent<SpriteRenderer>();
        replacement=target.sprite!=original?target.sprite:null;
        visible=target.enabled&&target.sprite!=null;
        flipX=target.flipX!=flip;
        custom=target.color;
        offset=transform.localPosition-rest;turn=transform.localRotation;
        ratio=new Vector3(transform.localScale.x/scale.x,transform.localScale.y/scale.y,1);
        target.enabled=false;
    }
    public void Paint(Sprite s,float x,float y,float sx,float sy,Color color,bool face,int order){
        if(!visible)return;
        target.enabled=true;
        target.sprite=replacement?replacement:s;
        if(replacement){
            sx*=s.bounds.size.x/replacement.bounds.size.x;
            sy*=s.bounds.size.y/replacement.bounds.size.y;
        }
        target.sortingOrder=order;
        target.color=custom==tint?color:custom;
        target.flipX=face^flipX;
        transform.SetPositionAndRotation(new Vector3(x,y,0)+offset,turn);
        transform.localScale=new Vector3(sx*ratio.x,sy*ratio.y,1);
    }
}
}
