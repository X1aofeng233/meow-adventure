using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Paws.Editor {
// Draw directly to the requested camera. These cached quads never enter a scene,
// an Undo record, a prefab or a player build. Art owns the shared sprites.
internal static class PreviewArt {
    static readonly Dictionary<Rect, Mesh> frames = new Dictionary<Rect, Mesh>();
    static readonly Dictionary<Sprite,Mesh> sprites = new Dictionary<Sprite,Mesh>();
    static readonly Dictionary<int, Material> materials = new Dictionary<int, Material>();
    static MaterialPropertyBlock properties;
    static Mesh surround;
    static readonly int TextureId = Shader.PropertyToID("_MainTex");
    static readonly int ColorId = Shader.PropertyToID("_Color");

    internal static void Quad(Camera camera, Matrix4x4 room, Texture2D texture, Rect pixels,
                              Vector2 center, Vector2 size, Color color, int queue, bool flip = false,
                              CommandBuffer buffer = null, float angle = 0, bool screen = false, Material painting = null) {
        if (!texture) return;
        var uv = new Rect(pixels.x / texture.width, pixels.y / texture.height,
                          pixels.width / texture.width, pixels.height / texture.height);
        if (!frames.TryGetValue(uv, out var mesh) || !mesh) {
            mesh = new Mesh {
                name = "Scene preview frame", hideFlags = HideFlags.HideAndDontSave,
                vertices = new[] { new Vector3(-.5f,-.5f), new Vector3(-.5f,.5f),
                                   new Vector3(.5f,.5f), new Vector3(.5f,-.5f) },
                uv = new[] { uv.min, new Vector2(uv.xMin,uv.yMax), uv.max, new Vector2(uv.xMax,uv.yMin) },
                colors = new[] { Color.white, Color.white, Color.white, Color.white },
                triangles = new[] { 0,1,2,0,2,3 }
            };
            frames[uv] = mesh;
        }
        var rotation = angle == 0 ? Quaternion.identity : Quaternion.Euler(0, 0, angle);
        var matrix = room * Matrix4x4.TRS(center, rotation, new Vector3(flip ? -size.x : size.x, size.y, 1));
        if(painting&&buffer!=null){
            if(properties==null)properties=new MaterialPropertyBlock();
            properties.SetTexture(TextureId,texture);
            properties.SetColor(ColorId,color);
            buffer.DrawMesh(mesh,matrix,painting,0,0,properties);
        }else Submit(camera,mesh,matrix,texture,color,queue,buffer,screen);
    }

    // Only shade the sky outside the actual 16:9 image. The remaining layers
    // (including every editable platform) are drawn above this matte.
    internal static void Surround(CommandBuffer buffer, Matrix4x4 room, Rect frame, Rect visible) {
        if(visible.xMin>=frame.xMin-.001f && visible.yMin>=frame.yMin-.001f &&
           visible.xMax<=frame.xMax+.001f && visible.yMax<=frame.yMax+.001f)return;
        if(!surround){
            var vertices=new Vector3[12];
            var colors=new Color[12];
            var triangles=new int[48];
            for(int ring=0;ring<3;ring++){
                float r=ring==0?.5f:ring==1?.66f:500f;
                int start=ring*4;
                vertices[start]=new Vector3(-r,-r);vertices[start+1]=new Vector3(-r,r);
                vertices[start+2]=new Vector3(r,r);vertices[start+3]=new Vector3(r,-r);
                for(int j=0;j<4;j++){
                    int a=start+j,b=start+((j+1)%4);
                    colors[a]=new Color(1,1,1,ring==0?.58f:1f);
                    if(ring==2)continue;
                    int n=a*6;
                    triangles[n]=a;triangles[n+1]=b;triangles[n+2]=a+4;
                    triangles[n+3]=a+4;triangles[n+4]=b;triangles[n+5]=b+4;
                }
            }
            surround=new Mesh{name="Outside play camera",hideFlags=HideFlags.HideAndDontSave,
                vertices=vertices,uv=new Vector2[12],colors=colors,triangles=triangles};
        }
        var matrix=room*Matrix4x4.TRS(frame.center,Quaternion.identity,new Vector3(frame.width,frame.height,1));
        Submit(null,surround,matrix,Texture2D.whiteTexture,new Color32(25,34,51,255),3000,buffer,false);
    }

    // Use the runtime sprite geometry and UVs for every lesson cutout.
    internal static void Layer(CommandBuffer buffer,Matrix4x4 room,Sprite sprite,float x,float y,
                               float sx,float sy,Color color,bool flip,float angle,Material marketLight=null) {
        if (!sprites.TryGetValue(sprite,out var mesh) || !mesh) {
            var points=sprite.vertices;var uv=sprite.uv;var triangles=sprite.triangles;
            var colors=new Color[points.Length];
            for(int i=0;i<colors.Length;i++)colors[i]=Color.white;
            mesh=new Mesh {
                name="Lesson preview sprite",hideFlags=HideFlags.HideAndDontSave,
                vertices=System.Array.ConvertAll(points,p=>(Vector3)p),uv=uv,colors=colors,
                triangles=System.Array.ConvertAll(triangles,t=>(int)t)
            };
            sprites[sprite]=mesh;
        }
        var matrix=room*Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.Euler(0,0,angle),
                                      new Vector3(flip?-sx:sx,sy,1));
        if (marketLight) {
            if (properties == null) properties = new MaterialPropertyBlock();
            properties.SetTexture(TextureId, sprite.texture);
            properties.SetColor(ColorId, color);
            buffer.DrawMesh(mesh, matrix, marketLight, 0, 0, properties);
        } else Submit(null,mesh,matrix,sprite.texture,color,3000,buffer,false);
    }

    static void Submit(Camera camera,Mesh mesh,Matrix4x4 matrix,Texture2D texture,Color color,
                       int queue,CommandBuffer buffer,bool screen) {
        int key = screen ? -queue : queue;
        if (!materials.TryGetValue(key, out var mat) || !mat) {
            var shader = screen ? Resources.Load<Shader>("Scenery/SceneryLight") : Shader.Find("Sprites/Default");
            if (!shader) throw new System.InvalidOperationException("Missing scene preview shader");
            mat = new Material(shader) {
                name = "Scene preview sprite", hideFlags = HideFlags.HideAndDontSave, renderQueue = queue
            };
            materials[key] = mat;
        }
        if (properties == null) properties = new MaterialPropertyBlock();
        properties.SetTexture(TextureId, texture);
        properties.SetColor(ColorId, color);
        if (buffer != null) buffer.DrawMesh(mesh, matrix, mat, 0, 0, properties);
        else Graphics.DrawMesh(mesh, matrix, mat, 0, camera, 0, properties, ShadowCastingMode.Off,
                               false, null, LightProbeUsage.Off);
    }

    internal static void Clear() {
        if(surround)Object.DestroyImmediate(surround);
        surround=null;
        foreach (var mesh in sprites.Values) if (mesh) Object.DestroyImmediate(mesh);
        sprites.Clear();
        foreach (var mesh in frames.Values) if (mesh) Object.DestroyImmediate(mesh);
        frames.Clear();
        foreach (var mat in materials.Values) if (mat) Object.DestroyImmediate(mat);
        materials.Clear();
        properties = null;
    }
}
}
