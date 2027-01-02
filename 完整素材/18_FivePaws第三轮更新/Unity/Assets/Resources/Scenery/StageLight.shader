Shader "FivePaws/StageLight" {
    Properties {
        [PerRendererData] _MainTex ("Sprite",2D)="white" {}
        [HideInInspector] _Color ("Tint", Color)=(1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer", Color)=(1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector)=(1,1,1,1)
        _Relight ("Signed light adjustment",2D)="gray" {}
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex StageVert
            #pragma fragment StageFrag
            #include "UnitySprites.cginc"
            sampler2D _Relight;
            float4 _From, _To, _Grid;
            float4x4 _ToRoom;
            struct stage_v2f {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 probes : TEXCOORD1;
                fixed4 color : COLOR0;
            };
            stage_v2f StageVert(appdata_t v) {
                stage_v2f o;
                float4 pos=mul(unity_ObjectToWorld,UnityFlipSprite(v.vertex,_Flip));
                o.vertex=UnityWorldToClipPos(pos.xyz);
                float2 p=mul(_ToRoom,pos).xy;
                // Apply only light in authored world space. Keep each sprite's mesh,
                // UVs, alpha, flip, vertex position and the camera projection intact.
                float4 d=p.xyxy-float4(_From.xy,_To.xy);
                o.probes=d*(float4(1,-1,1,-1)*_Grid.z)+float4(640,360,640,360);
                o.uv=v.texcoord;
                o.color=v.color*_RendererColor*_Color;
                return o;
            }
            float3 LightAt(float2 p,float2 tile){
                const float2 size=float2(1280,720);
                float2 valid=step(0,p)*step(p,size);
                float2 uv=(tile+clamp(p,.5,size-.5)/size)*_Grid.xy;
                uv.y=1-uv.y;
                return (tex2D(_Relight,uv).rgb-128.0/255.0)*(valid.x*valid.y);
            }
            fixed4 StageFrag(stage_v2f i):SV_Target{
                fixed4 c=SampleSpriteTexture(i.uv);
                float3 delta=LightAt(i.probes.xy,_From.zw);
                if(_Grid.w>0)delta=lerp(delta,LightAt(i.probes.zw,_To.zw),_Grid.w);
                fixed a=c.a*i.color.a;
                return fixed4(saturate(c.rgb+delta)*i.color.rgb*a,a);
            }
            ENDCG
        }
    }
}