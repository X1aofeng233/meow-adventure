Shader "FivePaws/StarCrystal" {
    Properties {
        [PerRendererData] _MainTex ("Crystal sprite", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [Toggle] _Original ("Use amethyst facets", Float) = 0
        _Deep ("Shadow", Color) = (.04,.07,.36,1)
        _Body ("Body", Color) = (.01,.50,.92,1)
        _Light ("Facet", Color) = (.22,.90,1,1)
        _Edge ("Rim", Color) = (.78,1,1,1)
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off Lighting Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment CrystalFrag
            #include "UnitySprites.cginc"
            half _Original;
            half4 _Deep, _Body, _Light, _Edge;
            fixed4 CrystalFrag(v2f i) : SV_Target {
                fixed4 c=SampleSpriteTexture(i.texcoord);
                // The plinth occupies the bottom 34 rows of the 64 x 128 sheet.
                // Select violet facets only. Keep the ink, gold star, cradle and white glints.
                if (_Original<.5 && i.texcoord.y>34.0/128.0 &&
                    c.b>.34 && c.b-c.g>.10 && c.r-c.b<.06) {
                    half v=dot(c.rgb,half3(.38,.30,.32));
                    c.rgb=lerp(_Deep.rgb,_Body.rgb,saturate((v-.24)/.23));
                    c.rgb=lerp(c.rgb,_Light.rgb,saturate((v-.47)/.23));
                    c.rgb=lerp(c.rgb,_Edge.rgb,saturate((v-.70)/.18));
                }
                // Apply the combat hit flash after selecting the palette.
                c*=i.color;
                c.rgb*=c.a;
                return c;
            }
            ENDCG
        }
    }
}
