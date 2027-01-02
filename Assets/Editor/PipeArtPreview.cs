using UnityEngine;
using UnityEngine.Rendering;

namespace Paws.Editor {
// One cached strip per pair. All coordinates stay local to the owning room,
// including the translated cabin in 05B. No scene renderer or collider is added.
internal sealed class PipeArtPreview : System.IDisposable {
    const float Pixel = 1.46f / 100f;
    static readonly Rect Socket = new Rect(0, 10, 80, 32);
    static readonly Rect Flange = new Rect(0, 44, 80, 32);
    static readonly Rect Indicator = new Rect(88, 24, 32, 12);
    readonly Texture2D atlas;
    readonly Mesh body, necks;
    readonly Material skin;
    readonly MaterialPropertyBlock reveal;
    readonly Vector2 left, right;
    readonly Color tint, lamp;
    readonly Sprite padlock;
    internal bool Ready => body && necks && skin && atlas;

    internal PipeArtPreview(PipePath path, bool live) {
        if (path == null || !(path.Length > 0) || float.IsInfinity(path.Length)) return;
        atlas = Resources.Load<Texture2D>("PipeAtlas");
        var shader = Resources.Load<Shader>("PipeSkin");
        if (!atlas || !shader) return;
        left = new Vector2(path.left.x, path.left.y + PipePath.Lip);
        right = new Vector2(path.right.x, path.right.y + PipePath.Lip);
        tint = live ? Color.white : (Color)new Color32(0x78, 0x80, 0x95, 255);
        lamp = live ? WorldView.ScopeColor(Mathf.Clamp(path.pair, 0, 6))
                    : (Color)new Color32(0xB2, 0xB4, 0xC6, 255);
        body = new Mesh { name = "Pipe preview strip", hideFlags = HideFlags.HideAndDontSave };
        necks = new Mesh { name = "Pipe preview mouths", hideFlags = HideFlags.HideAndDontSave };
        var finish = PipeSkinGeometry.Build(path, body, necks);
        padlock = live ? null : Art.Get("lock");
        skin = new Material(shader) {
            name = "Pipe preview skin", hideFlags = HideFlags.HideAndDontSave,
            mainTexture = atlas, renderQueue = 2980
        };
        // Match the idle material in WorldView.BuildTube and WorldView.Pipes.
        float repeats = Mathf.Max(1, Mathf.RoundToInt(path.Length / 2.26f));
        skin.SetVector("_Pulse", new Vector4(-3f, 0f, repeats / path.Length, 0f));
        skin.SetColor("_Tint", tint);
        PipeFinish.Bind(skin, finish, live);
        reveal = new MaterialPropertyBlock();
        Color selectedTint = tint;
        selectedTint.a = .74f;
        reveal.SetColor("_Tint", selectedTint);
    }

    internal void Draw(Camera camera, Matrix4x4 room, CommandBuffer background,
                       CommandBuffer foreground, bool selected) {
        if (!camera || !Ready) return;
        background.DrawMesh(body, room, skin, 0, 0);
        // Selection reveals only the buried span. Both mouths always use the
        // unmodified, fully opaque pipe material after all scenery has drawn.
        if (selected) Graphics.DrawMesh(body, room, skin, 0, camera, 0, reveal,
                                      ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
        foreground.DrawMesh(necks, room, skin, 0, 0);
        DrawMouth(camera, room, left, foreground);
        DrawMouth(camera, room, right, foreground);
    }

    void DrawMouth(Camera camera, Matrix4x4 room, Vector2 center, CommandBuffer front) {
        PreviewArt.Quad(camera, room, atlas, Socket, center, Socket.size * Pixel, tint, 3000, buffer: front);
        PreviewArt.Quad(camera, room, atlas, Flange, center, Flange.size * Pixel, tint, 3000, buffer: front);
        PreviewArt.Quad(camera, room, atlas, Indicator, center + Vector2.down * .145f,
                        Indicator.size * Pixel, lamp, 3000, buffer: front);
        if (padlock) {
            var ink = Art.Bounds(padlock);
            float scale = .34f / ink.height;
            var pos = center + new Vector2(-ink.center.x * scale, .18f - PipePath.Lip - ink.yMin * scale);
            PreviewArt.Quad(camera, room, padlock.texture, padlock.rect, pos,
                            (Vector2)padlock.bounds.size * scale, Color.white, 3000, buffer: front);
        }
    }

    public void Dispose() {
        if (body) Object.DestroyImmediate(body);
        if (necks) Object.DestroyImmediate(necks);
        if (skin) Object.DestroyImmediate(skin);
    }
}
}
