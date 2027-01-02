Shader "FivePaws/MoonlitTimber" {
    Properties {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        _Court ("Courtyard", Float) = 0
        _Bounce ("Local bounce", 2D) = "gray" {}
        _Relight ("Signed diffuse light", 2D) = "gray" {}
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex MarketVert
            #pragma fragment MarketFrag
            #pragma target 3.0
            #include "UnitySprites.cginc"
            sampler2D _Relight, _Bounce;
            float4 _Exposure;
            float _Court;
            struct market_v2f {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 light : TEXCOORD1;
                fixed alpha : COLOR0;
            };
            market_v2f MarketVert(appdata_t v){
                market_v2f o;
                float3 p = mul(unity_ObjectToWorld, UnityFlipSprite(v.vertex, _Flip)).xyz;
                // Pixel snapping is local to S01 scenery. The camera, sprite transforms
                // and physics keep their full subpixel coordinates.
                float2 scale = float2(1,-1) * (720.0 / lerp(10.8,10.9,_Court));
                float2 origin = lerp(float2(600,1080),float2(640,360 + 2.6*720.0/10.9),_Court);
                float2 edge = floor(p.xy*scale + origin + 0.5);
                float2 eye = _WorldSpaceCameraPos.xy*scale + origin;
                p.xy = _WorldSpaceCameraPos.xy + (edge - floor(eye + 0.5)) / scale;
                o.clip = UnityWorldToClipPos(p);
                o.uv = v.texcoord;
                float4 rect = lerp(float4(192,468,6754,753),float4(0,0,1280,720),_Court);
                o.light = (edge - rect.xy) / rect.zw;
                o.light.y = 1 - o.light.y;
                o.alpha = v.color.a * _RendererColor.a * _Color.a;
                return o;
            }
            float3 Bounce(float2 p, float2 origin, float2 cell) {
                float2 uv = (p - origin) / float2(1280,720);
                float2 border = float2(.5/1280,.5/720);
                float2 atlas = (cell+clamp(uv,border,1-border))*.5;
                atlas.y = 1 - atlas.y;
                return tex2D(_Bounce,atlas).rgb - 128.0/255.0;
            }
            fixed4 MarketFrag(market_v2f i) : SV_Target {
                // Diffuse term only. Keep the original cutout alpha and do not
                // multiply the prelit artwork by the old evening RGB tint.
                fixed4 c=SampleSpriteTexture(i.uv);
                float3 correction=tex2D(_Relight,i.light).rgb - 128.0/255.0;
                float inside=all(saturate(i.light)==i.light) ? 1 : 0;
                if (_Court<.5 && dot(_Exposure,float4(1,1,1,1))>0) {
                    float2 p=float2(i.light.x,1-i.light.y)*float2(6754,753)+float2(192,468);
                    correction += _Exposure.x*Bounce(p,float2(2317,539),float2(0,0))
                                + _Exposure.y*Bounce(p,float2(2980,619),float2(1,0))
                                + _Exposure.z*Bounce(p,float2(2704,398),float2(0,1))
                                + _Exposure.w*Bounce(p,float2(3377,171),float2(1,1));
                }
                fixed alpha=c.a*i.alpha;
                return fixed4(saturate(c.rgb+inside*correction)*alpha,alpha);
            }
            ENDCG
        }
    }
}