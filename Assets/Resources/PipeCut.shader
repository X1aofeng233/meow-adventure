Shader "FivePaws/PipeCut" {
    Properties {
        [PerRendererData] _MainTex ("Sprite",2D)="white" {}
        _Color ("Tint", Color)=(1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color)=(1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector)=(1,1,1,1)
        _RimY ("Near rim", Float)=0
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off Lighting Off Blend One OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnitySprites.cginc"
            float _RimY;
            struct cutout { float4 pos:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; float2 world:TEXCOORD1; };
            cutout vert(appdata_t v) {
                cutout o;
                v.vertex=UnityFlipSprite(v.vertex,_Flip);
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord;o.color=v.color*_Color*_RendererColor;
                o.world=mul(unity_ObjectToWorld,v.vertex).xy;
                return o;
            }
            fixed4 frag(cutout i):SV_Target {
                fixed4 c=SampleSpriteTexture(i.uv)*i.color;
                clip(i.world.y-_RimY);
                c.rgb*=c.a;
                return c;
            }
            ENDCG
        }
    }
}
