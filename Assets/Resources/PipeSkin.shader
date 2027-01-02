Shader "FivePaws/PipeSkin" {
    Properties {
        _MainTex ("Aseprite",2D)="white" {}
        _PipeFinish ("Soft painted pipe",2D)="black" {}
        _Pulse ("Distance and travel amplitude",Vector) = (-2,0,1,0)
        _Tint ("Power", Color)=(1,1,1,1)
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Lighting Off Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local __ PAWS_PIPE_FINISH
            #include "UnityCG.cginc"
            struct appdata { float4 pos:POSITION; float2 uv:TEXCOORD0; float2 normal:TEXCOORD1; float2 paint:TEXCOORD2; };
            struct v2f { float4 pos:SV_POSITION; float3 data:TEXCOORD0; float2 paint:TEXCOORD1; };
            sampler2D _MainTex, _PipeFinish;
            float4 _Pulse, _Tint;
            v2f vert(appdata v) {
                v2f o;
                float delta=v.uv.x-_Pulse.x;
                // Compact C1 displacement. Only this travelling section widens.
                float d=saturate(1-1.17*delta*delta);
                float wave=d*d*_Pulse.y;
                v.pos.xy+=v.normal*.105*wave;
                o.pos=UnityObjectToClipPos(v.pos);
                o.paint=v.paint;
                o.data=float3(v.uv.x*_Pulse.z,v.uv.y,wave);
                return o;
            }
            fixed4 frag(v2f i):SV_Target {
                float2 uv=float2(frac(i.data.x),1-(.35+47.3*i.data.y)/128);
                fixed4 ink=tex2D(_MainTex,uv)*_Tint;
                #if defined(PAWS_PIPE_FINISH)
                // Each state already includes its own color. Retain the original
                // silhouette and fall back to atlas ink at subpixel cut edges.
                fixed4 paint=tex2D(_PipeFinish,i.paint);
                ink.rgb=lerp(ink.rgb,paint.rgb,paint.a);
                #endif
                float bevel=smoothstep(.05,.16,min(i.data.y,1-i.data.y));
                ink.rgb=lerp(ink.rgb,float3(1,.84,.36),i.data.z*bevel*.56);
                return ink;
            }
            ENDCG
        }
    }
}
