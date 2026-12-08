Shader "MiddleEarth/ContactShadow" {
    Properties { _Visibility ("Formation visibility", Range(0,1)) = 1 }
    SubShader {
        Tags {"Queue"="Transparent" "RenderType"="Transparent"}
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            float _Visibility;
            struct Varying { float4 screen : SV_POSITION; float2 uv : TEXCOORD0; };
            Varying Vert(appdata_base input){
                Varying result;
                result.screen=UnityObjectToClipPos(input.vertex);
                result.uv=input.texcoord.xy;
                return result;
            }
            fixed4 Frag(Varying input) : SV_Target {
                float2 ellipse=(input.uv-.5)*2;
                float coverage=1-smoothstep(.10,1,dot(ellipse,ellipse));
                return fixed4(.043,.039,.028,coverage*.62*_Visibility);
            }
            ENDCG
        }
    }
}
