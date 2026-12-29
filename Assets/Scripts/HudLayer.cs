using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Paws {
// A single camera renders all sprites, type and markers. Units below are 1280x720 design pixels.
public sealed class HudLayer {
    readonly Transform root;
    readonly Font font;
    readonly Sprite white;
    readonly List<SpriteRenderer> images=new List<SpriteRenderer>();
    readonly List<TextMesh> words=new List<TextMesh>();
    readonly List<Rect> occupied=new List<Rect>();
    int ni,nt,z;
    float width,height;
    public float Width=>width;
    public float Height=>height;
    public float OffsetY {get;set;}
    public System.Func<string,string> LabelText;
    public HudLayer(Camera camera){
        root=new GameObject("HUD").transform;
        root.SetParent(camera.transform,false);
        font=PawprintType.Face;
        var tex=Texture2D.whiteTexture;
        white=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f,tex.width,0,SpriteMeshType.FullRect);
    }
    public void Begin(Camera cam){
        // Fit all controls in the viewport, including 4:3 and ultrawide windows.
        float u=Min(2*cam.orthographicSize/720,2*cam.orthographicSize*cam.aspect/1280);
        root.localScale=Vector3.one*u;root.localPosition=new Vector3(-640*u,360*u,5);
        height=2*cam.orthographicSize/u;width=height*cam.aspect;
        ni=nt=0;z=6000;OffsetY=0;occupied.Clear();
    }
    public void End(){
        for(int i=ni;i<images.Count;i++)images[i].enabled=false;
        for(int i=nt;i<words.Count;i++)words[i].gameObject.SetActive(false);
    }
    public void Box(float x,float y,float w,float h,Color c)=>Stamp(white,x+w/2,y+h/2,w,h,c);
    public void Stamp(Sprite s,float x,float y,float sx,float sy,Color c,bool sliced=false,bool flip=false){
        if(!s||sx<=0||sy<=0||c.a<.001f)return;
        if(ni==images.Count){
            var v=new GameObject("Panel").AddComponent<SpriteRenderer>();v.transform.SetParent(root,false);images.Add(v);
        }
        var r=images[ni++];r.enabled=true;r.sortingOrder=z++;r.color=c;r.sprite=s;r.flipX=flip;
        r.drawMode=sliced?SpriteDrawMode.Sliced:SpriteDrawMode.Simple;
        if(sliced){
            var border=s.border;
            float kx=Min(1,sx*s.pixelsPerUnit/Max(1,border.x+border.z));
            float ky=Min(1,sy*s.pixelsPerUnit/Max(1,border.y+border.w));
            r.size=new Vector2(sx/kx,sy/ky);
            sx=kx;sy=ky;
        }
        r.transform.localPosition=new Vector3(x,-y-OffsetY,0);r.transform.localScale=new Vector3(sx,sy,1);
    }
    public void Text(string s,float x,float y,float w,float h,int size,Color color,int align,bool bold){
        if(string.IsNullOrEmpty(s))return;
        if(nt==words.Count){
            var t=new GameObject("Text").AddComponent<TextMesh>();t.transform.SetParent(root,false);
            t.font=font;t.GetComponent<MeshRenderer>().sharedMaterial=font.material;
            t.richText=false;t.characterSize=5;words.Add(t);
        }
        var tm=words[nt++];if(!tm.gameObject.activeSelf)tm.gameObject.SetActive(true);
        // The bundled face is already bold. Render at twice the design size for small text.
        tm.fontSize=size*2;
        tm.fontStyle=FontStyle.Normal;
        tm.color=color;tm.anchor=align==0?TextAnchor.MiddleLeft:align<0?TextAnchor.MiddleCenter:TextAnchor.MiddleRight;
        if(tm.text!=s)tm.text=s;
        var rend=tm.GetComponent<MeshRenderer>();rend.sortingOrder=z++;
        float real=rend.localBounds.size.x;
        tm.transform.localScale=Vector3.one*(real>w?w/real:1);
        tm.transform.localPosition=new Vector3(Round(x+(align==0?0:align<0?w/2:w)),-Round(y+h/2+OffsetY),0);
    }
    // Thin navy contour for live, variable-length strings. Cached atlas words
    // already carry their own edge, so only the TextMesh fallback needs it.
    public void Floating(string s,float x,float y,float w,float h,int size,Color color,int align){
        var border=new Color(.015f,.035f,.09f,.96f*color.a);
        Text(s,x-1,y,w,h,size,border,align,false);
        Text(s,x+1,y,w,h,size,border,align,false);
        Text(s,x,y-1,w,h,size,border,align,false);
        Text(s,x,y+1,w,h,size,border,align,false);
        border.a*=.52f;
        Text(s,x-1,y-1,w,h,size,border,align,false);
        Text(s,x+1,y-1,w,h,size,border,align,false);
        Text(s,x-1,y+1,w,h,size,border,align,false);
        Text(s,x+1,y+1,w,h,size,border,align,false);
        Text(s,x,y,w,h,size,color,align,false);
    }
    public void ReserveHero(Vector3 feet){
        occupied.Add(new Rect(640+(feet.x-.5f)*width-42,360-(feet.y-.5f)*height-66,84,74));
        occupied.Add(new Rect(550,360+height/2-126,180,126));
        occupied.Add(new Rect(394,360-height/2,492,116));
        occupied.Add(new Rect(1208,360-height/2,67,156));
    }
    public void ReserveAlert(Vector3 center){
        occupied.Add(new Rect(640+(center.x-.5f)*width-17,360-(center.y-.5f)*height-22,34,44));
    }
    public bool LabelSpaceFree(Rect rect){
        foreach(var r in occupied)if(r.Overlaps(rect))return false;
        return true;
    }
    public void Label(Vector3 viewport,string text,Color col){
        if(LabelText!=null)text=LabelText(text);
        if(string.IsNullOrEmpty(text))return;
        var graphic=PawprintType.Find("label",text);
        float w=17;foreach(var c in text)w+=c>127?15:9;
        if(graphic)w=graphic.bounds.size.x+14;
        var rect=new Rect(Round(640+(viewport.x-.5f)*width-w*.5f),Round(360-(viewport.y-.5f)*height-13),w,26);
        float top=360-height/2+92,bottom=360+height/2-96;
        if(viewport.x<0||viewport.x>1||viewport.y<0||viewport.y>1)return;
        rect.x=Clamp(rect.x,646-width/2,634+width/2-w);
        rect.y=Clamp(rect.y,top,bottom-26);
        float direction=rect.y<top+105?31:-31;
        for(int i=0;i<5&&!LabelSpaceFree(rect);i++)rect.y+=direction;
        if(rect.y<top||rect.yMax>bottom||!LabelSpaceFree(rect))return;
        occupied.Add(rect);
        if(!PawprintType.Draw(this,graphic,rect.x+w*.5f,rect.y+13,w-8,24))
            Floating(text,rect.x+4,rect.y,w-8,26,15,col,-1);
    }
}
}
