Shader "MiddleEarth/UnitSprite" {
    Properties {
        [PerRendererData] _MainTex ("Sprite atlas", 2D) = "white" {}
        _Visibility ("Formation visibility", Range(0,1)) = 1
    }
    SubShader {
        Tags { "Queue"="AlphaTest+15" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
        Cull Off
        ZWrite On
        Pass {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            #include "SettlementFade.cginc"

            sampler2D _MainTex;
            float _Visibility;
            struct Vertex {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };
            struct Fragment {
                float4 screen : SV_POSITION;
                float2 uv : TEXCOORD0;
            };
            Fragment Vert(Vertex src) {
                Fragment dst;
                dst.screen=UnityObjectToClipPos(src.vertex);
                dst.uv=src.uv;
                return dst;
            }
            fixed4 Frag(Fragment src) : SV_Target {
                fixed4 ink=tex2D(_MainTex,src.uv);
                clip(ink.a-.21);
                if(_Visibility<1)ClipSettlement(src.screen.xy,_Visibility,0);
                return fixed4(ink.rgb,1);
            }
            ENDCG
        }
    }
}
