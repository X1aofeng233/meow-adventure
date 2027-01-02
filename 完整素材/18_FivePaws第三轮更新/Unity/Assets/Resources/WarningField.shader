// Bosses 02–05 use screen-space antialiasing. Market and exploration
// warnings retain their original two-pixel sampling and geometry.
Shader "FivePaws/WarningField" {
    Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off Lighting Off Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            struct Input { float4 pos:POSITION; float2 uv:TEXCOORD0; };
            struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Out vert(Input i) {
                Out o;
                o.pos=UnityObjectToClipPos(i.pos);
                o.uv=i.uv;
                return o;
            }
            float4 _Footprint, _Clock, _Sector, _Params;
            float4 _Blocks[16], _Path[96];
            float ridge(float dist,float width) { return saturate(1-abs(dist)/width); }
            float3 ramp(float s,bool cool) {
                float3 c0=cool?float3(9,66,77):float3(104,13,43);
                float3 c1=cool?float3(23,165,162):float3(224,25,62);
                float3 c2=cool?float3(32,203,206):float3(255,72,57);
                float3 c3=cool?float3(92,225,242):float3(255,143,73);
                float3 c4=cool?float3(177,250,255):float3(255,218,139);
                float3 c5=cool?float3(237,255,255):float3(255,250,210);
                float3 col=lerp(c0,c1,saturate(s));
                col=lerp(col,c2,saturate(s-1));
                col=lerp(col,c3,saturate(s-2));
                col=lerp(col,c4,saturate(s-3));
                return lerp(col,c5,saturate(s-4))/255;
            }
            // W01 uses the unsnapped fragment position. Distances along the
            // curve use world units so a steep chase has the same dash spacing.
            float4 pounce(float2 samplePos) {
                float px=_Params.y*2;
                float q=_Clock.x, elapsed=q*_Sector.w;
                bool locked=_Clock.y>.5;
                float pop=locked?saturate(1-(elapsed-_Sector.w+.5)/.16):0;
                float2 stretch=float2(1/_Sector.z,1);
                float best=1e6,along=0,band=1e6;
                float3 prev=_Path[0].xyz;
                [loop] for(int k=1;k<=24;k++){
                    float3 next=_Path[k].xyz;
                    float2 delta=samplePos-prev.xy, edge=next.xy-prev.xy;
                    float u=saturate(dot(delta,edge)/max(dot(edge,edge),1e-9));
                    float2 v=delta-edge*u;
                    float r=dot(v,v);
                    if(r<best){best=r;along=lerp(prev.z,next.z,u);}
                    edge*=stretch;delta*=stretch;
                    v=delta-edge*saturate(dot(delta,edge)/max(dot(edge,edge),1e-9));
                    band=min(band,dot(v,v));
                    prev=next;
                }
                float strength=locked?1:.55+.25*q;
                float a=saturate((_Sector.y*.5-sqrt(band))*px+.5)*(.065+.155*strength+.046*pop);
                float3 rgb=float3(.867,.224,.145);
                float2 offset=(samplePos-prev.xy)*px, halfBox=_Sector.xy*(.5*px);
                float2 rim=halfBox-abs(offset);
                float inside=min(rim.x,rim.y);
                float fill=saturate(inside+.5)*(locked?.255+.1*pop:.135);
                a+=fill*(1-a);
                float coord=rim.x<rim.y?offset.y+halfBox.y:offset.x+halfBox.x;
                float box=saturate((locked?1+.5*pop:.75)+.5-abs(inside));
                if(!locked)box*=.76*saturate(4-abs(frac((coord+2)/11)*11-5.5));
                rgb=lerp(rgb,float3(1,.7,.33),box);a=max(a,box);
                float dist=sqrt(best)*px, s=along*px, total=prev.z*px;
                float dash=saturate(7.5-abs(frac((s+3.5)/21)*21-10.5))*(.4+.6*strength);
                float3 gold=locked?float3(1,.88,.59):float3(1,.83,.54);
                float outline=dash*saturate(2.1-dist)*.82;
                rgb=lerp(rgb,float3(.98,.4,.23),outline);a=max(a,outline);
                float mark=dash*saturate(1.28+.175*pop-dist);
                rgb=lerp(rgb,gold,mark);a=max(a,mark);
                int count=total>415?3:total>200?2:total>78?1:0;
                [loop] for(int j=0;j<count;j++){
                    float at=frac(.1+j/(float)count+.65*elapsed)*total;
                    float fade=saturate(min(at/35,(total-at)/28));
                    float2 p=float2(s-at+5,dist-7),d=float2(10,-7);
                    float w=length(p-d*saturate(dot(p,d)/149));
                    float edge=fade*saturate(3-w)*.82;
                    float light=fade*saturate(2-w);
                    rgb=lerp(rgb,float3(.53,.23,.16),edge);
                    rgb=lerp(rgb,locked?float3(1,.92,.67):gold,light);
                    a=max(a,max(edge,light));
                }
                return float4(rgb,a);
            }
            // x is monotone in attack direction for both the vine and the
            // straight rush. Retrieve height, travelled distance and slope
            // between the original adjacent samples, including both ends.
            float3 pathAt(float x) {
                int lo=0,hi=(int)_Sector.z-1;
                [unroll] for(int i=0;i<7;i++){
                    int m=(lo+hi)>>1;
                    if(_Path[m].x*_Clock.w<x)lo=m; else hi=m;
                }
                float3 a=_Path[lo].xyz,b=_Path[hi].xyz;
                float dx=max(1e-6,(b.x-a.x)*_Clock.w);
                float u=(x-a.x*_Clock.w)/dx;
                return float3(lerp(a.yz,b.yz,saturate(u)),(u>=0 && u<=1)?(b.y-a.y)/dx:0);
            }
            float inkLine(float p,float w) {return saturate(w+.5-abs(p));}
            float dashes(float s,float period,float ink) {
                return inkLine((frac(s/period+.5)-.5)*period,.5*ink);
            }
            float4 smoothSweep(float2 pos,float px) {
                float q=_Clock.x,heat=_Clock.y,face=_Clock.w;
                float x=pos.x*face;
                float3 end=_Path[(int)_Sector.z-1].xyz;
                float from=_Path[0].x*face,to=end.x*face;
                float2 halfBox=_Sector.xy;
                // Slice the swept axis-aligned box at x. Its extrema occur
                // at the two ends of [x-w/2,x+w/2] or at the lowest sample.
                // A round brush here would narrow the warning on the climbs.
                float3 left=pathAt(x-halfBox.x),right=pathAt(x+halfBox.x);
                float3 low=left.x<right.x?left:right;
                float3 high=left.x<right.x?right:left;
                float bottom=low.x-halfBox.y;
                if(left.z<=0 && right.z>=0){
                    bottom=_Footprint.y;low.z=0;
                }
                float dLo=(pos.y-bottom)*rsqrt(1+low.z*low.z);
                float dHi=(high.x+halfBox.y-pos.y)*rsqrt(1+high.z*high.z);
                float dEnd=min(x-from,to-x)+halfBox.x;
                float sd=min(dEnd,min(dLo,dHi))*px;
                if(sd<-.55)return 0;
                float3 mid=pathAt(x);
                float along=mid.y*px,total=end.z*px;
                float height=abs(pos.y-mid.x)*px*rsqrt(1+mid.z*mid.z);
                float run=along/max(total,1);
                float gleam=ridge(run-.07-.91*smoothstep(0,1,q),.086);
                float rim=inkLine(sd-1,.93);
                float3 rgb=lerp(float3(.91,.12,.19),float3(1,.36,.18),gleam);
                float alpha=.115+.115*heat+.075*gleam+.19*exp(-.16*max(0,sd));
                rgb=lerp(rgb,lerp(float3(1,.38,.24),float3(1,.75,.38),gleam),rim);
                alpha=max(alpha,rim*(.68+.21*heat));
                float pen=dashes(along,21,13)*saturate(min(x-from,to-x)*px+.5);
                float core=inkLine(height,.85)*pen;
                float border=inkLine(height,1.65)*pen;
                float3 gold=lerp(float3(1,.78,.41),float3(1,.93,.68),heat);
                rgb=lerp(lerp(rgb,float3(.75,.19,.08),border),gold,core);
                alpha=max(alpha,border*(.58+.28*heat));
                int arrows=end.z>6.5?3:end.z>2?2:1;
                [loop] for(int j=0;j<arrows;j++){
                    float s=frac(.04+j/(float)arrows+(.35*q+.65*pow(saturate(q),1.64))*.91)*total;
                    float2 rel=float2(along-s+5,height-7);
                    float2 v=float2(10,-7);
                    float d=length(rel-v*saturate(dot(rel,v)/149));
                    float fade=saturate(min(s,total-s)/15);
                    float halo=fade*inkLine(d,3);
                    float arrow=fade*inkLine(d,1.72);
                    rgb=lerp(lerp(rgb,float3(.58,.13,.065),halo),float3(1,.94,.64),arrow);
                    alpha=max(alpha,halo*.96);
                }
                return float4(rgb,saturate(alpha)*saturate(sd+.5));
            }
            // Evaluate the same geometric primitives at the true fragment
            // position. The antialias fringe is one screen pixel wide.
            float4 smoothField(float2 uv){
                int shape=(int)_Params.x;
                float2 full=_Footprint.zw;
                float2 v=(uv-.5)*(full+1/_Params.y);
                float2 world=_Footprint.xy+.5*full+v;
                float px=rcp(max(1e-6,length(float2(ddx(v.x),ddy(v.x)))));
                float2 rim=(.5*full-abs(v))*px;
                float sd=min(rim.x,rim.y);
                if(shape==9)return float4(_Sector.rgb,_Sector.a*saturate(rim.x+.5)*saturate(rim.y+.5));
                [branch] if(shape==7)return smoothSweep(world,px);
                float2 at=saturate(v/full+.5);
                float q=_Clock.x,heat=_Clock.y;
                bool live=_Clock.z>.5,cold=shape==4;
                float focus=1-.16*smoothstep(0,.56,q)-.84*smoothstep(.16,1,q);
                float3 base=cold?float3(.075,.64,.67):float3(.93,.12,.21);
                float3 orange=cold?float3(.33,.91,.96):float3(1,.39,.19);
                float3 gold=cold?float3(.79,1,.99):float3(1,.86,.53);
                float gleam=0,accent=0,guide=0;
                if(shape==5||shape==6){
                    float r=length(v),radius=.5*full.x;
                    sd=(radius-r)*px;
                    if(shape==6){
                        float along=dot(v,_Sector.xy);
                        float across=abs(dot(v,float2(-_Sector.y,_Sector.x)));
                        float side=along*_Sector.z-across*_Sector.w;
                        sd=min(sd,px*min(side,min(10-abs(world.x),world.y)));
                        guide=inkLine(across*px,.72)*dashes(along*px,18,10)*saturate((radius-r)*px/10);
                        accent=inkLine((radius-r)*px-5,.67)*.65;
                    }else{
                        accent=inkLine(sd-4.5,.65)*.47;
                    }
                    float dist=abs((r-focus*radius)*px);
                    gleam=exp(-dist*.19)*.6+inkLine(dist,1.05)*.4;
                    guide=max(guide,inkLine(dist,.72)*.7);
                }else{
                    float u=_Clock.w<0?1-at.x:at.x;
                    float sweep=.05+.61*smoothstep(0,.76,q)+.34*smoothstep(.76,1,q);
                    float along=shape==2?1-at.y:u;
                    float perp=shape==2?at.x-.5:.36-at.y;
                    float front=(along-sweep+.405*perp*perp)*(shape==2?full.y:full.x)*px;
                    gleam=exp(-abs(front)*.085);
                    float foot=inkLine((at.y*full.y)*px-1.2,1.05);
                    accent=foot;
                    if(shape==3){
                        float r=length(2*at-1);
                        gleam=exp(-abs(r-focus)*10);
                        guide=inkLine((r-focus)*min(full.x,full.y)*px*.5,.8)*.6;
                    }else if(shape==-1||cold){
                        float2 axis=full.y>full.x?at.yx:at;
                        float wave=(axis.y-.48-(.1+.13*heat)*sin(axis.x*15-q*6))*min(full.x,full.y)*px;
                        guide=inkLine(wave,.78)*.72;
                        gleam=exp(-abs(wave)*.13);
                    }else{
                        guide=inkLine(front,1.04)*.55;
                    }
                    float cd=at.y*full.y*px;
                    if(shape==2)guide=max(guide,inkLine(rim.x-3,.75)*dashes(cd,21,13)*.7);
                }
                float edge=inkLine(sd-.92,.92);
                float alpha=live?.435+.12*gleam:.102+.123*heat+.125*gleam;
                alpha+=.17*exp(-max(0,sd)*.18);
                float3 rgb=lerp(base,orange,saturate(gleam*.75+edge+(live?.6:0)));
                rgb=lerp(rgb,gold,saturate(max(max(guide,accent),edge*(.11+.22*heat))));
                alpha=max(alpha,max(max(guide,accent)*.94,edge*(live?.98:.69+.20*heat)));
                return float4(rgb,saturate(alpha)*saturate(sd+.5));
            }
            float4 frag(Out i):SV_Target {
                [branch] if(_Params.z<-.5)return smoothField(i.uv);
                [branch] if(_Params.x==8)return pounce(_Footprint.xy+i.uv*_Footprint.zw);
                float2 size=max(1,round(_Footprint.zw*_Params.y));
                float2 cell=min(size-1,floor(i.uv*size));
                float2 uv=(cell+.5)/size;
                float2 world=_Footprint.xy+uv*_Footprint.zw;
                float q=_Clock.x, heat=_Clock.y, face=_Clock.w;
                bool live=_Clock.z>.5;
                int shape=(int)_Params.x;
                bool mob=_Params.z>.5;
                bool low=mob && uv.y<.5;
                if(low) {
                    [loop] for(int n=0;n<(int)_Params.w;n++) {
                        float4 b=_Blocks[n];
                        if(all(world>b.xy)&&all(world<b.zw))discard;
                    }
                }
                float2 rim=min(cell,size-cell-1);
                float edge=min(rim.x,rim.y);
                float alpha=.10+.17*heat, tint=1;
                float focus=1-.16*smoothstep(0,.56,q)-.84*smoothstep(.16,1,q);
                float glow=smoothstep(.6,1,q);
                bool cold=shape==4;
                if(shape==7) {
                    // Union of the actual sampled hitboxes, not a straight
                    // line between the endpoints of the pounce or swing.
                    float margin=-100;
                    [loop] for(int k=0;k<(int)_Sector.z;k++) {
                        float2 delta=_Sector.xy-abs(world-_Path[k].xy);
                        margin=max(margin,min(delta.x,delta.y));
                    }
                    if(margin<0)discard;
                    edge=margin*_Params.y;
                    float travel=face<0 ? 1-uv.x : uv.x;
                    float gleam=ridge(travel-.07-.91*smoothstep(0,1,q),.086);
                    alpha=.13+.14*heat+.14*gleam;
                    tint=1+.24*heat+.82*gleam;
                } else if(shape>=5) {
                    float2 d=2*uv-1;
                    float r=length(d);
                    if(r>1)discard;
                    float R=size.y*.5;
                    edge=min(edge,(1-r)*R);
                    if(shape==6) {
                        float forward=dot(d,_Sector.xy);
                        float crossDist=abs(dot(d,float2(-_Sector.y,_Sector.x)));
                        float limit=forward*_Sector.z-crossDist*_Sector.w;
                        if(limit<0 || abs(world.x)>10 || world.y<0)discard;
                        edge=min(edge,limit*R);
                        float vein=ridge(crossDist,.012)*(1-r);
                        alpha+=.15*vein;
                        tint+=vein;
                    }
                    float crest=ridge((r-focus)*R,1.5);
                    float core=ridge(r,.42+.21*glow);
                    alpha+=.12*pow(r,4)+.12*core+(.22+.2*heat)*crest+.06*glow;
                    tint+=.77*pow(r,4)+1.04*heat*core+2.51*crest;
                    if(live){alpha=.45+.18*core;tint=1.7+1.35*(1-r)+.8*core;}
                } else {
                    float u=face<0 ? 1-uv.x : uv.x;
                    float v=mob ? 2*(1-uv.y) : 1-uv.y;
                    float foot=pow(saturate(1-abs(1-v)/.43),2);
                    float along=shape==2?v:u;
                    float bend=shape==2?uv.x-.5:v-.64;
                    float rake=.05+.61*smoothstep(0,.76,q)+.34*smoothstep(.76,1,q);
                    float cut=along-rake+.405*bend*bend;
                    float flare=ridge(cut,max(.045,1.2/(shape==2?size.y:size.x)));
                    float strength=saturate(.5-cut*6);
                    if(shape==3) {
                        float r=length(uv*2-1);
                        float band=ridge(r-focus,.065+1.15/max(7,size.y));
                        float light=ridge(uv.x*2-1,.14+.41*q);
                        alpha+=.32*foot+.22*light*ridge(v-.82+.13*heat,.18)+.24*band+.08*strength;
                        tint+=1.42*foot+.6*light+2.2*band+heat*.6;
                    } else if(shape==4 || shape==-1) {
                        float2 axis=size.y>size.x?uv.yx:uv;
                        float foam=ridge(axis.y-.48-(.1+.13*heat)*sin(axis.x*15-q*6),.12);
                        alpha+=.24*foot+.21*foam+.09*heat;
                        tint+=1.42*foot+1.5*foam+.3*heat;
                    } else {
                        float ankle=foot*(.65+.35*ridge(u-.9,.24));
                        alpha+=.15*strength+.43*ankle+.2*flare+.04*heat;
                        tint+=1.58*ankle+.44*strength+flare*(1.32+.8*heat);
                        if(shape==1) {
                            float wake=ridge(v-.81-.06*sin(u*8-q*7),.055);
                            alpha+=wake*.23;tint+=wake*.93;
                        }
                    }
                    if(v<.2 && shape!=2)alpha*=.68;
                    if(live){alpha=.38+.18*foot;tint=1.9+.91*foot+.23*strength;}
                    if(low){alpha*=.46;tint*=.72;}
                    if(v<=1 && 1-v< (mob?2:1)/size.y){alpha=.8+.19*heat;tint=2.21+heat*1.32;}
                }
                float side=shape>=5?.71:rim.x<1?.44:.2;
                float contour=saturate(1-edge*.74);
                alpha=max(alpha,(side+.19*heat+(live?.16:0))*contour*(low?.46:1));
                tint=max(tint,(1.38+heat*1.28+.68*glow)*contour);
                return float4(ramp(tint,cold),saturate(alpha));
            }
            ENDCG
        }
    }
}
