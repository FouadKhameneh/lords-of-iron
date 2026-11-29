Shader "MiddleEarth/FieldPrecipitation" {
    SubShader {
        Tags {"Queue"="Transparent" "RenderType"="Transparent"}
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            struct Vertex { float4 position : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Varying { float4 position : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            Varying Vert(Vertex input){
                Varying output;
                output.position=UnityObjectToClipPos(input.position);
                output.uv=input.uv;
                output.color=input.color;
                return output;
            }
            fixed4 Frag(Varying input) : SV_Target {
                float2 d=(input.uv-.5)*2;
                return fixed4(input.color.rgb,input.color.a*(1-smoothstep(.02,1,dot(d,d))));
            }
            ENDCG
        }
    }
}
