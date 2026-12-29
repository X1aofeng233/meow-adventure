// Analytic warning footprints, sampled on a two-pixel grid. The geometry
// stays fixed while the bright interior edge advances towards the hit.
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
            float4 frag(Out i):SV_Target {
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
