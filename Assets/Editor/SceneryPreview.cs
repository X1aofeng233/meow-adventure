using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Paws.Editor {
// Sample the sky and runtime lesson without activating any scene object.
internal sealed class SceneryPreview : IDisposable {
    Scene scratch;
    WorldView view;
    Camera camera;
    Matrix4x4 roomMatrix;
    CommandBuffer buffer;
    bool painted;
    StageLayout market;
    readonly System.Collections.Generic.List<SpriteRenderer> cutouts = new System.Collections.Generic.List<SpriteRenderer>(180);
    readonly System.Collections.Generic.List<Renderer> grove = new System.Collections.Generic.List<Renderer>();
    // Draw only the selected cutouts between the indirect and specular passes.
    // LiveArtPreview restores forceRenderingOff after this SceneView render.
    void DrawTimber(Material light) {
        if(!market || !light)return;
        bool forest=market.index==2||market.index==3;
        bool later=market.index>=4;
        if(forest){
            market.GetComponentsInChildren(false,grove);
            foreach(var item in grove)
                if(WorldView.ExtraGroveSupport(item.transform))LiveArtPreview.Mute(item);
            grove.Clear();
        }
        market.GetComponentsInChildren(false,cutouts);
        cutouts.Sort((a,b)=>a.sortingOrder.CompareTo(b.sortingOrder));
        foreach(var r in cutouts) {
            if(!r.sprite || r.sortingOrder>=0 || r.forceRenderingOff ||
               (camera.cullingMask & (1<<r.gameObject.layer))==0 ||
               SceneVisibilityManager.instance.IsHidden(r.gameObject,false))continue;
            string id=r.sprite.name;
            if(later){
                if(!r.enabled||!view.IsSoftCutout(r.sprite))continue;
            }else if(!forest&&view.IsMarketFitting(id)){ LiveArtPreview.Mute(r); continue; }
            else if(!(forest?view.PreviewGrove(id,r.enabled):view.PreviewTimber(id,r.enabled)))continue;
            PreviewArt.Layer(buffer,r.localToWorldMatrix,r.sprite,0,0,1,r.flipY?-1:1,r.color,r.flipX,0,light);
            LiveArtPreview.Mute(r);
        }
        cutouts.Clear();
    }
    Rect visible;
    readonly WorldView.SkyPreviewDraw submit;

    readonly WorldView.LessonPreviewDraw drawLesson;
    internal SceneryPreview() { submit = Submit; drawLesson = DrawLayer; }

    void EnsureView() {
        if (view) return;
        if (!scratch.IsValid()) scratch = EditorSceneManager.NewPreviewScene();
        var root = EditorUtility.CreateGameObjectWithHideFlags("FivePaws sky sampler", HideFlags.HideAndDontSave);
        try {
            root.SetActive(false);
            SceneManager.MoveGameObjectToScene(root, scratch);
            view = root.AddComponent<WorldView>();
            view.previewTimber = DrawTimber;
        } catch {
            UnityEngine.Object.DestroyImmediate(root);
            throw;
        }
    }

    // 05B rooms share a scene but their local plates are different. Choose the
    // authored chamber beneath the view centre, also when the artist pans.
    static int Room(StageLayout layout, Game game, Vector3 focus) {
        if (layout.index != 9) return 0;
        int chosen = 0;
        float best = float.PositiveInfinity;
        foreach (var tile in game.map.tiles) {
            int i = tile.room;
            if (i < 0 || i >= layout.rooms.Length || !layout.rooms[i]) continue;
            Vector3 p = layout.rooms[i].InverseTransformPoint(focus);
            float dx = p.x - Mathf.Clamp(p.x, tile.x, tile.x2);
            float dy = p.y - tile.y;
            float distance = dx*dx + dy*dy;
            if (distance < best) { best = distance; chosen = i; }
        }
        return chosen;
    }

    internal Rect SpawnFrame(Game game) {
        EnsureView();
        return view.PreviewCameraFrame(game,0,null);
    }

    // The Scene camera controls what the artist sees and can select. The play
    // camera controls the scale of the sky, even in a dock or a map overview.
    static Rect VisibleArea(Camera camera, Transform room, Plane plane, Vector3 focus) {
        var center=room.InverseTransformPoint(focus);
        var bounds=new Bounds(center,Vector3.zero);
        for(int i=0;i<4;i++){
            var ray=camera.ViewportPointToRay(new Vector3(i&1,i>>1,0));
            if(plane.Raycast(ray,out float depth))
                bounds.Encapsulate(room.InverseTransformPoint(ray.GetPoint(depth)));
        }
        return Rect.MinMaxRect(bounds.min.x,bounds.min.y,bounds.max.x,bounds.max.y);
    }

    internal bool Draw(Camera camera, StageLayout layout, Game game, float clock, CommandBuffer background) {
        if (!camera || !layout || game == null || background == null || layout.rooms == null ||
            layout.rooms.Length == 0 || !layout.rooms[0] || EditorApplication.isPlayingOrWillChangePlaymode)
            return false;
        var plane = new Plane(layout.rooms[0].forward, layout.rooms[0].position);
        var ray = camera.ViewportPointToRay(new Vector3(.5f,.5f,0));
        if (!plane.Raycast(ray, out float depth)) return false;
        var focus = ray.GetPoint(depth);
        int index = Room(layout, game, focus);
        var room = layout.rooms[index];
        var local = room.InverseTransformPoint(focus);
        visible=VisibleArea(camera,room,plane,focus);
        if(visible.width<=0 || visible.height<=0)return false;
        EnsureView();
        this.camera = camera;
        roomMatrix = room.localToWorldMatrix;
        buffer = background;
        painted = false;
        try {
            var frame=view.PreviewCameraFrame(game,index,local);
            market = layout;
            view.softPreviewLayout = game.L>=3 ? layout : null;
            view.PreviewSky(game,index,frame.center,frame.size*.5f,clock,submit);
            if(painted)PreviewArt.Surround(background,roomMatrix,frame,visible);
            return painted;
        } finally {
            view.softPreviewLayout = null;
            market = null;
            this.camera = null;
            buffer = null;
        }
    }

    void Submit(Sprite sprite, Vector2 center, Vector2 size, Color color, float angle, bool screen) {
        PreviewArt.Quad(camera, roomMatrix, sprite.texture, sprite.rect, center, size,
                        color, 3000, buffer: buffer, angle: angle, screen: screen,
                        painting: screen?null:view.LandscapeFor(sprite));
        painted = true;
    }

    static void IgnoreSky(Sprite s,Vector2 center,Vector2 size,Color tint,float angle,bool screen){}
    internal void TeachingWing(Camera cam,StageLayout layout,Game lesson,CommandBuffer target){
        var room=layout.rooms[0];
        var plane=new Plane(room.forward,room.position);
        var ray=cam.ViewportPointToRay(new Vector3(.5f,.5f,0));
        if(!plane.Raycast(ray,out float d))return;
        visible=VisibleArea(cam,room,plane,ray.GetPoint(d));
        if(visible.xMin>lesson.PracticeExitX+2)return;
        EnsureView();
        roomMatrix=room.localToWorldMatrix;
        // Prime the inactive sampler once per map. No single-camera mask,
        // substitute platform meshes or animated lens effects in edit mode.
        if(wing!=lesson){
            var frame=view.PreviewCameraFrame(lesson,0,null);
            view.PreviewSky(lesson,0,frame.center,frame.size*.5f,0,IgnoreSky);
            wing=lesson;
        }
        DrawLesson(lesson,0,target,true,true);
    }
    Game wing;
    internal void DrawLesson(Game lesson, float clock, CommandBuffer target, bool hero, bool guide) {
        // Draw() above has already set up the local view, white sprite and
        // correct sky scroll for this same snapshot and camera.
        buffer=target;
        try { view.PreviewLesson(lesson,clock,drawLesson,hero,guide,visible); }
        finally { buffer=null; }
    }

    void DrawLayer(Sprite sprite,float x,float y,float sx,float sy,Color color,bool flip,float angle) {
        PreviewArt.Layer(buffer,roomMatrix,sprite,x,y,sx,sy,color,flip,angle);
    }

    public void Dispose() {
        wing=null;
        if (view) { view.ReleaseTimberPreview(); view.DisposeSkyPreview(); }
        view = null;
        Scene old = scratch;
        scratch = default;
        if (old.IsValid()) EditorSceneManager.ClosePreviewScene(old);
    }
}
}
