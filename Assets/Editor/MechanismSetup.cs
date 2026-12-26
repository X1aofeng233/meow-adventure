using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Paws.Editor {
public static class MechanismSetup {
    static Transform Group(Transform parent,string label){
        var t=new GameObject(label).transform;
        t.SetParent(parent,false);
        return t;
    }
    static MechanismPart Place(StagePiece owner,Transform group,Transform room,bool bell,float x,float y){
        var part=Group(group,bell?"铃体 · 只发声":"落点 · 命中范围").gameObject.AddComponent<MechanismPart>();
        part.chime=bell;part.owner=owner;
        part.transform.position=room.TransformPoint(x,y,0);
        return part;
    }
    // Leave separate routes over the tall boss-room hangers and the shorter exploration rigs.
    public static float Lane(Map map,bool bell){
        if(map.boss&&map.level==4)return bell?2.35f:.28f;
        if(map.boss&&map.level==5)return bell?2.55f:.39f;
        return bell?(map.level==4?2.25f:.88f):.75f;
    }
    public static int Layer(bool bell,int index)=>index>=5?8:(bell?2:5)+(index>=3?1:0);
    static void Cable(Transform parent,StagePiece control,Transform device,Map map,bool bell){
        string key=bell?"bell":"drop";
        var cable=Group(parent,bell?"金线 · 拉铃":"蓝线 · 放桶").gameObject.AddComponent<SignalCable>();
        cable.control=control;cable.device=device;cable.bell=bell;
        cable.startHeight=bell?(map.boss&&map.level==5?.57f:1.05f):map.level==4?1.44f:.88f;
        cable.endHeight=bell?.67f:map.boss?1.56f:1.60f;
        cable.clearance=Lane(map,bell);
        // On the right island the third barrel hangs under TP6, the chime under the elite.
        if(control.id=="L5-main-v2-v91"||control.id=="L5-main-v2-v97"){
            var brace=map.decor?.FirstOrDefault(t=>t.id==(bell?"L5-main-v2-hang-beam-97":"L5-main-v2-hang-beam-92"));
            if(brace!=null)cable.clearance=Mathf.Max(.22f,brace.y-brace.h*.5f-Mathf.Max(cable.StartPoint.y,cable.EndPoint.y));
        }
        cable.parts=new SpriteRenderer[7];
        string[] names={"出线","横线","入线","转角 A","转角 B","操作端接头","机关端接头"};
        for(int i=0;i<7;i++){
            var sr=Group(cable.transform,names[i]).gameObject.AddComponent<SpriteRenderer>();
            cable.parts[i]=sr;
            sr.sprite=SceneArt.Frame(key+(i<3?"Wire":i<5?"Corner":"Plug"));
            if(i<3)sr.drawMode=SpriteDrawMode.Tiled;
            sr.sortingOrder=Layer(bell,i);
        }
        cable.Refresh();
    }
    public static void Bind(StageLayout layout,Map map){
        var pieces=layout.GetComponentsInChildren<StagePiece>(true).ToDictionary(o=>o.id);
        foreach(var n in map.actors){
            string key=new Device(n).key;
            bool bell=key=="bell",bucket=key=="barrel",box=key=="box";
            if(!bell&&!bucket&&!box&&key!="press")continue;
            if(n.kind=="敌人"||n.kind=="首领")continue;
            var main=pieces[n.id];
            var room=layout.rooms[n.room];
            var group=Group(main.transform.parent,n.name+(bell?" · 拉铃":bucket?" · 放桶":box?" · K 推箱":" · 自动"));
            main.transform.SetParent(group,true);
            if(bell){
                main.name=main.label="E 拉铃 · 操作端";
                var body=Place(main,group,room,true,n.bx,n.by);
                SceneArt.Put(body.transform,"mount"+map.level,0,.31f,.31f,.92f,18);
                SceneArt.Put(body.transform,"bell"+map.level,0,-.425f,.85f);
                Cable(group,main,body.transform,map,true);
            }else{
                var foot=Place(main,group,room,false,n.tx,n.ty);
                SceneArt.Put(foot.transform,"dropStripe",0,.02f,.11f,box?2:2.5f,12);
                if(!bucket)continue;
                var handle=pieces[n.link];
                handle.transform.SetParent(group,true);handle.transform.SetAsFirstSibling();
                handle.name=handle.label="E 放桶 · "+(map.level==4?"拉环":"拨杆");
                main.name=main.label="吊桶 · 悬挂位置";
                Cable(group,handle,main.transform,map,false);
            }
        }
    }
    static GUIStyle label;
    public static void Labels(SceneView view){
        if(EditorApplication.isPlayingOrWillChangePlaymode||Event.current.type!=EventType.Repaint)return;
        var scene=SceneManager.GetActiveScene();
        if(!scene.path.StartsWith(Blockouts.Folder+"/"))return;
        var cam=view.camera;
        if(cam.pixelHeight<cam.orthographicSize*50*EditorGUIUtility.pixelsPerPoint)return;
        var root=Blockouts.Current(scene);if(!root)return;
        if(label==null)label=new GUIStyle(EditorStyles.whiteBoldLabel){alignment=TextAnchor.MiddleCenter,fontSize=12};
        Handles.BeginGUI();
        foreach(var c in root.GetComponentsInChildren<SignalCable>()){
            if(!c.control||!c.device)continue;
            var at=HandleUtility.WorldToGUIPoint(c.StartPoint);
            var rect=new Rect(at.x-32,at.y-29,64,19);
            EditorGUI.DrawRect(rect,new Color(.04f,.07f,.13f,.93f));
            label.normal.textColor=c.bell?new Color32(255,210,99,255):new Color32(113,227,255,255);
            GUI.Label(rect,c.bell?"E 拉铃":"E 放桶",label);
        }
        Handles.EndGUI();
    }
}
}
