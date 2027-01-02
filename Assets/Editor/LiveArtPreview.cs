using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace Paws.Editor {
// The only changes to real renderers last from pre-cull to post-render of
// one Scene camera. There is no preview hierarchy and nothing to export.
[InitializeOnLoad]
internal static class LiveArtPreview {
    const string MenuPath = "猫咪大冒险/关卡/实时美术预览";
    const string SessionKey = "FivePaws.SceneArtPreview";
    static bool enabled = SessionState.GetBool(SessionKey, true);
    static readonly List<Renderer> muted = new List<Renderer>();
    // The sky sampler lives independently of the layout snapshot. Rebuilding
    // after an Undo or hierarchy notification must not create another scene.
    static readonly SceneryPreview scenery = new SceneryPreview();
    static Camera drawing;
    static PreviewLayout current;
    static bool dirty;
    static double nextFrame, lastView = -10;
    static string lastProblem;

    internal static bool Enabled {
        get => enabled;
        set {
            enabled = value;
            SessionState.SetBool(SessionKey, value);
            Clear();
            SceneView.RepaintAll();
        }
    }
    internal static Game Model => current?.game;
    internal static Game Lesson => current?.lesson;
    internal static Rect SpawnFrame(Game game) => scenery.SpawnFrame(game);

    [MenuItem(MenuPath, false, 60)]
    static void Toggle() {
        if(MapEditing.Active||!Enabled)Blockouts.Focus();
        else Blockouts.Overview();
    }
    [MenuItem(MenuPath, true)]
    static bool Validate() {
        Menu.SetChecked(MenuPath, Enabled&&!MapEditing.Active);
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    static LiveArtPreview() {
        Camera.onPreCull += Before;
        Camera.onPostRender += After;
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += _ => Clear();
        EditorApplication.hierarchyChanged += Invalidate;
        EditorApplication.projectChanged += Clear;
        Undo.undoRedoPerformed += Invalidate;
        EditorSceneManager.sceneSaving += (scene, path) => End();
        EditorSceneManager.sceneClosing += (scene, removing) => {
            if (!EditorSceneManager.IsPreviewScene(scene)) Clear();
        };
        AssemblyReloadEvents.beforeAssemblyReload += Clear;
        EditorApplication.quitting += Clear;
    }

    static void Invalidate() => dirty = true;
    static bool Available => Enabled && !EditorApplication.isPlayingOrWillChangePlaymode &&
        !EditorApplication.isCompiling && !EditorApplication.isUpdating && !BuildPipeline.isBuildingPlayer;

    static void Tick() {
        // Also restore in case an interrupted render did not receive onPostRender.
        if (muted.Count != 0 || drawing) End();
        if (!Available || current == null || !current.Animated) return;
        double now = EditorApplication.timeSinceStartup;
        if (now < nextFrame || now - lastView > .75) return;
        nextFrame = now + 1.0 / 12;
        SceneView.RepaintAll();
    }

    static void Before(Camera camera) {
        if (!camera || camera.cameraType != CameraType.SceneView || !Available ||
            PrefabStageUtility.GetCurrentPrefabStage() != null) return;
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || !scene.path.StartsWith(Blockouts.Folder + "/", StringComparison.Ordinal)) return;
        var layout = current != null && current.layout && current.layout.gameObject.scene == scene
            ? current.layout : Blockouts.Current(scene);
        double now = EditorApplication.timeSinceStartup;
        lastView = now;
        Begin(camera, layout, (float)(now % 3600));
    }
    static void After(Camera camera) {
        if (drawing == camera) End();
    }
    internal static void Begin(Camera camera, StageLayout layout, float clock) {
        End();
        if (!Available || !camera || !layout || !layout.isActiveAndEnabled ||
            layout.index < 0 || layout.index > 9) return;
        try {
            // Prefer native renderers and Unity picking in the map editor.
            // Only stages 2A–5A need a generated teaching wing.
            if(MapEditing.Active&&(layout.index==0||layout.index%2!=0))return;
            if (current == null || current.layout != layout || dirty) {
                current?.Dispose();
                current = null;
                dirty = false;
                current = new PreviewLayout(layout);
            }
            drawing = camera;
            current.Render(camera, clock, scenery);
            lastProblem = null;
        } catch (Exception e) {
            End();
            if (lastProblem != e.Message) {
                lastProblem = e.Message;
                Debug.LogWarning("实时美术预览暂不可用，保留场景原图。 " + e.Message, layout);
            }
        }
    }
    internal static void Mute(Renderer renderer) {
        if (!renderer || renderer.forceRenderingOff) return;
        muted.Add(renderer);
        renderer.forceRenderingOff = true;
    }
    internal static void End() {
        if (drawing) current?.Detach(drawing);
        foreach (var r in muted) if (r) r.forceRenderingOff = false;
        muted.Clear();
        drawing = null;
    }
    internal static void Clear() {
        End();
        var previous = current;
        current = null;
        previous?.Dispose();
        scenery.Dispose();
        JadeGatePreview.Clear();
        PreviewArt.Clear();
    }
}

// Only the layout snapshot is mutable. Game.Load runs on a fresh, private map,
// never on Adventure, a layout prefab, or a player's run/save.
internal sealed class PreviewLayout : IDisposable {
    internal readonly StageLayout layout;
    internal Game game;
    internal Game lesson;
    PipeArtPreview lessonPipe;
    SpriteRenderer spawnArt,guideArt;
    internal bool Animated => game != null && !MapEditing.Active;
    readonly Atlas atlas;
    readonly string source;
    readonly List<Watch> watches = new List<Watch>();
    readonly Dictionary<string,SpriteRenderer> originals = new Dictionary<string,SpriteRenderer>();
    readonly List<PipeArtPreview> pipes = new List<PipeArtPreview>();
    readonly List<SpriteRenderer> skies = new List<SpriteRenderer>();
    CommandBuffer background, foreground;
    bool attached;
    StagePiece start;
    bool rebuild = true;
    readonly int index;

    // Poll transforms and collider edits when the view redraws, including while
    // the user holds a drag handle, without consuming Transform.hasChanged.
    sealed class Watch {
        readonly StagePiece piece;
        readonly BoxCollider2D box;
        Matrix4x4 matrix;
        Vector2 offset, size;
        bool active;
        internal Watch(StagePiece p) { piece=p; box=p.GetComponent<BoxCollider2D>(); }
        internal bool Changed() {
            if (!piece || !box) return true;
            var m = piece.transform.localToWorldMatrix;
            bool on = piece.isActiveAndEnabled && box.enabled;
            if (on == active && matrix == m && size == box.size && offset == box.offset) return false;
            matrix=m; size=box.size; offset=box.offset; active=on;
            return true;
        }
    }

    internal PreviewLayout(StageLayout stage) {
        layout = stage;
        index = stage.index;
        atlas = Blockouts.Atlas();
        var map = atlas.maps[index];
        source = JsonUtility.ToJson(map);
        foreach (var sr in stage.GetComponentsInChildren<SpriteRenderer>(true))
            if (WorldView.IsPreviewBackdrop(sr,index)) skies.Add(sr);
        var byId = new Dictionary<string,Node>();
        foreach (var node in map.actors) byId[node.id] = node;
        foreach (var piece in stage.GetComponentsInChildren<StagePiece>(true)) {
            if (piece.IsTile) {
                if (map.boss || piece.room == 0) watches.Add(new Watch(piece));
                continue;
            }
            if (!byId.TryGetValue(piece.id, out var n)) continue;
            if (n.name == "起点") start = piece;
            if (piece == start) watches.Add(new Watch(piece));
            else if (n.kind == "角色" || n.kind == "传送" || n.kind == "出口" || n.name == "管道") watches.Add(new Watch(piece));
            foreach (var p in piece.GetComponentsInChildren<StagePicture>(true)) {
                if (p.key=="idle" && piece==start) spawnArt=p.GetComponent<SpriteRenderer>();
                if (p.key=="guide") guideArt=p.GetComponent<SpriteRenderer>();
                if (p.key == "guide" || p.key == "pipe" || p.key == "portal")
                    originals[piece.id] = p.GetComponent<SpriteRenderer>();
            }
        }
    }

    // Keep the active room and the training sample independent. StartLesson
    // swaps the actor lists and adds one pipe, which must never replace the
    // original room's selectable sockets, portal links and exit gate.
    internal static Game SampleLesson(Atlas atlas, int level) {
        var run = new Run { level=level, unlocked=level-1, mask=(1<<(2*level-2))-1, seed=1123 };
        var sample=new Game(atlas,run);
        return sample.StartLesson()?sample:null;
    }
    void Refresh() {
        foreach (var watch in watches) rebuild |= watch.Changed();
        if (!rebuild) return;
        rebuild = false;
        foreach (var pipe in pipes) pipe.Dispose();
        pipes.Clear();
        lessonPipe?.Dispose();
        lessonPipe=null;lesson=null;
        var map = atlas.maps[index] = JsonUtility.FromJson<Map>(source);
        layout.Read(map);
        var run = new Run { level = map.level, unlocked = map.level-1,
                            mask = (1 << (2*map.level-2))-1, seed = 1123 };
        var snapshot = new Game(atlas, run);
        if (map.boss) snapshot.Load(true);
        else {
            lesson=SampleLesson(atlas,map.level);
            if(lesson!=null && lesson.L==3) {
                foreach(var path in lesson.pipes) {
                    if(path.switchEnd==null || !lesson.devices.Contains(path.switchEnd))continue;
                    lessonPipe=new PipeArtPreview(path,lesson.Powered(path.switchEnd));
                    break;
                }
            }
        }
        foreach (var path in snapshot.pipes)
            pipes.Add(new PipeArtPreview(path, path.switchEnd == null || snapshot.Powered(path.switchEnd)));
        game = snapshot;
    }

    static bool Visible(GameObject go) => go && go.activeInHierarchy &&
        !SceneVisibilityManager.instance.IsHidden(go, false);
    bool Original(string id, out SpriteRenderer r) =>
        originals.TryGetValue(id, out r) && r && r.enabled && r.sprite && !r.forceRenderingOff && Visible(r.gameObject);

    internal void Render(Camera camera, float clock, SceneryPreview scenery) {
        Refresh();
        if (game == null) return;
        var main = layout.rooms[0].localToWorldMatrix;
        if(MapEditing.Active){
            if(lesson==null)return;
            if(background==null)background=new CommandBuffer { name="FivePaws lesson backdrop" };
            if(foreground==null)foreground=new CommandBuffer { name="FivePaws lesson scenery" };
            background.Clear();foreground.Clear();
            foreach(var plate in skies){
                if(!plate||!plate.enabled||!plate.sprite||!Visible(plate.gameObject)||
                    (camera.cullingMask&(1<<plate.gameObject.layer))==0)continue;
                // The extra tutorial route lies left of the authored panorama.
                // Extend only this margin without moving the selectable original.
                var s=plate.sprite;
                float width=Mathf.Min(plate.bounds.size.x,
                    plate.bounds.min.x-layout.rooms[0].TransformPoint(new Vector3(lesson.LessonDX-4.2f,0,0)).x);
                if(width<=0)continue;
                var region=s.rect;
                region.width*=width/plate.bounds.size.x;
                var size=new Vector2(width,plate.bounds.size.y);
                var center=new Vector2(plate.bounds.min.x-width*.5f,plate.bounds.center.y);
                PreviewArt.Quad(camera,Matrix4x4.identity,s.texture,region,center,size,plate.color,3000,true,background);
            }
            if(lessonPipe!=null)lessonPipe.Draw(camera,main,background,foreground,false);
            scenery.TeachingWing(camera,layout,lesson,foreground);
            attached=true;
            camera.AddCommandBuffer(CameraEvent.BeforeForwardAlpha,background);
            camera.AddCommandBuffer(CameraEvent.AfterForwardAlpha,foreground);
            return;
        }
        StartBackground(camera, clock, scenery);
        JadeGatePreview.Draw(camera, layout, game, clock, foreground);
        foreach (var d in game.devices) {
            if (lesson==null && d.key == "guide" && !originals.ContainsKey(d.a.id) && start && Visible(start.gameObject)) {
                var sprite = Art.Get("guide", clock);
                if (!sprite) continue;
                Rect ink = Art.Bounds(sprite);
                float scale = .96f / ink.height;
                var center = new Vector2(d.x + ink.center.x * scale, d.y - ink.yMin * scale);
                PreviewArt.Quad(camera, main, sprite.texture, sprite.rect, center,
                    (Vector2)sprite.bounds.size * scale, Color.white, 3020, true);
            }
            if (d.key != "portal" || game.L != 5 || game.map.boss || !Original(d.a.id, out var old)) continue;
            int number = PortalScope.Index(d) + 1;
            if (number < 1 || number > 7) continue;
            var gate = Art.Get("scopeGate" + number, clock);
            var scope = Art.Get("scope" + number + "Ready", clock);
            if (!gate || !scope) continue;
            LiveArtPreview.Mute(old);
            PreviewArt.Quad(camera, main, gate.texture, gate.rect, new Vector2(d.x, d.y+.78f),
                            new Vector2(1.64f,1.84f), Color.white, 3018);
            PreviewArt.Quad(camera, main, scope.texture, scope.rect, new Vector2(PortalScope.X(d), d.y+.51f),
                            new Vector2(.84f,1.08f), Color.white, 3019);
        }
        var selection = pipes.Count > 0 ? Selection.activeTransform : null;
        var picked = selection ? selection.GetComponentInParent<StagePiece>() : null;
        for (int i=0; i<pipes.Count; i++) {
            var path = game.pipes[i];
            if (!pipes[i].Ready || !Original(path.left.id, out var a) || !Original(path.right.id, out var b)) continue;
            LiveArtPreview.Mute(a);
            LiveArtPreview.Mute(b);
            bool inspect = picked && (picked.id == path.left.id || picked.id == path.right.id);
            pipes[i].Draw(camera, layout.rooms[path.left.room].localToWorldMatrix, background, foreground, inspect);
        }
        attached = true;
        camera.AddCommandBuffer(CameraEvent.BeforeForwardAlpha, background);
        camera.AddCommandBuffer(CameraEvent.AfterForwardAlpha, foreground);
    }

    // DrawMesh has no SpriteRenderer.sortingOrder. Submit sky and pipe bodies
    // together before transparent scenery, like the game's -2000 / -1900 layers.
    // The sockets stay visible for placement even beside an opaque storefront.
    void StartBackground(Camera camera, float clock, SceneryPreview scenery) {
        if (background == null) background = new CommandBuffer { name = "FivePaws preview: sky and pipes" };
        if (foreground == null) foreground = new CommandBuffer { name = "FivePaws preview: gates and pipe mouths" };
        background.Clear();
        foreground.Clear();
        bool replaced = scenery.Draw(camera, layout, lesson??game, clock, background);
        if(replaced && lesson!=null) {
            bool visible=start && Visible(start.gameObject);
            bool hero=visible && game.L!=1 && (!spawnArt || (spawnArt.enabled && Visible(spawnArt.gameObject)));
            bool guide=visible && (!guideArt || (guideArt.enabled && Visible(guideArt.gameObject)));
            if(lessonPipe!=null)lessonPipe.Draw(camera,layout.rooms[0].localToWorldMatrix,background,foreground,false);
            scenery.DrawLesson(lesson,clock,foreground,hero,guide);
            if(hero)LiveArtPreview.Mute(spawnArt);
            if(guide)LiveArtPreview.Mute(guideArt);
        }
        foreach (var r in skies) {
            if (!r || !r.enabled || r.forceRenderingOff || !r.sprite || !Visible(r.gameObject) ||
                (camera.cullingMask & (1 << r.gameObject.layer)) == 0) continue;
            if (replaced) { LiveArtPreview.Mute(r); continue; }
            var s = r.sprite;
            var size = (Vector2)s.bounds.size;
            if (r.flipY) size.y *= -1;
            PreviewArt.Quad(camera, r.localToWorldMatrix, s.texture, s.rect, s.bounds.center, size,
                            r.color, 3000, r.flipX, background);
            LiveArtPreview.Mute(r);
        }
    }
    internal void Detach(Camera camera) {
        if (!attached) return;
        attached = false;
        camera.RemoveCommandBuffer(CameraEvent.BeforeForwardAlpha, background);
        camera.RemoveCommandBuffer(CameraEvent.AfterForwardAlpha, foreground);
    }
    public void Dispose() {
        lessonPipe?.Dispose();lessonPipe=null;lesson=null;
        foreach (var pipe in pipes) pipe.Dispose();
        pipes.Clear();
        background?.Release();
        foreground?.Release();
        background = foreground = null;
        game = null;
    }
}
}
