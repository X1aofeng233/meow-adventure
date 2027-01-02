using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Paws.Editor {
// Scene tools only. Never alter saved visibility, materials, transforms or cameras.
internal static class MapEditing {
    internal static bool Active { get; private set; } = true;
    static bool platforms;
    static StageLayout cached;
    static StagePiece[] pieces;
    static GUIStyle diamond;
    static readonly Color Line = new Color(.25f,.95f,1f,.94f);
    static readonly Color Chosen = new Color(1f,.8f,.25f);
    static readonly Vector3[] corners=new Vector3[4];

    internal static void Install(){
        SceneView.duringSceneGui+=Draw;
        EditorApplication.hierarchyChanged+=()=>cached=null;
        Undo.undoRedoPerformed+=()=>cached=null;
        EditorSceneManager.sceneOpened+=(scene,mode)=>{
            if(mode==OpenSceneMode.Single && IsLevel(scene)) Schedule(scene);
        };
        // The project may already be open when this editor extension is imported.
        EditorApplication.delayCall+=()=>{
            var current=SceneManager.GetActiveScene();
            if(IsLevel(current)&&!SessionState.GetBool("FivePaws.MapEditing.Opened",false))Schedule(current);
        };
    }
    static bool IsLevel(Scene scene)=>scene.IsValid()&&scene.isLoaded&&scene.path.StartsWith(Blockouts.Folder+"/");
    static void Schedule(Scene scene){
        EditorApplication.delayCall+=()=>{
            if(EditorApplication.isPlayingOrWillChangePlaymode || scene!=SceneManager.GetActiveScene() ||
               !IsLevel(scene)||PrefabStageUtility.GetCurrentPrefabStage()!=null)return;
            SessionState.SetBool("FivePaws.MapEditing.Opened",true);
            Blockouts.Overview();
        };
    }
    internal static void Set(bool edit){
        if(Active!=edit){
            LiveArtPreview.Clear();
            Active=edit;
            SceneView.RepaintAll();
        }
        cached=null;
    }
    internal static Bounds Area(StageLayout layout,Game lesson){
        Bounds result=default;
        bool any=false;
        void Include(Bounds b){
            if(!any){result=b;any=true;}
            else result.Encapsulate(b);
        }
        foreach(var r in layout.GetComponentsInChildren<Renderer>())
            if(r.enabled&&r.bounds.size.sqrMagnitude>.00001f)Include(r.bounds);
        foreach(var c in layout.GetComponentsInChildren<BoxCollider2D>())
            if(c.enabled)Include(c.bounds);
        if(lesson!=null&&lesson.L!=1&&layout.rooms.Length>0){
            var room=layout.rooms[0];
            Include(new Bounds(room.TransformPoint(new Vector3(lesson.LessonDX-4.2f,lesson.LessonDY-3.2f)),Vector3.zero));
            Include(new Bounds(room.TransformPoint(new Vector3(lesson.PracticeExitX+1.8f,lesson.LessonDY+7)),Vector3.zero));
        }
        return any?result:new Bounds(layout.transform.position,new Vector3(20,12,0));
    }
    // FitSurface always aligns the first platform child to its box. Move the
    // owner, but leave independent art and actor offsets separately editable.
    internal static GameObject Target(GameObject obj){
        if(!obj||!obj.transform.parent)return obj;
        var p=obj.transform.parent.GetComponent<StagePiece>();
        if(p&&p.IsTile&&obj.transform.GetSiblingIndex()==0&&obj.GetComponent<SpriteRenderer>())return p.gameObject;
        return obj;
    }
    internal static void Pick(GameObject obj,bool frame=false){
        obj=Target(obj);if(!obj)return;
        Selection.activeGameObject=obj;
        Tools.current=Tool.Move;
        EditorGUIUtility.PingObject(obj);
        var view=SceneView.lastActiveSceneView;
        if(view&&frame)view.FrameSelected();
        SceneView.RepaintAll();
    }
    static void Draw(SceneView view){
        if(EditorApplication.isPlayingOrWillChangePlaymode||PrefabStageUtility.GetCurrentPrefabStage()!=null)return;
        var scene=SceneManager.GetActiveScene();
        if(!IsLevel(scene))return;
        if(!cached||cached.gameObject.scene!=scene){
            cached=Blockouts.Current(scene);
            if(!cached)return;
            pieces=cached.GetComponentsInChildren<StagePiece>(true);
        }
        if(Active&&platforms)DrawPlatforms(view);
        bool compact=view.position.width<590;
        float w=compact?270:410;
        Handles.BeginGUI();
        float start=Mathf.Max(1,(view.position.width-w)*.5f);
        GUI.Box(new Rect(start,5,w,29),GUIContent.none,EditorStyles.helpBox);
        float button=(w-12)/4;
        Rect Button(int i)=>new Rect(start+3+i*(button+2),9,button,20);
        if(GUI.Toggle(Button(0),Active,compact?"F7 全图":"F7  全图编辑",EditorStyles.miniButton)!=Active)
            EditorApplication.delayCall+=Blockouts.Overview;
        bool cameraMode=!Active;
        if(GUI.Toggle(Button(1),cameraMode,compact?"F6 镜头":"F6  实机取景",EditorStyles.miniButton)!=cameraMode)
            EditorApplication.delayCall+=Blockouts.Focus;
        using(new EditorGUI.DisabledScope(!Active)){
            platforms=GUI.Toggle(Button(2),platforms,new GUIContent(compact?"平台":"平台轮廓","显示碰撞平台，点击菱形选中可移动的父物体"),EditorStyles.miniButton);
            if(GUI.Button(Button(3),compact?"对象":"查找素材",EditorStyles.miniButton))EditorApplication.delayCall+=MapObjects.Open;
        }
        if(Active&&Selection.activeGameObject&&Target(Selection.activeGameObject)!=Selection.activeGameObject&&
           Selection.activeGameObject.scene==scene){
            var rect=new Rect(Mathf.Max(4,(view.position.width-270)*.5f),37,270,22);
            if(GUI.Button(rect,"此台面跟随碰撞盒  ·  选择所属平台"))Pick(Selection.activeGameObject);
        }
        Handles.EndGUI();
    }
    static void DrawPlatforms(SceneView view){
        if(diamond==null)diamond=new GUIStyle(EditorStyles.miniButton){padding=new RectOffset(),alignment=TextAnchor.MiddleCenter,fontSize=11};
        foreach(var p in pieces){
            if(!p||!p.isActiveAndEnabled||!p.IsTile||SceneVisibilityManager.instance.IsHidden(p.gameObject,false))continue;
            var box=p.GetComponent<BoxCollider2D>();if(!box||!box.enabled)continue;
            var b=box.bounds;
            var color=Selection.activeGameObject==p.gameObject?Chosen:Line;
            if(Event.current.type==EventType.Repaint){
                corners[0]=new Vector3(b.min.x,b.min.y,0);corners[1]=new Vector3(b.min.x,b.max.y,0);
                corners[2]=new Vector3(b.max.x,b.max.y,0);corners[3]=new Vector3(b.max.x,b.min.y,0);
                var fill=color;fill.a=.1f;Handles.DrawSolidRectangleWithOutline(corners,fill,color);
            }
            if(SceneVisibilityManager.instance.IsPickingDisabled(p.gameObject,false))continue;
            var at=HandleUtility.WorldToGUIPoint(b.center);
            var hit=new Rect(at.x-8,at.y-24,16,16);
            if(at.y<40||at.y>view.position.height||at.x<0||at.x>view.position.width)continue;
            Handles.BeginGUI();
            var old=GUI.color;GUI.color=color;
            if(GUI.Button(hit,new GUIContent("◆",p.name+"  ·  移动时会带动碰撞体"),diamond))Pick(p.gameObject);
            GUI.color=old;Handles.EndGUI();
        }
    }
}

// The scene's own sprites can overlap or have transparent pixels. This list
// also exposes authored collision platforms whose face is deliberately hidden.
public sealed class MapObjects:EditorWindow {
    class Row { internal GameObject obj; internal string title,path; internal int kind; }
    readonly List<Row> rows=new List<Row>();
    static readonly string[] tabs={"全部","美术","平台","节点","远景"};
    int tab;
    string query="";
    Vector2 scroll;
    bool refresh=true;
    [MenuItem("猫咪大冒险/关卡/查找地图素材")]
    internal static void Open(){
        var w=GetWindow<MapObjects>("地图素材");w.minSize=new Vector2(330,250);w.refresh=true;w.Show();
    }
    void OnHierarchyChange(){refresh=true;Repaint();}
    void OnSelectionChange()=>Repaint();
    void OnFocus(){refresh=true;}
    void Add(GameObject go,int kind,string art=""){
        string path=go.name;
        for(var t=go.transform.parent;t&&!t.GetComponent<StageLayout>();t=t.parent)path=t.name+" / "+path;
        rows.Add(new Row{obj=go,kind=kind,title=go.name,path=path+" "+art});
    }
    void Reload(StageLayout layout){
        refresh=false;rows.Clear();
        foreach(var p in layout.GetComponentsInChildren<StagePiece>())Add(p.gameObject,p.IsTile?2:3);
        foreach(var r in layout.GetComponentsInChildren<SpriteRenderer>()){
            if(!r.sprite||MapEditing.Target(r.gameObject)!=r.gameObject)continue;
            Add(r.gameObject,r.sortingOrder==-2000?4:1,r.sprite.name);
            if(!r.enabled)rows[rows.Count-1].title+="（隐藏）";
        }
    }
    void OnGUI(){
        var scene=SceneManager.GetActiveScene();
        var layout=EditorApplication.isPlayingOrWillChangePlaymode||!scene.path.StartsWith(Blockouts.Folder+"/")?null:Blockouts.Current(scene);
        if(!layout||!MapEditing.Active||PrefabStageUtility.GetCurrentPrefabStage()!=null){
            EditorGUILayout.HelpBox("打开关卡后按 F7 进入全图编辑。",MessageType.Info);return;
        }
        if(refresh)Reload(layout);
        query=EditorGUILayout.TextField(query,EditorStyles.toolbarSearchField);
        tab=GUILayout.Toolbar(tab,tabs);
        EditorGUILayout.HelpBox(tab==2?"选择平台会选中带碰撞盒的父物体。只调外观请选独立美术。":
            tab==4?"这里是场景底图。实机远景由相机视差控制。":"点名称选中，按 W 拖动。教学演示等运行时绘图没有独立场景对象。",MessageType.None);
        scroll=EditorGUILayout.BeginScrollView(scroll);
        foreach(var r in rows){
            if(!r.obj||tab!=0&&tab!=r.kind||r.path.IndexOf(query,System.StringComparison.OrdinalIgnoreCase)<0)continue;
            using(new EditorGUILayout.HorizontalScope()){
                var prev=GUI.backgroundColor;
                if(Selection.activeGameObject==r.obj)GUI.backgroundColor=new Color(.38f,.85f,1);
                if(GUILayout.Button(new GUIContent(tabs[r.kind]+"   "+r.title,r.path),EditorStyles.miniButtonLeft))MapEditing.Pick(r.obj);
                GUI.backgroundColor=prev;
                if(GUILayout.Button("定位",EditorStyles.miniButtonRight,GUILayout.Width(43)))MapEditing.Pick(r.obj,true);
            }
        }
        EditorGUILayout.EndScrollView();
    }
}
}