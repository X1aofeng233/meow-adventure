using UnityEngine;
using static UnityEngine.Mathf;
namespace Paws {
// Native sprite children are saved with the scene, using the same pixels in Edit and Play.
[ExecuteAlways,DisallowMultipleComponent]
public sealed class SignalCable:MonoBehaviour {
    public StagePiece control;
    public Transform device;
    [HideInInspector] public bool bell;
    [HideInInspector] public float startHeight,endHeight;
    [HideInInspector] public SpriteRenderer[] parts;
    [Tooltip("线路最高点相对两端的高度")] [Min(.22f)] public float clearance=.4f;
    public Vector3 StartPoint=>control.transform.TransformPoint(0,startHeight,0);
    public Vector3 EndPoint=>device.TransformPoint(0,endHeight,0);
    const float Pixel=1f/56f;
    const float Radius=8*Pixel;
    void OnEnable(){Refresh();}
#if UNITY_EDITOR
    void Update(){if(!Application.isPlaying)Refresh();}
#endif
    public void Refresh(){
        if(parts==null||parts.Length!=7||!control||!device)return;
        Vector3 a=transform.InverseTransformPoint(StartPoint),b=transform.InverseTransformPoint(EndPoint);
        float lane=Max(a.y,b.y)+Max(.22f,clearance);
        bool right=b.x>a.x;
        bool straight=Abs(a.x-b.x)<2*Radius;
        Vector3 s=new Vector3(a.x,lane,0),t=new Vector3(b.x,lane,0);
        float margin=Radius-.003f;
        if(straight)Segment(0,a,b);
        else Segment(0,s-Vector3.up*margin,a);
        var trim=Vector3.right*(right?margin:-margin);
        Segment(1,s+trim,t-trim,!straight);
        Segment(2,t-Vector3.up*margin,b,!straight);
        if(parts[0])parts[0].flipY=right;
        if(parts[2])parts[2].flipY=!right;
        Cap(3,s,right,!straight);Cap(4,t,!right,!straight);
        Cap(5,a,false,true);Cap(6,b,false,true);
    }
    void Segment(int i,Vector3 a,Vector3 b,bool show=true){
        var r=parts[i];if(!r||!r.sprite)return;
        float length=Vector3.Distance(a,b);
        r.enabled=show&&length>.001f;
        if(!r.enabled)return;
        var size=new Vector2(length/(Pixel*r.sprite.pixelsPerUnit),r.sprite.bounds.size.y);
        if(r.size!=size)r.size=size;
        Pose(r,(a+b)*.5f,Quaternion.Euler(0,0,Atan2(b.y-a.y,b.x-a.x)*Rad2Deg));
    }
    void Cap(int i,Vector3 pos,bool flip,bool visible){
        var r=parts[i];if(!r||!r.sprite)return;
        r.flipX=flip;r.enabled=visible;Pose(r,pos,Quaternion.identity);
    }
    void Pose(SpriteRenderer r,Vector3 pos,Quaternion angle){
        var tr=r.transform;
        if(tr.localPosition!=pos)tr.localPosition=pos;
        if(tr.localRotation!=angle)tr.localRotation=angle;
        var scale=Vector3.one*(Pixel*r.sprite.pixelsPerUnit);
        if(tr.localScale!=scale)tr.localScale=scale;
    }
    // Scripted rooms show one pair at a time. Avoid hanging cables in inactive phases.
    public void Sync(Game game){
        bool show=false;
        if(control&&device&&!game.won&&game.room==control.room&&control.isActiveAndEnabled&&device.gameObject.activeInHierarchy){
            if(game.b==null){
                foreach(var d in game.IsPractice?game.inactiveDevices:game.devices)if(d.a.id==control.id){
                    // A spent city release still connects to the fixed hook.
                    bool spent=game.L==4&&!bell&&d.key=="rope"&&d.used;
                    show=!d.used||spent;
                    if(game.L==4&&!bell&&parts!=null){
                        var tint=spent?new Color(.72f,.79f,.85f,.78f):Color.white;
                        foreach(var part in parts)if(part&&part.color!=tint)part.color=tint;
                    }
                    break;
                }
            }else{
                var p=control.transform.position;
                float foot=p.y-(bell&&game.L==5?.48f:0);
                foreach(var m in game.b.marks)
                    if(m.kind==(bell?"bell":"ring")&&Abs(m.x-p.x)<.001f&&Abs(m.y-foot)<.001f){show=true;break;}
            }
        }
        if(gameObject.activeSelf!=show)gameObject.SetActive(show);
    }
}
}
