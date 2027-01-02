using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    // Layers use local pivots in world units. Four slots per motif: back ink,
    // back sparks, front ink, front sparks. The route owns all clocks.
    sealed class GlowPage {
        public string path;
        public Texture2D texture;
        public int last;
        public Color32[] fan;
        public List<GlowCell> entries=new List<GlowCell>();
    }
    sealed class GlowCell {
        public GlowPage page;
        public int u,v,w,h,ppu;
        public float x,y;
        public Sprite sprite;
    }
    readonly Dictionary<int,GlowCell> brush=new Dictionary<int,GlowCell>();
    readonly List<GlowPage> paintPages=new List<GlowPage>();
    int lightScene;
    GlowCell fanCell;
    void ReadBrushes(){
        var index=Resources.Load<TextAsset>("Firefly/Folio");
        var tables=new Dictionary<string,GlowPage>();
        foreach(var row in index.text.Split('\n')){
            if(row.Length<3)continue;
            var a=row.Trim().Split(' ');
            if(!tables.TryGetValue(a[1],out var sheet)){
                sheet=new GlowPage{path=a[1]};
                tables.Add(a[1],sheet);paintPages.Add(sheet);
            }
            var c=new GlowCell{
                page=sheet,u=int.Parse(a[2]),v=int.Parse(a[3]),w=int.Parse(a[4]),h=int.Parse(a[5]),
                ppu=int.Parse(a[6]),x=float.Parse(a[7],CultureInfo.InvariantCulture),y=float.Parse(a[8],CultureInfo.InvariantCulture)
            };
            brush.Add(int.Parse(a[0]),c);sheet.entries.Add(c);
        }
        Resources.UnloadAsset(index);
    }
    GlowCell CellAt(int id){
        if(brush.Count==0)ReadBrushes();
        if(!brush.TryGetValue(id,out var c))return null;
        var page=c.page;page.last=lightScene;
        if(c.sprite)return c;
        if(!page.texture){
            var file=Resources.Load<TextAsset>("Firefly/"+page.path);
            bool read=page==brush[509*4].page;
            var tex=page.texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
            if(!file||!tex.LoadImage(file.bytes,!read))throw new InvalidDataException("Firefly "+page.path);
            Resources.UnloadAsset(file);
            tex.name="Firefly "+page.path;
            tex.wrapMode=TextureWrapMode.Clamp;
            tex.filterMode=page.path=="Cat0"?FilterMode.Point:FilterMode.Bilinear;
            if(read){
                var d=brush[509*4];
                var all=tex.GetPixels32();
                page.fan=new Color32[d.w*d.h];
                for(int row=0;row<d.h;row++)Array.Copy(all,(d.v+row)*tex.width+d.u,page.fan,row*d.w,d.w);
                tex.Apply(false,true);
            }
        }
        c.sprite=Sprite.Create(page.texture,new Rect(c.u,c.v,c.w,c.h),new Vector2(.5f,.5f),c.ppu,0,SpriteMeshType.FullRect);
        return c;
    }
    void TrimLight(bool all){
        ++lightScene;
        fanCell=null;
        foreach(var p0 in paintPages){
            if(!p0.texture||!all&&lightScene-p0.last<2)continue;
            foreach(var c in p0.entries)if(c.sprite){DisposeInk(c.sprite);c.sprite=null;}
            DisposeInk(p0.texture);p0.texture=null;p0.fan=null;
        }
    }
    Color32 SectorInk(float along,float across){
        var c=fanCell??(fanCell=CellAt(509*4));
        int ix=FloorToInt((along-c.x)*c.ppu+c.w*.5f),iy=FloorToInt((across-c.y)*c.ppu+c.h*.5f);
        if((uint)ix>=c.w||(uint)iy>=c.h)return default;
        return c.page.fan[ix+iy*c.w];
    }
    internal void ScreenGlow(HudLayer layer,int key,float x,float y,float unit,float alpha=1){
        if(!effects||alpha<=0)return;
        for(int j=0;j<2;j++){
            var c=CellAt(key*4+j);if(c==null)continue;
            float amp=j==0?1:.82f+.18f*Sin(t*10+key);
            layer.Stamp(c.sprite,x+c.x*unit,y-c.y*unit,unit,unit,A(Color.white,Clamp01(amp*alpha)));
        }
    }
    void LightAt(int key,float x,float y,float opacity=1,int face=1,float sx=1,float sy=1,
                 float angle=0,int layer=-1,float drift=0){
        // The wing silhouette is part of the pose even on reduced effects.
        if((!effects&&key!=GlowKey.KWing)||opacity<=.001f||sx<=0||sy<=0||key<=0)return;
        float a=angle*Deg2Rad,cs=angle==0?1:Cos(a),sn=angle==0?0:Sin(a);
        int first=layer==1?2:0,last=layer==0?2:4;
        for(int slot=first;slot<last;slot++){
            var c=CellAt(key*4+slot);if(c==null)continue;
            float dx=c.x,dy=c.y,wx=sx,wy=sy,alpha=opacity;
            if((slot&1)!=0){
                float phase=g.visualTime*6.4f+key*2.13f+slot;
                float scatter=1+.031f*Sin(phase)+.096f*drift;
                dx=dx*scatter+.027f*Cos(phase*.7f);
                dy=dy*scatter+.046f*Sin(phase*.63f)+.12f*drift;
                wx*=scatter;wy*=scatter;
                alpha*=.90f+.17f*Sin(phase*1.71f);
            }
            dx*=sx*(face<0?-1:1);dy*=sy;
            Paint(c.sprite,x+dx*cs-dy*sn,y+dx*sn+dy*cs,wx,wy,A(Color.white,Clamp01(alpha)),face<0,angle);
        }
    }
    // Body, clothes, and the two moving translucent wings keep separate pivots.
    void SpiritWing(int layer,int face){
        if(g.glide<=0||g.transit!=null||g.b!=null&&g.b.transit)return;
        float age=3-g.glide,flap=Sin(10.472f*age),a=Clamp01(age/.06f)*Clamp01(g.glide/.075f);
        if(layer==0){
            LightAt(28,p.x-.55f*face,p.y+.68f,.87f+.11f*Cos(age*7),face,1,.99f+.04f*flap,layer:0);
            LightAt(GlowKey.KWing,p.x+.097f*face,p.y+.511f,.722f*a,face,.685f,.977f,
                    -(29.16f+12*flap)*face);
        }else{
            LightAt(GlowKey.KWing,p.x+.065f*face,p.y+.514f,a,face,1,1,
                    -(6.42f+14*flap)*face);
            LightAt(28,p.x-.55f*face,p.y+.68f,a,face,layer:1);
        }
    }
    static float BellCurve(float q,float peak=.24f){
        if(q<0||q>=1)return 0;
        return q<peak?SmoothStep(.22f,1,q/peak):1-SmoothStep(0,1,(q-peak)/(1-peak));
    }
    // CombatInk still decides exposure validity, direction, extent, interruption
    // and fallback. Only the artists' paint is selected here.
    bool LightExposure(int id,int frame,int length,float x,float y,int face,float sx,float sy,float rot,float alpha,int layer){
        if(!effects||g.Introducing)return false;
        int key=id;
        float motion=(float)frame/Max(1,length-1);
        float u=motion,fade=1,drift=u,ripple=Sin(g.visualTime*11f+x*.71f);
        if(id<100){
            if(id>=25&&id<=26||id>=28&&id<=34)return true;
            if(id>=35&&id<=41){
                float size=id==37?.52f:id==38?.89f:.74f;
                float k=(.77f+.23f*Clamp01(frame*.82f)+.15f*u)/size;
                LightAt(id,x,y,alpha*1.31f,face,sx*k,sy*k,rot,layer,u);
                return true;
            }
            if(id>34||id<10)return false;
            if(id<=13){
                float strike=Clamp01(frame/6f);
                alpha*=id==12?1.42f:1;
                fade=SmoothStep(.04f,1,strike);
                rot+=(id==11?-1:1)*face*Lerp(-17,6,Clamp01(frame/9f));
                sy*=Lerp(.55f,1,strike);
            }else if(id==14||id==20){
                fade=(1-InverseLerp(11,id==14?21:30,frame))*Lerp(.57f,1,Clamp01(frame/4f));
                sy*=.985f+.035f*ripple;
            }else if(id==15){
                if(frame<13)return false;
                fade=BellCurve((frame-13)/22f,.18f);sy*=Lerp(.63f,1,Clamp01((frame-13)/4f));
                drift=(frame-13)/16f;
            }else if(id==16){
                float r=Lerp(.38f,1,Clamp01(frame/3f));
                sx*=r;sy*=r;alpha*=1.25f;rot+=frame*face*.82f;
            }else if(id==17){
                fade=SmoothStep(.13f,1,frame/12f);
                if(frame>17){
                    float f=InverseLerp(17,36,frame);
                    fade*=Lerp(1,.84f,f);sx*=1-f*.17f;sy*=1-f*.21f;y-=.095f*f;
                }
                if(g.hitFlash<=0)alpha=1;
                if(frame>36){
                    float shift=InverseLerp(36,74,frame);
                    float shimmer=1+.046f*Sin((frame-36)*.195f);
                    sy*=shimmer;sx*=2-shimmer;
                    if(shift>0)LightAt(18,x,y+.095f,alpha*shift*.83f,face,1,1,0,layer);
                    fade*=1-shift;
                }
            }else if(id==18){
                alpha*=1.42f;sy*=1+.054f*ripple;sx*=1-.029f*ripple;
            }else if(id==19){fade=1-u*u;sy*=1-.27f*u;alpha*=1.51f;}
            else if(id>=21&&id<=24){
                fade=BellCurve(u,.19f);sx*=Lerp(.68f,1.17f,Clamp01(u*2.9f));
                sy*=Lerp(.81f,1.14f,Clamp01(u*2.6f));
            }else if(id==27)fade=InverseLerp(1,8,frame);
        }else if(id<300){
            if(id<150){
                fade=SmoothStep(.32f,1,Min(1,1.34f*u));sy*=.91f+.09f*u+.025f*ripple;
            }else if(id<175){
                if((id-150)%5==3){fade=Clamp01(.56f+frame*.15f);sy*=1+.04f*ripple;}
                else{fade=BellCurve(u*1.3f,.22f);rot+=face*(frame-4)*1.51f;}
            }else if(id<200){
                sx*=Lerp(.66f,1,Clamp01(frame*.2f));sy*=1+.035f*ripple;
            }else if(id<225){
                if(layer==0){key=id+25;fade=.44f*(1-u);}
                else{fade=BellCurve(u,.24f);sx*=.85f+.54f*u;sy*=.82f+.69f*u;layer=0;}
            }else if(id<250){fade=BellCurve(u,.23f);layer=0;}
            else if(id<275){fade=BellCurve(u,.3f);}
            else{fade=BellCurve(u,.23f);sy*=1-.4f*u;}
        }else{
            switch(id){
                case 300:case 301:case 309:
                    if(id==301)key=300;
                    fade=SmoothStep(.3f,1,u);break;
                case 302:case 311:case 500:
                    fade=SmoothStep(.33f,1,u);break;
                case 303:case 304:
                    fade=.58f+.42f*Sin(PI*u);sy*=1+.034f*ripple;break;
                case 308:key=307;fade=BellCurve(u,.18f);break;
                case 307:case 310:case 323:case 324:case 325:case 327:case 332:case 352:case 505:
                    fade=BellCurve(u,.19f);sy*=Lerp(.63f,1.09f,Clamp01(4*u));break;
                case 312:case 344:case 355:case 527:fade=BellCurve(u,.21f);break;
                case 313:case 343:case 501:case 522:case 523:sy*=1+.035f*ripple;break;
                case 329:fade=.51f+.49f*Sin(PI*u);break;
                case 331:fade=.53f+.47f*Sin(PI*u);break;
                case 337:alpha*=1.42f;fade=1-u*u;break;
                case 341:case 342:key=340;fade=id==342?.76f*(1-u):.65f+.35f*u;break;
                case 340:fade=.65f+.35f*u;break;
                case 346:fade=BellCurve(u,.2f);break;
                case 348:case 349:case 357:fade=.52f+.48f*Sin(PI*u);break;
                case 350:
                    if(g.b!=null)face=g.b.Facing;
                    fade=.5f+.5f*Sin(PI*u);break;
                case 354:fade=BellCurve(u,.28f);break;
                case 502:if(g.b==null||g.b.Plate(Abs(g.b.NeonPlateX(0)-x)<.05f?0:1)!=3)return false;break;
                case 503:fade=.65f+.35f*Sin(PI*u);break;
                case 504:fade=.26f+.74f*u;break;
                case 506:alpha*=1.5f;sy=1;fade=1-u*u;break;
                case 508:if(frame<40)return false;fade=1-InverseLerp(50,62,frame);break;
                case 524:case 525:if(frame<Battle.FireAt)return false;fade=1-InverseLerp(69,79,frame);break;
                case 528:
                    if(frame<Battle.FireAt){key=GlowKey.KNovaSeed;fade=.32f+.68f*u;}
                    else{fade=1-InverseLerp(65,77,frame);rot+=frame*1.9f;}
                    break;
                case 530:case 531:case 532:{
                    int start=id==530?42:37;
                    if(frame<start)return false;
                    fade=1-InverseLerp(start,length-1,frame);break;
                }
                case 533:case 534:
                    if(frame<42){
                        float progress=Clamp01(frame/41f);
                        float h=Lerp(.43f,1,progress);
                        LightAt(id,x,y+3.1f*(1-h),.39f+.43f*progress,face,h,h);
                        return false;
                    }
                    fade=1-InverseLerp(50,66,frame);break;
                case 535:if(frame<47)return false;face=-face;fade=1-InverseLerp(70,78,frame);break;
                default:return false;
            }
        }
        if(!brush.ContainsKey(key*4)&&!brush.ContainsKey(key*4+2))return false;
        LightAt(key,x,y,alpha*fade,face,sx,sy,rot,layer,drift);
        return true;
    }
}
}
