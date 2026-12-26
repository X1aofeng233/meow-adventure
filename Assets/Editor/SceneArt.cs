using System.Linq;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Paws.Editor {
public static class SceneArt {
    const string Folder="Assets/LevelArt/";
    public static void Init(){
        if(!AssetDatabase.IsValidFolder("Assets/LevelArt"))AssetDatabase.CreateFolder("Assets","LevelArt");
        foreach(string f in new[]{"Frames","Platforms"})if(!AssetDatabase.IsValidFolder(Folder+f))AssetDatabase.CreateFolder("Assets/LevelArt",f);
    }
    public static Sprite Frame(string key){
        string path=Folder+"Frames/"+key.Replace('/','_')+".asset";
        var asset=AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if(asset)return asset;
        var s=Art.Get(key);
        if(!s)throw new System.Exception("缺少素材 "+key);
        asset=Sprite.Create(s.texture,s.rect,Vector2.one*.5f,s.pixelsPerUnit,0,SpriteMeshType.FullRect);
        asset.name=key;AssetDatabase.CreateAsset(asset,path);
        return asset;
    }
    static SpriteRenderer Child(Transform parent,string name,Sprite sprite,float x,float y,float sx,float sy,int order,Color tint){
        var sr=new GameObject(name).AddComponent<SpriteRenderer>();
        var t=sr.transform;t.SetParent(parent,false);
        t.localPosition=new Vector3(x,y,0);t.localScale=new Vector3(sx,sy,1);
        sr.sprite=sprite;sr.sortingOrder=order;sr.color=tint;
        return sr;
    }
    public static SpriteRenderer Put(Transform parent,string key,float x,float y,float height,float width=0,int order=20,int face=1,bool actor=false,Color? tint=null){
        var frame=Art.Get(key);
        var b=actor?Art.Reference(frame):Art.Bounds(frame);
        float sy=height/b.height,sx=width>0?width/b.width:sy;
        var sr=Child(parent,"美术 · "+key,Frame(key),x-b.center.x*sx*face,y-b.yMin*sy,sx,sy,order,tint??Color.white);
        sr.flipX=face<0;
        var pose=sr.gameObject.AddComponent<StagePicture>();
        pose.original=sr.sprite;pose.key=key;pose.rest=sr.transform.localPosition;pose.scale=sr.transform.localScale;
        pose.tint=sr.color;pose.flip=sr.flipX;
        return sr;
    }
    static Color32 ColorOf(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
    // Pixel-art platform boards use the same world-unit bands as WorldView.Platform.
    static readonly System.Collections.Generic.Dictionary<string,Sprite> boards=new System.Collections.Generic.Dictionary<string,Sprite>();
    static Sprite Board(int w,int h,bool one,int l,bool safe=false){
        string key=w==1?"Pixel":(safe?"Catch":one?"Gold":"Stone"+l)+"_"+w+"x"+h;
        string path=Folder+"Platforms/"+key+".asset";
        if(boards.TryGetValue(path,out var asset)&&asset)return asset;
        if(System.IO.File.Exists(path)){
            asset=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
            if(asset)return boards[path]=asset;
            throw new System.Exception("平台贴图无法读取 "+path);
        }
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){name=key,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color32[w*h];
        void Fill(int left,int top,int width,int height,int color){
            Color32 c=ColorOf(color);
            for(int y=Max(0,top);y<Min(h,top+height);y++)
                for(int x=Max(0,left);x<Min(w,left+width);x++)pixels[(h-y-1)*w+x]=c;
        }
        Fill(0,0,w,h,0x111C33);Fill(1,0,w-2,h-2,one?0x985227:0x9B9CAE);
        Fill(2,0,w-4,RoundToInt(h*.68f),one?0xFFCB47:0xF6EBD5);
        Fill(1,0,w-2,3,one?0xFFF293:0xFFFEF6);
        if(one){
            int n=Max(2,FloorToInt(w/21.12f));float stride=(float)w/n;
            for(int j=0;j<n;j++)Fill(RoundToInt((j+.2f)*stride),RoundToInt(.42f*h)-1,RoundToInt(.6f*stride),2,0x8D5520);
        }else{
            if(h>29){
                Fill(2,4,w-4,h-7,0xCBC9C5);Fill(1,2,w-2,8,0xFFF1D0);
                Fill(2,h-9,w-4,5,0x7B8192);
                for(int i=19;i<h-10;i+=19)Fill(6,i,w-12,2,0x8C94A1);
            }else for(int j=74;j<w-9;j+=74)Fill(j,3,1,RoundToInt(h*.55f),0xD2C7B7);
            if(w>20)foreach(int x in new[]{6,w-6}){
                Fill(x-3,4,7,5,new[]{0,0xEF7358,0x69DE92,0xFFA15E,0xFD7BD8,0xA591FF}[l]);
                Fill(x-1,6,2,2,0x111C33);
            }
        }
        if(safe){
            Fill(1,0,w-2,h-2,0x187475);
            Fill(2,0,w-4,RoundToInt(h*.68f),0x52D6BE);
            Fill(1,0,w-2,3,0xCBFFF1);
            int count=Max(2,RoundToInt(w/38f));
            for(int j=0;j<count;j++){
                int mid=RoundToInt((j+.5f)*w/count);
                for(int y=0;y<3;y++)Fill(mid-1-2*y,5+2*y,3+4*y,2,0x14686B);
            }
        }
        if(w==1)Fill(0,0,1,1,0xFFFFFF);
        tex.SetPixels32(pixels);tex.Apply();
        AssetDatabase.CreateAsset(tex,path);
        asset=Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,48,0,SpriteMeshType.FullRect);
        asset.name=key;AssetDatabase.AddObjectToAsset(asset,tex);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        return boards[path]=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();
    }
    public static SpriteRenderer Rect(Transform parent,string name,float x,float y,float width,float height,int order,Color color){
        return Child(parent,"标注 · "+name,Board(1,1,false,0),x,y,width*48,height*48,order,color);
    }
    public static void Platform(Transform parent,Tile tile,int level){
        float width=tile.x2-tile.x,height=tile.h;
        var s=Board(Max(2,RoundToInt(width*48)),Max(2,RoundToInt(height*48)),tile.one,level,tile.noDrop);
        Child(parent,tile.noDrop?"接落台面":tile.one?"单向台面":"实体台面",s,0,0,width/s.bounds.size.x,height/s.bounds.size.y,0,Color.white);
    }
    public static void Mount(Transform parent,Tile tile){
        float w=tile.x2-tile.x,h=Min(.16f,tile.h*.55f);
        Rect(parent,"背架",0,0,w,h,-5,ColorOf(0x3C5266));
        Rect(parent,"支撑边",0,h*.36f,w,.032f,-4,ColorOf(0x688399));
        foreach(float x in new[]{-.5f*w+.09f,.5f*w-.09f})
            Rect(parent,"铆点",x,0,.075f,.075f,-3,ColorOf(0xA5B4C3));
    }
}
}
