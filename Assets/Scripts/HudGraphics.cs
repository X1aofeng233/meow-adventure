using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class Adventure {
    // Only the play screen uses these point-sampled Aseprite exports. The
    // existing nine-sliced UI atlas is shared by the original menu screens.
    sealed class PlaySprite {
        readonly Texture2D image;
        readonly Sprite[] widths;
        public int Width=>image.width;
        public int Height=>image.height;
        public PlaySprite(string id){
            image=Resources.Load<Texture2D>("PlayHUD/"+id);
            if(!image)throw new System.InvalidOperationException("Missing PlayHUD/"+id);
            widths=new Sprite[image.width+1];
        }
        public Sprite Prefix(int width){
            if(!widths[width])widths[width]=Sprite.Create(image,new Rect(0,0,width,image.height),
                Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
            return widths[width];
        }
        public void Release(){
            foreach(var s in widths)if(s){
                if(Application.isPlaying)Object.Destroy(s);else Object.DestroyImmediate(s);
            }
        }
    }
    readonly Dictionary<string,PlaySprite> playImages=new Dictionary<string,PlaySprite>();
    PlaySprite HudSprite(string id){
        if(!playImages.TryGetValue(id,out var art))playImages[id]=art=new PlaySprite(id);
        return art;
    }
    void ReleasePlayHud(){
        ReleasePawHud();
        foreach(var image in playImages.Values)image.Release();
        playImages.Clear();
    }
    void HudArt(string id,float x,float y,float w,float h,float opacity=1,bool flip=false){
        var image=HudSprite(id);
        layer.Stamp(image.Prefix(image.Width),x+w/2,y+h/2,w/image.Width,h/image.Height,
            new Color(1,1,1,opacity),false,flip);
    }
    void HudShadow(string id,float x,float y,float w,float h,float alpha=.62f){
        var image=HudSprite(id);
        layer.Stamp(image.Prefix(image.Width),x+w/2,y+h/2+2,w/image.Width,h/image.Height,Col(0x040c1c,alpha));
    }
    // Crop at a pixel boundary: a changing value never stretches the artwork.
    void HudBar(string id,float x,float y,float width,float height,float fraction,float opacity=1){
        var image=HudSprite(id);
        int remaining=RoundToInt(width*Clamp01(fraction));
        for(int i=0;i<remaining;i+=image.Width){
            int n=Min(image.Width,remaining-i);
            layer.Stamp(image.Prefix(n),x+i+n*.5f,y+height*.5f,1,height/image.Height,new Color(1,1,1,opacity));
        }
    }
    void HudLabel(string text,float x,float y,float w,float h,int size,int color,int align=0,float opacity=1){
        layer.Text(text,x,y+(size<15?1:2),w,h,size,Col(0x050e21,.96f*opacity),align,true);
        layer.Text(text,x,y,w,h,size,Col(color,opacity),align,true);
    }
    void FloatingLabel(string text,float x,float y,float w,float h,int size,int color,int align=0,float opacity=1){
        layer.Floating(text,x,y,w,h,size,Col(color,opacity),align);
    }
}
}
