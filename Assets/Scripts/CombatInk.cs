using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    // Local exposures from Aseprite, cropped individually but registered to the
    // original canvas. Every component gets its own simulation clock and origin.
    sealed class InkTrack {
        internal struct Cel {
            public Sprite sprite;
            public float dx,dy;
            public int x,y,w,h,baseIndex,stride;
            public Color32[] pixels;
        }
        public readonly Cel[] cels;
        readonly Texture2D[] pages;
        public readonly float ppu;
        public readonly int size;
        public InkTrack(int id){
            var src=Resources.Load<TextAsset>("CombatInk/F"+id);
            if(!src)throw new FileNotFoundException("Missing CombatInk/F"+id);
            using(var r=new BinaryReader(new MemoryStream(src.bytes))){
                if(r.ReadInt32()!=0x32584650)throw new InvalidDataException("Invalid combat sheet "+id);
                cels=new Cel[2*r.ReadUInt16()];size=r.ReadUInt16();ppu=r.ReadSingle();
                pages=new Texture2D[r.ReadInt32()];
                Color32[][] pixels=id==509?new Color32[pages.Length][]:null;
                long table=r.BaseStream.Position;r.BaseStream.Position+=14*cels.Length;
                for(int n=0;n<pages.Length;n++){
                    var texture=pages[n]=new Texture2D(2,2,TextureFormat.RGBA32,false);
                    if(!texture.LoadImage(r.ReadBytes(r.ReadInt32()),pixels==null))
                        throw new InvalidDataException("Damaged combat sheet "+id);
                    texture.wrapMode=TextureWrapMode.Clamp;texture.filterMode=FilterMode.Point;
                    texture.name="CombatInk "+id+"."+n;
                    if(pixels!=null)pixels[n]=texture.GetPixels32();
                }
                r.BaseStream.Position=table;
                for(int i=0;i<cels.Length;i++){
                    int page=r.ReadUInt16(),u=r.ReadUInt16(),v=r.ReadUInt16(),w=r.ReadUInt16(),h=r.ReadUInt16(),x=r.ReadUInt16(),y=r.ReadUInt16();
                    if(w==0)continue;
                    var tex=pages[page];
                    var sprite=Sprite.Create(tex,new Rect(u,v,w,h),new Vector2(.5f,.5f),ppu,0,SpriteMeshType.FullRect);
                    cels[i]=new Cel{sprite=sprite,dx=(x+.5f*(w-size))/ppu,dy=(y+.5f*(h-size))/ppu,
                        x=x,y=y,w=w,h=h,baseIndex=u+v*tex.width,stride=tex.width,pixels=pixels?[page]};
                }
            }
        }
        public void Release(){
            foreach(var c in cels)if(c.sprite)DisposeInk(c.sprite);
            foreach(var t in pages)if(t)DisposeInk(t);
        }
    }

    static void DisposeInk(UnityEngine.Object o){
        if(Application.isPlaying)Destroy(o);else DestroyImmediate(o);
    }
    readonly Dictionary<int,InkTrack> inkTracks=new Dictionary<int,InkTrack>();
    int inkRoute=-1;
    void ReleaseCombatInk(){
        foreach(var s in inkTracks.Values)s.Release();
        inkTracks.Clear();inkRoute=-1;
    }
    void SelectInkRoute(){
        int key=2*g.L+(g.b==null?0:1);
        if(inkRoute==key)return;
        ReleaseCombatInk();TrimLight(false);inkRoute=key;
    }
    InkTrack Track(int id){
        if(!inkTracks.TryGetValue(id,out var track))inkTracks[id]=track=new InkTrack(id);
        return track;
    }
    static int Exposure(float seconds)=>FloorToInt(seconds*50f+.001f)*2;
    // Access the rear cels of the fan in emitter space. The playfield boundary
    // and locked projection change independently of the authored brush.
    Color32 VfxSample(int id,float age,float localX,float localY){
        if(age<0)return default;
        var track=Track(id);
        int frame=Exposure(age);
        if((uint)frame>=track.cels.Length)return default;
        ref var c=ref track.cels[frame];
        if(c.pixels==null)return default;
        int x=FloorToInt(localX*track.ppu+track.size*.5f)-c.x,y=FloorToInt(localY*track.ppu+track.size*.5f)-c.y;
        if((uint)x>=c.w||(uint)y>=c.h)return default;
        return c.pixels[c.baseIndex+x+c.stride*y];
    }

    // Compiles away in a normal build. The verification harness observes the
    // actual submitted renderer calls, including layer, anchor and clock.
    partial void TraceInk(int id,int frame,float x,float y,int face,float sx,float sy,float angle);
    bool Vfx(int id,float age,float x,float y,int face=1,float sx=1,float sy=1,float angle=0,float alpha=1,int layer=-1){
        if(age<-.00001f||alpha<=0||sx<=0||sy<=0)return false;
        var track=Track(id);
        int f=Exposure(Max(0,age));
        if((uint)f>=track.cels.Length)return false;
        // Keep the original return value and trace even for cells whose
        // illustration moved between foreground and background.
        bool lit=(track.cels[f].sprite||track.cels[f+1].sprite)
                 &&LightExposure(id,f/2,track.cels.Length/2,x,y,face,sx,sy,angle,alpha,layer);
        bool any=false;
        float cs=angle==0?1:Cos(angle*Deg2Rad),sn=angle==0?0:Sin(angle*Deg2Rad);
        for(int i=0;i<2;i++){
            if(layer>=0&&layer!=i)continue;
            ref var c=ref track.cels[f+i];
            if(!c.sprite)continue;
            float u=c.dx*sx*(face<0?-1:1),v=c.dy*sy;
            if(!lit)Paint(c.sprite,x+u*cs-v*sn,y+u*sn+v*cs,sx,sy,A(Color.white,Clamp01(alpha)),face<0,angle);
            TraceInk(id,f/2,x,y,face,sx,sy,angle);
            any=true;
        }
        return any;
    }
}
}
