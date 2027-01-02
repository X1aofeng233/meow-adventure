using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Paws {
// Scenes are the source of the layout. Prefabs mirror the saved scenes for Start and builds.
// Keep the original JSON for combat attributes, narrative content and stable object IDs.
public sealed class StageLayout:MonoBehaviour {
    [HideInInspector] public int index;
    [HideInInspector] public Transform[] rooms;
    // Optional decorations anchored to the lesson entrance. Keep them on the
    // seamless route after practice, but hide them on a direct level start.
    [HideInInspector] public GameObject lessonScenery;
    public static string Key(int i)=>"StageLayouts/"+(i/2+1).ToString("00")+(i%2==0?"A":"B");
    public static StageLayout Template(int i){
        var go=Resources.Load<GameObject>(Key(i));
        return go?go.GetComponent<StageLayout>():null;
    }
    static float Snap(float before,float after)=>Mathf.Abs(before-after)<.000052f?before:Mathf.Round(after*10000f)*.0001f;
    public void Read(Map map){
        map.fromScene=true;
        var tiles=map.tiles.ToDictionary(v=>v.id);
        var nodes=map.actors.ToDictionary(v=>v.id);
        var found=new HashSet<string>();
        var edits=new Dictionary<string,Rect>();
        var added=new List<Tile>();
        var preserve=new HashSet<string>();
        foreach(var piece in GetComponentsInChildren<StagePiece>(true)){
            if(piece.room<0||piece.room>=rooms.Length||!piece.transform.IsChildOf(rooms[piece.room]))
                throw new InvalidOperationException("房间归属错误 "+piece.name);
            string id=piece.id;
            if(!found.Add(id))throw new InvalidOperationException("重复编号，请保存场景分配平台编号 "+piece.name);
            var r=piece.Area(rooms[piece.room]);
            bool active=piece.enabled&&piece.GetComponent<BoxCollider2D>().enabled;
            for(var tr=piece.transform;tr!=transform;tr=tr.parent)active&=tr.gameObject.activeSelf;
            if(piece.IsTile){
                if(!active)continue;
                if(!tiles.TryGetValue(id,out var t)){
                    t=new Tile{id=id,room=piece.room,label=piece.label};added.Add(t);
                }
                t.x=Snap(t.x,r.xMin);t.x2=Snap(t.x2,r.xMax);t.h=Snap(t.h,r.height);t.y=Snap(t.y,r.yMax);
                t.one=piece.kind==StagePiece.Kind.OneWay;
                t.noDrop=t.one&&piece.noDrop;
            }else{
                if(!nodes.ContainsKey(id))throw new InvalidOperationException("未知的交互对象 "+id);
                edits[id]=r;
                if(!active&&!map.boss)continue;
            }
            preserve.Add(id);
        }
        // Sort by original record order to keep collision tie-breaks and the fixed step replay stable.
        map.tiles=map.tiles.Where(t=>preserve.Contains(t.id)).Concat(added).ToArray();
        if(!map.tiles.Any(t=>t.room==0))throw new InvalidOperationException("主区至少需一个平台");
        var bodies=new Dictionary<string,Vector3>();
        var landings=new Dictionary<string,Vector3>();
        foreach(var part in GetComponentsInChildren<MechanismPart>(true)){
            if(!part.owner)continue;
            var room=rooms[part.owner.room];
            if(!part.transform.IsChildOf(room))throw new InvalidOperationException("请保留机关部件的房间 "+part.name);
            (part.chime?bodies:landings).Add(part.owner.id,room.InverseTransformPoint(part.transform.position));
        }
        foreach(var v in nodes.Values){
            if(v.name=="起点"&&!preserve.Contains(v.id))throw new InvalidOperationException("请保留起点");
            if(v.kind=="传送"&&preserve.Contains(v.id)&&!string.IsNullOrEmpty(v.link)&&!preserve.Contains(v.link))
                throw new InvalidOperationException("请同时保留传送配对 "+v.name);
            if(v.kind!="机关"||!v.name.Contains("铃"))continue;
            var pair=nodes.Values.FirstOrDefault(a=>a.room==v.room&&(a.name.StartsWith("踏钮")||a.name.StartsWith("吊桶")||a.name=="下压板"||a.name=="电板"||a.name=="定时激光"||a.name=="引力脉冲")&&
                Mathf.Abs(a.tx-v.tx)<.001f&&Mathf.Abs(a.ty-v.ty)<.001f);
            if(bodies.TryGetValue(v.id,out var bell)){
                v.bx=Snap(v.bx,bell.x);v.by=Snap(v.by,bell.y);
            }
            if(pair!=null&&landings.TryGetValue(pair.id,out var goal)){
                v.tx=Snap(v.tx,goal.x);v.ty=Snap(v.ty,goal.y);
            }else if(pair!=null&&edits.TryGetValue(pair.id,out var pad)){
                v.tx=Snap(v.tx,v.tx+pad.center.x-pair.x);
                v.ty=Snap(v.ty,v.ty+pad.yMin-pair.y);
            }
        }
        foreach(var n in nodes.Values){
            if(!edits.TryGetValue(n.id,out var r))continue;
            float x=Snap(n.x,r.center.x),y=Snap(n.y,r.yMin),dx=x-n.x,dy=y-n.y;
            if(n.kind=="传送"&&!string.IsNullOrEmpty(n.link)&&edits.TryGetValue(n.link,out var dest)){
                n.tx=Snap(n.tx,dest.center.x);n.ty=Snap(n.ty,dest.yMin);
            }else if(!(n.kind=="机关"&&n.name.Contains("铃"))){
                n.tx+=dx;n.ty+=dy;n.bx+=dx;n.by+=dy;
            }
            if(landings.TryGetValue(n.id,out var landing)){
                n.tx=Snap(n.tx,landing.x);n.ty=Snap(n.ty,landing.y);
            }
            n.x=x;n.y=y;n.w=Snap(n.w,r.width);n.h=Snap(n.h,r.height);
        }
        map.actors=map.actors.Where(a=>preserve.Contains(a.id)).ToArray();
    }

    readonly Dictionary<string,StagePicture[]> actors=new Dictionary<string,StagePicture[]>();
    readonly Dictionary<string,StagePiece> surfaces=new Dictionary<string,StagePiece>();
    readonly List<SpriteRenderer> last=new List<SpriteRenderer>();
    SignalCable[] cables;
    string hero,boss;
    public string Id(string role)=>role=="hero"?hero:boss;
    public void Prepare(Map m){
        actors.Clear();surfaces.Clear();
        cables=GetComponentsInChildren<SignalCable>(true);
        hero=m.actors.FirstOrDefault(n=>n.name=="起点")?.id;
        boss=m.actors.FirstOrDefault(n=>n.kind=="首领")?.id;
        foreach(var p in GetComponentsInChildren<StagePiece>(true)){
            if(p.IsTile){surfaces[p.id]=p;continue;}
            var parts=p.GetComponentsInChildren<StagePicture>(true);
            foreach(var v in parts)v.Prepare();
            // The remaining little bars and range markers are redrawn from live timers.
            foreach(var sr in p.GetComponentsInChildren<SpriteRenderer>(true))
                if(sr.GetComponent<StagePicture>()==null&&sr.name.StartsWith("标注 · "))sr.enabled=false;
            actors[p.id]=parts;
        }
        foreach(var anchor in GetComponentsInChildren<MechanismPart>(true)){
            var parts=anchor.GetComponentsInChildren<StagePicture>(true);
            foreach(var a in parts)a.Prepare();
            if(anchor.owner&&actors.TryGetValue(anchor.owner.id,out var others))
                actors[anchor.owner.id]=others.Concat(parts).ToArray();
        }
    }
    public void SyncRoom(Game g){
        for(int i=0;i<rooms.Length;i++)if(rooms[i]){
            rooms[i].gameObject.SetActive(i==g.room);
            if(i==g.room)rooms[i].localPosition=Vector3.zero;
        }
        var ids=new HashSet<string>(g.tiles.Select(v=>v.id));
        foreach(var pair in surfaces)pair.Value.gameObject.SetActive(ids.Contains(pair.Key));
    }
    public void Begin(Game game){
        if(lessonScenery&&lessonScenery.activeSelf!=game.HasLesson)
            lessonScenery.SetActive(game.HasLesson);
        foreach(var line in cables)line.Sync(game);
        foreach(var sr in last)sr.enabled=false;
        last.Clear();
    }
    public bool Draw(string id,string key,Sprite sprite,float x,float y,float sx,float sy,Color tint,bool flip,int order,Material material=null){
        if(string.IsNullOrEmpty(id)||!actors.TryGetValue(id,out var parts))return false;
        foreach(var a in parts){
            if(a.target.enabled)continue;
            if(a.key!=key){
                if(!(id==hero&&a.key=="idle"||id==boss&&a.key.StartsWith("B0")&&key.StartsWith("B0")||
                    a.key.StartsWith("E")&&key.StartsWith(a.key)))continue;
            }
            if(material&&!a.replacement&&a.target.sharedMaterial!=material)a.target.sharedMaterial=material;
            a.Paint(sprite,x,y,sx,sy,tint,flip,order);last.Add(a.target);return true;
        }
        return false;
    }
}
}
