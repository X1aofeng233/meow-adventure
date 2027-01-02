using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Paws.Editor {
[InitializeOnLoad]
public static class Blockouts {
    public const string Folder="Assets/Scenes/Previews", Data="Assets/Resources/Routes.json";
    const string Menu="猫咪大冒险/关卡/";
    static TextAsset Source=>AssetDatabase.LoadAssetAtPath<TextAsset>(Data);
    public static Atlas Atlas()=>JsonUtility.FromJson<Atlas>(Source.text);
    public static string PathOf(Map m)=>Folder+"/"+m.level.ToString("00")+(m.boss?"B_":"A_")+m.name+".unity";
    public static StageLayout Current(Scene s)=>!s.IsValid()||!s.isLoaded?null:s.GetRootGameObjects().Select(a=>a.GetComponentInChildren<StageLayout>(true)).FirstOrDefault(a=>a);
    static bool IsLevel(Scene scene,StageLayout layout)=>layout&&scene.path==PathOf(Atlas().maps[layout.index]);
    static Blockouts(){
        EditorSceneManager.sceneSaving+=(scene,path)=>{
            if(Application.isPlaying||!path.StartsWith(Folder+"/"))return;
            var layout=Current(scene);if(!IsLevel(scene,layout))return;
            foreach(var line in layout.GetComponentsInChildren<SignalCable>(true))line.Refresh();
            var seen=new HashSet<string>();
            foreach(var item in layout.GetComponentsInChildren<StagePiece>(true)){
                item.FitSurface();
                if(!seen.Add(item.id)&&item.IsTile){
                    item.id="tile-"+Guid.NewGuid().ToString("N");EditorUtility.SetDirty(item);
                }
            }
        };
        EditorSceneManager.sceneSaved+=Export;
        if(Application.isBatchMode)return;
        SceneView.duringSceneGui+=MechanismSetup.Labels;
        SceneView.duringSceneGui+=view=>{
            if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().path!=BuildPaws.Scene)return;
            Handles.BeginGUI();
            GUILayout.BeginArea(new Rect(60,24,365,234),EditorStyles.helpBox);
            GUILayout.Label("猫咪大冒险    /    选择要编辑的关卡",EditorStyles.boldLabel);
            GUILayout.Label("Start 是主菜单入口。点击下方场景进入编辑。",EditorStyles.miniLabel);
            for(int i=0;i<10;i+=2){
                int row=i;
                GUILayout.BeginHorizontal();
                if(GUILayout.Button((row/2+1).ToString("00")+"A  "+new[]{"罐头夜市","曼波森林","废弃罐头工坊","霓虹喵喵城","失落喵星"}[row/2],GUILayout.Height(30)))EditorApplication.delayCall+=()=>Open(row);
                if(GUILayout.Button((row/2+1).ToString("00")+"B  "+new[]{"长颈猫","老吴猫","Meowl","圆头猫","外星小猫"}[row/2]+"首领房",GUILayout.Height(30)))EditorApplication.delayCall+=()=>Open(row+1);
                GUILayout.EndHorizontal();
            }
            GUILayout.Label("F6 实机取景   Shift+F6 教学区   F7 全图编辑   Shift+F7 机关");
            GUILayout.EndArea();Handles.EndGUI();
        };
        MapEditing.Install();
    }
    static void Export(Scene scene){
        if(Application.isPlaying||!scene.path.StartsWith(Folder+"/"))return;
        var layout=Current(scene);if(!IsLevel(scene,layout))return;
        var map=Atlas().maps[layout.index];
        try {
            layout.Read(map);
            if(!AssetDatabase.IsValidFolder("Assets/Resources/StageLayouts"))
                AssetDatabase.CreateFolder("Assets/Resources","StageLayouts");
            var target="Assets/Resources/"+StageLayout.Key(layout.index)+".prefab";
            PrefabUtility.SaveAsPrefabAsset(layout.gameObject,target,out bool ok);
            if(!ok)throw new IOException(target);
            Debug.Log("已同步 "+map.name+"，平台 "+map.tiles.Length+"，节点 "+map.actors.Length+"。",layout);
        }catch(Exception e){Debug.LogError("场景已保存，主菜单仍使用上次成功的布局。"+e,layout);if(Application.isBatchMode)throw;}
    }
    static Transform Make(Transform parent,string name){
        var go=new GameObject(name);if(parent)go.transform.SetParent(parent,false);return go.transform;
    }
    static Transform Group(Transform parent,string name){
        var tr=parent.Find(name);return tr?tr:Make(parent,name);
    }
    static StagePiece Add(Transform parent,string name,string id,int room,Vector2 position,Vector2 size,StagePiece.Kind kind){
        var t=Make(parent,name);t.localPosition=position;
        var item=t.gameObject.AddComponent<StagePiece>();item.id=id;item.room=room;item.kind=kind;item.label=name;
        var box=t.GetComponent<BoxCollider2D>();box.size=size;
        if(item.IsTile){
            t.gameObject.layer=6;
            if(kind==StagePiece.Kind.OneWay){
                var e=t.gameObject.AddComponent<PlatformEffector2D>();
                e.useOneWay=true;e.surfaceArc=175;box.usedByEffector=true;
            }
        }else {box.isTrigger=true;box.offset=new Vector2(0,size.y*.5f);}
        return item;
    }
    static string Category(Node n){
        switch(n.kind){
            case "角色":case "首领":return "01 角色与出生点";
            case "敌人":return "02 敌人";
            case "道具":case "商人":return "03 拾取与商店";
            case "机关":case "陷阱":return "04 机关与陷阱";
            default:return "05 传送与出口";
        }
    }
    internal static void Populate(Adventure launch,Map map,int index){
        launch.name=map.level.ToString("00")+(map.boss?"B":"A")+"  "+map.name;
        launch.source=Source;launch.preview=index;
        var layout=Make(launch.transform,"场景布置 · "+map.name).gameObject.AddComponent<StageLayout>();
        layout.index=index;layout.rooms=new Transform[map.tiles.Max(t=>t.room)+1];
        string[] labels={"主区","青菱舱","琥珀舱","翡翠舱","紫晶舱"};
        for(int j=0;j<layout.rooms.Length;j++){
            var room=layout.rooms[j]=Make(layout.transform,labels[j]);
            if(j>0)room.localPosition=Vector3.down*15;
            Group(room,"00 地形");
        }
        var extra=new List<Tile>(map.tiles);
        int k=0;
        foreach(var tile in extra){
            var group=Group(Group(layout.rooms[tile.room],"00 地形"),tile.noDrop?"青色接落台":tile.one?"单向平台":tile.id.Contains("beam")?"支撑":"实体平台");
            string label=String.IsNullOrEmpty(tile.label)?tile.id:tile.label;
            var item=Add(group,(++k).ToString("00")+"  "+label,tile.id,tile.room,new Vector2((tile.x+tile.x2)*.5f,tile.y-tile.h*.5f),
                new Vector2(tile.x2-tile.x,tile.h),tile.one?StagePiece.Kind.OneWay:StagePiece.Kind.Solid);
            item.noDrop=tile.noDrop;
            SceneArt.Platform(item.transform,tile,map.level);
        }
        foreach(var t in map.decor??Array.Empty<Tile>()){
            var mount=Make(Group(layout.rooms[t.room],"07 背景支架 · 无碰撞"),t.label+" · "+t.id);
            mount.localPosition=new Vector3((t.x+t.x2)*.5f,t.y-t.h*.5f,0);
            SceneArt.Mount(mount,t);
        }
        k=0;
        foreach(var n in map.actors){
            bool draft=SceneActors.Draft(map,n);
            var group=Group(layout.rooms[n.room],draft?"06 草图预留":Category(n));
            var label=(++k).ToString("00")+"  "+(n.tutorial?"教学 · ":"")+n.name+(n.kind=="敌人"?" · "+n.asset:"");
            var item=Add(group,label,n.id,n.room,new Vector2(n.x,n.y),new Vector2(n.w,n.h),draft?StagePiece.Kind.Draft:StagePiece.Kind.Actor);
            if(n.kind=="敌人")item.gameObject.layer=7;
            SceneActors.Place(map,n,item.transform);
        }
        MechanismSetup.Bind(layout,map);
        foreach(var tr in layout.rooms){
            var draft=tr.Find("06 草图预留");if(draft)draft.gameObject.SetActive(false);
        }
        var spawn=map.actors.First(n=>n.name=="起点");
        var cam=Make(launch.transform,"取景框 · 出生点").gameObject.AddComponent<Camera>();
        cam.tag="EditorOnly";cam.orthographic=true;cam.orthographicSize=5.4f;cam.depth=-10;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color32(34,42,56,255);
        float left=map.tiles.Where(t=>t.room==0).Min(t=>t.x),right=map.tiles.Where(t=>t.room==0).Max(t=>t.x2);
        cam.transform.position=map.boss?new Vector3((left+right)*.5f,3,-10):new Vector3(Mathf.Max(spawn.x+1.65f,left+8),spawn.y+1.35f,-10);
        if(map.boss)cam.orthographicSize=Mathf.Max(5.45f,(right-left+1.2f)*.28125f);
    }
    // Explicit one-time migration. Never called by build, reload or ordinary scene saves.
    public static void Migrate(){
        if(!Application.isBatchMode)throw new InvalidOperationException("迁移仅用于原白模副本");
        SceneArt.Init();
        var atlas=Atlas();
        for(int i=0;i<atlas.maps.Length;i++){
            var m=atlas.maps[i];string path=PathOf(m);
            var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
            if(Current(scene))continue;
            var roots=scene.GetRootGameObjects();
            var original=roots.Single(x=>x.name=="EditorOnly · Layout");
            var launch=roots.Select(x=>x.GetComponent<Adventure>()).First(x=>x);
            UnityEngine.Object.DestroyImmediate(original);
            Populate(launch,m,i);
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene,path))throw new IOException(path);
            Debug.Log("SAVED "+path);
        }
        AssetDatabase.SaveAssets();
    }
    [MenuItem(Menu+"聚焦首组机关 #F7")]
    public static void FocusControls(){
        var view=SceneView.lastActiveSceneView;var layout=Current(SceneManager.GetActiveScene());
        if(!view||!layout||Application.isPlaying)return;
        MapEditing.Set(false);
        var link=layout.GetComponentsInChildren<SignalCable>().FirstOrDefault(x=>x.bell);
        if(!link){Frame(false);return;}
        Vector3 a=link.control.transform.position,b=link.device.position;
        float size=Mathf.Max(3.9f,(Mathf.Abs(b.x-a.x)*.5f+1.7f)/Mathf.Clamp(view.camera.aspect,.4f,1.9f),Mathf.Abs(b.y-a.y)*.5f+2.9f);
        view.in2DMode=true;view.LookAt((a+b)*.5f+Vector3.up*.85f,Quaternion.identity,size,true,true);
        view.Repaint();
    }
    [MenuItem(Menu+"出生点实机取景 _F6")] public static void Focus(){
        if(EditorApplication.isPlayingOrWillChangePlaymode||!Current(SceneManager.GetActiveScene()))return;
        MapEditing.Set(false);
        if(!LiveArtPreview.Enabled)LiveArtPreview.Enabled=true;
        var view=SceneView.lastActiveSceneView;
        if(!view)view=EditorWindow.GetWindow<SceneView>();
        view.Focus();
        Frame(false);
    }
    [MenuItem(Menu+"聚焦教学区 #F6")] public static void FocusLesson(){
        var layout=Current(SceneManager.GetActiveScene());
        if(!layout||layout.index%2!=0||EditorApplication.isPlayingOrWillChangePlaymode)return;
        MapEditing.Set(false);
        if(!LiveArtPreview.Enabled)LiveArtPreview.Enabled=true;
        var view=SceneView.lastActiveSceneView;
        if(!view)view=EditorWindow.GetWindow<SceneView>();
        view.Focus();
        Frame(false,true);
    }
    [MenuItem(Menu+"查看全关 _F7")] public static void Overview(){
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode||!scene.path.StartsWith(Folder+"/")||!Current(scene)||
           PrefabStageUtility.GetCurrentPrefabStage()!=null)return;
        MapEditing.Set(true);
        if(!LiveArtPreview.Enabled)LiveArtPreview.Enabled=true;
        if(!SceneView.lastActiveSceneView)EditorWindow.GetWindow<SceneView>();
        Frame(true);
    }
    static Game GameForView(StageLayout layout){
        if(!LiveArtPreview.Enabled)return null;
        var atlas=Atlas();
        var map=atlas.maps[layout.index];
        try {
            layout.Read(map);
            if(!map.boss)return PreviewLayout.SampleLesson(atlas,map.level);
            var game=new Game(atlas,new Run{level=map.level,unlocked=map.level-1,seed=1123});
            game.Load(true);
            return game;
        }catch(Exception e){
            Debug.LogWarning("实机视角暂时无法定位，沿用场景取景框。"+e.Message,layout);
            return null;
        }
    }
    static void Frame(bool all,bool course=false){
        var view=SceneView.lastActiveSceneView;var layout=Current(SceneManager.GetActiveScene());
        if(!layout||!view||Application.isPlaying)return;
        var cam=layout.transform.parent.GetComponentInChildren<Camera>(true);
        view.in2DMode=true;
        var center=cam?cam.transform.position:Vector3.zero;center.z=0;
        float aspect=Mathf.Max(.01f,view.camera.aspect);
        float size=cam?cam.orthographicSize*1.08f:6;
        var game=GameForView(layout);
        var lesson=game!=null && game.IsPractice?game:null;
        // SceneView.size is half the diagonal. Fit the whole added left
        // wing, including the cat, treetops, underpass and the original join.
        float diagonal=Mathf.Sqrt(1+aspect*aspect);
        Bounds area=default;
        if(game!=null && !all && (!course||lesson==null)){
            Rect frame=LiveArtPreview.SpawnFrame(game);
            var room=layout.rooms[0];
            center=room.TransformPoint(frame.center);
            float halfW=room.TransformVector(Vector3.right*frame.width*.5f).magnitude;
            float halfH=room.TransformVector(Vector3.up*frame.height*.5f).magnitude;
            size=diagonal*Mathf.Max(halfW/aspect,halfH);
        }else if(lesson!=null){
            var room=layout.rooms[0];
            area=new Bounds(room.TransformPoint(new Vector3(lesson.LessonDX-3.8f,lesson.LessonDY-2.8f)),Vector3.zero);
            area.Encapsulate(room.TransformPoint(new Vector3(lesson.PracticeExitX+1.8f,lesson.LessonDY+6.6f)));
            if(course){
                center=area.center;
                size=diagonal*Mathf.Max(area.extents.x/aspect,area.extents.y)*1.06f;
            }
        }else if(!all&&layout.index%2==0){
            var start=Atlas().maps[layout.index].actors.First(n=>n.name=="起点");
            var player=layout.GetComponentsInChildren<StagePiece>().FirstOrDefault(x=>x.id==start.id);
            if(player){var p=player.transform.position;center=new Vector3(p.x+Mathf.Min(7.9f,size*aspect*.66f),p.y+1.4f,0);}
        }
        if(all){
            var b=MapEditing.Area(layout,lesson);
            center=b.center;center.z=0;
            size=diagonal*Mathf.Max(b.extents.x/aspect,b.extents.y)*1.12f;
        }
        view.LookAt(center,Quaternion.identity,size,true,true);view.Repaint();
        if(course && lesson!=null)
            Debug.Log("已聚焦教学区 · "+layout.gameObject.scene.name+" · 出生点 "+new Vector2(lesson.p.x,lesson.p.y));
    }
    [MenuItem(Menu+"五关场景列表")] public static void Rooms()=>EditorWindow.GetWindow<StageList>("五关场景");
    public static void Open(int index){
        if(EditorApplication.isPlayingOrWillChangePlaymode||!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene(index<0?BuildPaws.Scene:PathOf(Atlas().maps[index]));
        SceneView.lastActiveSceneView?.Focus();
    }
}
public sealed class StageList:EditorWindow {
    void OnGUI(){
        GUILayout.Label("猫咪大冒险   /   场景编辑",EditorStyles.boldLabel);
        var maps=Blockouts.Atlas().maps;
        using(new EditorGUI.DisabledScope(Application.isPlaying)){
            for(int i=0;i<10;i+=2){
                GUILayout.BeginHorizontal();
                if(GUILayout.Button((i/2+1).ToString("00")+"A  "+maps[i].name,GUILayout.Height(27)))Blockouts.Open(i);
                if(GUILayout.Button((i/2+1).ToString("00")+"B  "+maps[i+1].name,GUILayout.Height(27)))Blockouts.Open(i+1);
                GUILayout.EndHorizontal();
            }
            if(GUILayout.Button("Start  ·  完整流程"))Blockouts.Open(-1);
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("F6  出生点实机取景"))Blockouts.Focus();
            var layout=Blockouts.Current(SceneManager.GetActiveScene());
            using(new EditorGUI.DisabledScope(!layout||layout.index%2!=0))
                if(GUILayout.Button("Shift+F6  教学区"))Blockouts.FocusLesson();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("F7  全图编辑"))Blockouts.Overview();
            if(GUILayout.Button("Shift+F7  首组机关"))Blockouts.FocusControls();
            GUILayout.EndHorizontal();
        }
        EditorGUILayout.HelpBox("移动带 Stage Piece 的父物体可同步碰撞和位置。Ctrl+S 同步到主菜单。当前关按 Play 独立试跑。",MessageType.Info);
    }
}
[CustomEditor(typeof(StagePiece)),CanEditMultipleObjects]
public sealed class PieceInspector:UnityEditor.Editor {
    public override void OnInspectorGUI(){
        var p=(StagePiece)target;
        EditorGUILayout.LabelField(p.label,EditorStyles.boldLabel);
        EditorGUILayout.SelectableLabel(p.id,EditorStyles.miniLabel,GUILayout.Height(16));
        if(p.kind==StagePiece.Kind.OneWay)
            EditorGUILayout.HelpBox(p.noDrop?"青色接落台 · 只能从下方跳上，按 S 不下穿。":"黄色平台 · 按 S 下穿。",MessageType.None);
        EditorGUILayout.HelpBox(p.IsTile?"移动或缩放此物体可同步调整平台与碰撞。Ctrl+D 可复制普通平台。":
            p.kind==StagePiece.Kind.Draft?"草图预留，当前战斗未启用。":"拖动此物体修改出生或交互位置。子物体负责美术。",MessageType.Info);
    }
}
}
