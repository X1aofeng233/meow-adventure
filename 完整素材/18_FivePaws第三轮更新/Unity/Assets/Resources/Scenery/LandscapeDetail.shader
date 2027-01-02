Shader "FivePaws/LandscapeDetail" {
    Properties {
        [PerRendererData] _MainTex ("Backdrop", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        _Detail ("Detail", Range(0,1.5)) = 1
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex PlateVert
            #pragma fragment PlateFrag
            #include "UnityCG.cginc"
            float4 _MainTex_TexelSize;
            fixed4 _Color, _RendererColor;
            fixed2 _Flip;
            float _Detail;
            // Sample paintings smoothly at non-integer window scales. Sprite
            // assets, atlas import settings and pixel-art samplers are untouched.
            #if defined(SHADER_API_D3D11) || defined(SHADER_API_METAL) || defined(SHADER_API_VULKAN)
                Texture2D _MainTex;
                SamplerState landscape_linear_clamp_sampler;
                #define TAP(q) _MainTex.Sample(landscape_linear_clamp_sampler,q)
            #else
                sampler2D _MainTex;
                #define TAP(q) tex2D(_MainTex,q)
            #endif
            struct interpolant {
                float4 vertex:SV_POSITION;
                float2 uv:TEXCOORD0;
                fixed4 color:COLOR;
            };
            interpolant PlateVert(appdata_full v) {
                interpolant o;
                v.vertex.xy*=_Flip;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                o.color=v.color*_Color*_RendererColor;
                return o;
            }
            float Y(float3 rgb) { return dot(rgb,float3(.23,.68,.09)); }
            float around(float2 p,float2 u,float2 v) {
                return .25*Y(TAP(p+u).rgb+TAP(p-u).rgb+TAP(p+v).rgb+TAP(p-v).rgb);
            }
            fixed4 PlateFrag(interpolant i):SV_Target {
                float2 p=i.uv, stepUV=abs(_MainTex_TexelSize.xy);
                float4 original=TAP(p);
                float y=Y(original.rgb);
                // Radii in source texels. Water strips use the same full
                // texture coordinates, including the pixels above and below.
                float fine=around(p,float2(stepUV.x*1.45,0),float2(0,stepUV.y*1.45));
                float wide=around(p,stepUV*3.15,stepUV*float2(3.15,-3.15));
                float high=y-fine, medium=fine-wide;
                float d=(1.43*high+.69*medium)*_Detail;
                // Limit overshoot at the lunar rim, small stars and windows.
                // A constant sky and a linear haze gradient receive zero gain.
                d*=smoothstep(.0009,.007,abs(high)+abs(medium));
                d=d/(1+abs(d)*10.5);
                d*=smoothstep(.012,.115,y)*(1-smoothstep(.76,.975,y));
                float3 hue=lerp(float3(1,1,1),original.rgb/max(.08,y),.37);
                float alpha=original.a*i.color.a;
                return fixed4(saturate(original.rgb+d*hue)*i.color.rgb*alpha,alpha);
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}