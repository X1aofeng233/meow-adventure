Shader "FivePaws/SceneryLight" {
    Properties {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off Lighting Off ZWrite Off
        // Screen blending on premultiplied sprite pixels. Leave target opacity alone.
        Blend One OneMinusSrcColor, Zero One
        Pass {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment SpriteFrag
            #include "UnitySprites.cginc"
            ENDCG
        }
    }
}
