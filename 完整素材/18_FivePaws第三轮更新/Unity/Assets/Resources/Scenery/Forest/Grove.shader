Shader "FivePaws/GroveLight" {
    Properties {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        _Lake ("Moon pool", Float) = 0
        _Relight ("Signed diffuse light", 2D) = "gray" {}
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex GroveVert
            #pragma fragment GroveFrag
            #pragma target 3.0
            #include "UnitySprites.cginc"
            sampler2D _Relight;
            float _Lake, _Weight;
            float4 _From, _To;
            struct grove_v2f {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 samplePos : TEXCOORD1;
                fixed alpha : COLOR0;
            };
            grove_v2f GroveVert(appdata_t v) {
                grove_v2f o;
                float3 pos = mul(unity_ObjectToWorld, UnityFlipSprite(v.vertex, _Flip)).xyz;
                float2 scale = float2(1,-1) * lerp(64,720.0/15.3,_Lake);
                // Project the mesh into both neighbouring illumination regions.
                // Only the cutout itself follows the camera's pixel grid.
                float4 delta = pos.xyxy - float4(_From.xy,_To.xy);
                o.samplePos = floor(delta*scale.xyxy+.5)+float4(640,360,640,360);
                pos.xy = _WorldSpaceCameraPos.xy + floor((pos.xy-_WorldSpaceCameraPos.xy)*scale+.5)/scale;
                o.clip = UnityWorldToClipPos(pos);
                o.uv = v.texcoord;
                o.alpha = v.color.a * _RendererColor.a * _Color.a;
                return o;
            }
            float3 SampleLight(float2 p, float2 cell) {
                float2 size = float2(1280,720);
                float2 edge = min(p,size-p);
                float gate = smoothstep(0,10,min(edge.x,edge.y));
                float2 uv = (cell + clamp(p,.5,size-.5)/size)/lerp(float2(3,2),float2(1,1),_Lake);
                uv.y = 1 - uv.y;
                return (tex2D(_Relight,uv).rgb - 128.0/255.0)*gate;
            }
            fixed4 GroveFrag(grove_v2f i) : SV_Target {
                fixed4 c=SampleSpriteTexture(i.uv);
                float3 delta=SampleLight(i.samplePos.xy,_From.zw);
                if (_Weight>0) delta=lerp(delta,SampleLight(i.samplePos.zw,_To.zw),_Weight);
                fixed alpha=c.a*i.alpha;
                return fixed4(saturate(c.rgb+delta)*alpha,alpha);
            }
            ENDCG
        }
    }
}