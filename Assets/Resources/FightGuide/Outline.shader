Shader "FivePaws/FightGuide" {
    Properties {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off Lighting Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment GuideEdge
            #pragma target 3.0
            #include "UnitySprites.cginc"
            // Render the exterior only. Interior colour, crystal facets and
            // animations come exclusively from the original renderer.
            fixed4 GuideEdge(v2f v):SV_Target {
                float2 uv=v.texcoord;
                float2 x=ddx(uv)*2.25, y=ddy(uv)*2.25;
                float2 a=(x+y)*.71,b=(x-y)*.71;
                half edge=max(max(tex2D(_MainTex,uv+x).a,tex2D(_MainTex,uv-x).a),
                              max(tex2D(_MainTex,uv+y).a,tex2D(_MainTex,uv-y).a));
                edge=max(edge,max(max(tex2D(_MainTex,uv+a).a,tex2D(_MainTex,uv-a).a),
                                  max(tex2D(_MainTex,uv+b).a,tex2D(_MainTex,uv-b).a)));
                half opacity=saturate(edge-tex2D(_MainTex,uv).a)*v.color.a;
                return fixed4(v.color.rgb*opacity,opacity);
            }
            ENDCG
        }
    }
}
