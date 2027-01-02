using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    // V2 uses the original Aseprite sheet. Ranges come from this tick's
    // collision samples. Only the highlight and the small cels are animated.
    Texture2D plumeSheet;
    readonly Sprite[] plumeCels=new Sprite[14*8];
    readonly List<(Vector2 pos,float q,bool locked)> warnTargets=new List<(Vector2,float,bool)>(4);
    readonly List<SpriteRenderer> fields=new List<SpriteRenderer>(8);
    readonly Vector4[] blocked=new Vector4[16], sweepBoxes=new Vector4[96];
    Material fieldMaterial;
    MaterialPropertyBlock fieldProps;
    int fieldCount;
    // Keep the market boss and exploration warnings on their original renderer.
    bool SmoothBossWarnings => g.b!=null && g.L>=2 && g.L<=5;

    void WarningRect(float x,float y,float w,float h,Color color,float angle=0){
        if(!SmoothBossWarnings){RectAt(x,y,w,h,color,angle);return;}
        if(w<=0||h<=0||color.a<=0)return;
        Field(9,x,y-h*.5f,w,h,0,false,false,sector:color,angle:angle);
    }
    void WarningLine(float x,float y,float ex,float ey,float width,Color color,bool dashed=false,bool pixelated=false){
        if(pixelated||!SmoothBossWarnings){Line(x,y,ex,ey,width,color,dashed);return;}
        float dx=ex-x,dy=ey-y,len=Sqrt(dx*dx+dy*dy);
        int n=dashed?Max(1,CeilToInt(len/.34f)):1;
        float angle=Atan2(dy,dx)*Rad2Deg;
        for(int j=0;j<n;j++){
            float u=(j+.5f)/n;
            WarningRect(x+u*dx,y+u*dy,len/n*(dashed?.62f:1),width,color,angle);
        }
    }

    void ResetWarnings(){
        for(int n=0;n<fieldCount;n++)fields[n].enabled=false;
        fieldCount=0;
        warnTargets.Clear();
    }
    void ReleaseWarnings(){
        foreach(var cel in plumeCels)if(cel)Destroy(cel);
        if(plumeSheet)Destroy(plumeSheet);
        if(fieldMaterial)Destroy(fieldMaterial);
    }
    void WarnStamp(int col,float x,float y,float w,float h,float q,float alpha=1,float degrees=0,int face=1){
        if(alpha<=0||!Seen(x,y,Max(w,h)))return;
        if(!plumeSheet){
            var src=Resources.Load<TextAsset>("WarningPlumes");
            plumeSheet=new Texture2D(2,2,TextureFormat.RGBA32,false);
            if(!src||!plumeSheet.LoadImage(src.bytes,true)||plumeSheet.width!=384||plumeSheet.height!=560)
                throw new System.IO.InvalidDataException("Missing or invalid warning sheet");
            plumeSheet.filterMode=FilterMode.Point;
            plumeSheet.wrapMode=TextureWrapMode.Clamp;
        }
        int row=q<=1?RoundToInt(7*Clamp01(q)):8+RoundToInt(5*Clamp01(q-1));
        int n=row*8+col;
        if(!plumeCels[n])plumeCels[n]=Sprite.Create(plumeSheet,new Rect(col*48,(13-row)*40,48,40),
            Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
        Paint(plumeCels[n],x,y,w/48,h/40,A(Color.white,Clamp01(alpha)),face<0,degrees);
    }
    static float WarningHeat(float q,bool locked,bool live=false){
        return live?1:Clamp01(.18f+.34f*SmoothStep(0,1,q)+.38f*SmoothStep(0,1,(q-.6f)/.4f)+(locked?.16f:0));
    }
    void Field(int shape,float x,float y,float w,float h,float q,bool locked,bool live,
               int face=1,bool mob=false,Vector4 sector=default,float angle=0){
        if(w<=0||h<=0)return;
        if(shape!=9 && (Abs(x-cx)>hw+w*.5f||Abs(y+h*.5f-cy)>hh+h*.5f))return;
        if(!fieldMaterial){
            var shader=Resources.Load<Shader>("WarningField");
            if(!shader||!shader.isSupported)throw new System.InvalidOperationException("WarningField shader unavailable");
            fieldMaterial=new Material(shader);
            fieldProps=new MaterialPropertyBlock();
        }
        if(fieldCount==fields.Count){
            var sr=new GameObject("Warning field "+fieldCount).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform,false);
            sr.sprite=white;
            sr.sharedMaterial=fieldMaterial;
            fields.Add(sr);
        }
        var renderer=fields[fieldCount++];
        renderer.enabled=true;
        renderer.sortingOrder=drawOrder++;
        bool smooth=SmoothBossWarnings&&!mob;
        // Extra raster space for the two fractional edge pixels. The actual
        // footprint, including all hit widths, is passed through untouched.
        float pad=smooth?2*hh/360:0;
        renderer.transform.localScale=new Vector3(w+pad,h+pad,1);
        renderer.transform.localRotation=angle==0?Quaternion.identity:Quaternion.Euler(0,0,angle);
        renderer.transform.position=new Vector3(x,y+h*.5f,0);
        var bounds=new Vector4(x-w*.5f,y,w,h);
        int count=0;
        if(mob){
            // Only the lower half of a foot-based hitbox can be obscured by
            // solid tiles. One-way platforms never block the lower half.
            foreach(var tile in g.tiles){
                if(tile.one)continue;
                var b=new Vector4(tile.x+.001f-Motor.Radius,tile.y-tile.h+.001f-Motor.Height,
                                  tile.x2-.001f+Motor.Radius,tile.y-.001f);
                if(b.z<=bounds.x||b.x>=bounds.x+w||b.w<=y||b.y>=y+.5f*h)continue;
                blocked[count++]=b;
                if(count==blocked.Length)break;
            }
        }
        q=Clamp01(q);
        fieldProps.Clear();
        fieldProps.SetVector("_Footprint",bounds);
        float heat=shape==8?(locked?1:0):WarningHeat(q,locked,live);
        fieldProps.SetVector("_Clock",new Vector4(q,heat,live?1:0,face));
        fieldProps.SetVector("_Params",new Vector4(shape,180f/hh,mob?1:smooth?-1:0,count));
        fieldProps.SetVector("_Sector",sector);
        if(count>0)fieldProps.SetVectorArray("_Blocks",blocked);
        if(shape==7||shape==8)fieldProps.SetVectorArray("_Path",sweepBoxes);
        renderer.SetPropertyBlock(fieldProps);
    }
    void WarnBox(string kind,float x,float y,float w,float h,float q,bool locked,bool live=false,int face=1,bool mob=false){
        if(w<=0||h<=0)return;
        q=Clamp01(q);
        int shape=kind=="dash"?1:kind=="vertical"||kind=="drop"?2:kind=="area"?3:
                  kind=="steam"||kind=="plate"?4:kind=="wave"?-1:0;
        Field(shape,x,y,w,h,q,locked,live,face,mob);
        if(mob){h*=.5f;y+=h;}
        float heat=WarningHeat(q,locked,live);
        var rim=shape==4?C(0xBCFFF4):C(0xFFDE97);
        float px=hh/360;
        for(int side=-1;side<=1;side+=2){
            float at=x+side*(w-px)*.5f;
            float a=Min(.35f,h*(.22f+.28f*heat)),b=Min(.19f,w*.145f);
            var c=A(rim,.55f+.4f*heat);
            WarningLine(at,y,at,y+a,px,c,pixelated:mob);
            WarningLine(at,y+px/2,at-side*b,y+px/2,px,c,pixelated:mob);
            if(effects)Halo(at,y,Min(.76f,h),A(shape==4?Ice:Fire,.3f+.23f*heat));
        }
        if(live)return;
        if(shape==1){
            int count=w>5?3:2;
            for(int j=0;j<count;j++){
                float u=Repeat(.06f+j/(float)count+.76f*q*(.39f*q+.61f),1);
                float s=Min(w*.38f,Clamp(h*.88f,.33f,.91f));
                WarnStamp(1,x+face*(w-s)*(u-.5f),y+.43f*h,s,s*.84f,q,.32f+.64f*Sin(PI*u),0,face);
            }
        }else if(kind=="melee"||kind=="vertical"){
            float ease=SmoothStep(0,1,q);
            if(kind=="vertical")WarnStamp(7,x,y+h*.5f,h*.96f,w*.82f,q,.51f+.3f*heat,-110);
            else{
                float s=Min(w*.56f,h*1.33f);
                WarnStamp(0,x+face*w*(-.23f+.4f*ease),y+.45f*h,s,Min(s*.84f,h*.94f),ease,
                    SmoothStep(0,1,q/.32f)*(.36f+.63f*heat),-6*face,mob?-face:face);
                WarnStamp(7,x+face*w*.04f,y+.48f*h,w*.84f,h*1.1f,ease,.22f+.46f*heat,mob?180:0,mob?-face:face);
            }
        }else if(kind=="drop"||kind=="steam"){
            for(int j=0;j<5;j++){
                float u=Repeat(j*.2f+.46f*q+.6f*q*q,1);
                if(kind=="drop")WarnStamp(1,x,y+(h-.5f)*(1-u)+.25f,.58f,.41f,q,.44f+.5f*heat,-90);
                else WarningRect(x+.07f*(j-2),y+h*u,.032f,.16f,A(rim,.51f));
            }
        }else if(effects&&shape==3)Halo(x,y+.08f,w*.62f,A(Fire,.14f+.2f*heat));
    }

    void WarnCircle(float x,float y,float radius,float q,bool locked,bool live=false){
        Field(5,x,y-radius,radius*2,radius*2,q,locked,live);
        for(int j=0;j<6;j++){
            float a=j*PI/3+q*.47f+x*.31f;
            float dx=Cos(a),dy=Sin(a),r=radius*(.98f-.16f*q);
            WarningLine(x+r*dx,y+r*dy,x+(r-.09f)*dx,y+(r-.09f)*dy,.038f,C(0xFFDE97,.78f));
        }
        WarnStamp(3,x,y,.56f,.46f,q,.88f);
    }
    void WarnFan(float x,float y,float radius,float angle,float half,float q,bool locked,bool live=false){
        Field(6,x,y-radius,2*radius,2*radius,q,locked,live,1,false,new Vector4(Cos(angle),Sin(angle),Sin(half),Cos(half)));
        if(!effects||live)return;
        for(int n=0;n<3;n++){
            float u=Repeat(.11f+n*.34f+q*.92f,1);
            float ax=x+Cos(angle)*u*radius,ay=y+Sin(angle)*u*radius;
            if(Abs(ax)<9.7f&&ay>.22f)WarnStamp(4,ax,ay,.58f,.21f,q,.65f*Sin(PI*u),angle*Rad2Deg);
        }
    }
    void WarnPath(Vector2[] points,float w,float h,float q,bool locked){
        int count=points.Length;
        if(count==0)return;
        Vector2 lo=points[0],hi=lo;
        float distance=0;
        for(int j=0;j<count;j++){
            var v=points[j];
            lo=Vector2.Min(lo,v);hi=Vector2.Max(hi,v);
            if(j>0)distance+=Vector2.Distance(v,points[j-1]);
            sweepBoxes[j]=new Vector4(v.x,v.y+.5f*h,distance,0);
        }
        int face=points[count-1].x>=points[0].x?1:-1;
        Field(7,(lo.x+hi.x)/2,lo.y,hi.x-lo.x+w,hi.y-lo.y+h,q,locked,false,face,false,new Vector4(.5f*w,.5f*h,count,0));
        int arrows=distance>6.5f?3:distance>2?2:1;
        for(int i=0;!SmoothBossWarnings && i<arrows;i++){
            float u=Repeat(.04f+i/(float)arrows+(.35f*q+.65f*Pow(Clamp01(q),1.64f))*.91f,1);
            float d=distance*u;
            for(int j=1;j<count;j++){
                Vector2 step=points[j]-points[j-1];
                float l=step.magnitude;
                if(d>l){d-=l;continue;}
                Vector2 pos=points[j-1]+step*(d/Max(.0001f,l))+new Vector2(0,.46f*h);
                WarnStamp(1,pos.x,pos.y,.86f,.69f,q,.9f,Atan2(step.y,step.x)*Rad2Deg);
                break;
            }
        }
        var end=points[count-1];
        WarnStamp(3,end.x,end.y+.46f*h,.78f,.66f,q,.67f+.31f*q);
    }


    void WarnRay(float x,float y,float ex,float ey,float q,bool locked,float targetDistance=-1,string kind="shot"){
        Vector2 a=new Vector2(x,y),d=new Vector2(ex-x,ey-y);
        float length=d.magnitude;
        if(length<.015f)return;
        d/=length;
        q=Clamp01(q);
        float angle=Atan2(d.y,d.x)*Rad2Deg,heat=WarningHeat(q,locked),pixel=hh/360;
        bool feather=kind=="feather",multi=feather||kind=="star"||kind=="second";
        Color color=C(feather?0xD28BFF:kind=="second"?0xFFB038:0xFF493E);
        Color light=C(feather?0xFCE5FF:locked?0xFFF0AD:0xFFB565);
        if(multi){
            float start=Min(.36f,length*.47f);
            WarningLine(x+d.x*start,y+d.y*start,ex,ey,pixel,A(color,.26f+.29f*heat));
            float u=Repeat(.03f+Repeat(.26f+angle*Deg2Rad*4.39f,1)*.6f+q*(.48f+.58f*q),1);
            Vector2 at=a+d*Lerp(start,length,u);
            float dist=Min(.31f,(at-a).magnitude);
            WarningLine(at.x-d.x*dist,at.y-d.y*dist,at.x,at.y,pixel,A(light,.72f*Sin(PI*u)));
            if(effects&&feather)WarnStamp(6,at.x,at.y,.61f,.48f,q,Sin(PI*u),angle);
            else WarningRect(at.x,at.y,pixel*2,pixel*2,A(light,Sin(PI*u)),45);
            WarningRect(ex,ey,pixel*3,pixel*3,A(color,.9f),45);
            WarningRect(ex,ey,pixel*1.6f,pixel*1.6f,light,45);
            return;
        }
        // Ordinary enemies can also appear in the fifth boss's cabins.
        bool ordinary=kind!="guard";
        WarningLine(x,y,ex,ey,pixel*3,C(0x75162A,.48f),pixelated:ordinary);
        WarningLine(x,y,ex,ey,pixel*2,A(color,.34f+.44f*heat),pixelated:ordinary);
        WarningLine(x,y,ex,ey,pixel,A(light,.29f+.49f*heat),pixelated:ordinary);
        int total=length>7.25f?3:length>3.5f?2:1;
        for(int j=0;j<total;j++){
            float u=Repeat(.03f+j/(float)total+.8f*q+.38f*q*q,1);
            float w=Min(length*.5f,Clamp(length*.136f,.43f,1.18f));
            Vector2 pos=a+d*Lerp(w*.5f,length-w*.5f,u);
            float fade=Sqrt(Max(0,Sin(PI*u)));
            if(effects)WarnStamp(4,pos.x,pos.y,w,.48f*w,q,fade,angle);
            if(length>.5f)WarnStamp(1,pos.x,pos.y,.41f,.34f,q,fade*.93f,angle);
        }
        if(targetDistance>=0&&targetDistance<=length+.001f){
            Vector2 goal=a+d*targetDistance;
            Vector2 cursor=a+d*(targetDistance*(1-.92f*Pow(1-Clamp01(q/.83f),3)));
            WarningLine(x,y,cursor.x,cursor.y,pixel,C(0xFFDEB0,locked?.62f:.33f),pixelated:ordinary);
            warnTargets.Add((goal,q,locked));
        }
        WarningLine(ex-d.y*.085f,ey+d.x*.085f,ex+d.y*.085f,ey-d.x*.085f,pixel,light,pixelated:ordinary);
        WarnStamp(3,ex,ey,.47f,.38f,q,.92f);
    }
    void DrawWarningTargets(){
        foreach(var marker in warnTargets){
            float x=marker.pos.x,y=marker.pos.y;
            float s=Clamp(hh*.133f,.74f,1.05f)*(marker.locked?.93f:1);
            if(effects)Halo(x,y,s*1.3f,A(Fire,marker.locked?.35f:.18f));
            WarnStamp(2,x,y,s,.84f*s,marker.q,marker.locked?1:.82f);
            if(marker.locked)WarnStamp(3,x,y,.29f,.24f,marker.q,.7f);
        }
    }
    void WarnBeam(float x,float y,float w,float h,float q,bool live){
        bool vertical=h>w;
        float span=vertical?w:h,dist=vertical?h:w;
        float core=live?span*.58f:Min(span,hh/360);
        float deg=vertical?90:0;
        Color line=C(live?0xFFFCE6:0xFF5445);
        q=Clamp01(q);
        WarningRect(x,y,w,h,C(live?0xFF592D:0xFC2347,live?.9f:.13f+.26f*q));
        if(live)WarningRect(x,y,dist,span*.87f,C(0xFF9C5A),deg);
        WarningRect(x,y,dist,core,line,deg);
        for(int side=-1;side<=1;side+=2){
            float end=side*.5f*dist;
            float lead=end*(1-SmoothStep(0,1,q)),tail=end*(1-SmoothStep(0,1,q-.17f));
            if(!live)WarningRect(x+(vertical?0:(lead+tail)*.5f),y+(vertical?(lead+tail)*.5f:0),
                Abs(tail-lead),core,C(0xFFF0CE,.87f),deg);
            float ax=x+(vertical?0:end),ay=y+(vertical?end:0);
            Halo(ax,ay,.64f,A(Fire,live?.58f:.25f));
            WarnStamp(3,ax,ay,.5f,.41f,q,.92f);
        }
    }
}
}
