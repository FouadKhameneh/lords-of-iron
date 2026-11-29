Shader "MiddleEarth/FieldLit" {
    Properties { _Tint ("Tint", Color) = (1,1,1,1) }
    SubShader {
        Tags { "RenderType"="Opaque" }
        Pass {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            fixed4 _Tint;
            struct Varying { float4 screen : SV_POSITION; float3 normal : TEXCOORD0; float3 world : TEXCOORD1; };
            Varying Vert(appdata_base src){
                Varying dst;
                dst.screen=UnityObjectToClipPos(src.vertex);
                dst.normal=UnityObjectToWorldNormal(src.normal);
                dst.world=mul(unity_ObjectToWorld,src.vertex).xyz;
                return dst;
            }
            fixed4 Frag(Varying src) : SV_Target {
                float3 n=normalize(src.normal),sun=normalize(float3(-.59,.64,.43));
                float3 v=normalize(_WorldSpaceCameraPos-src.world);
                float diffuse=saturate(dot(n,sun));
                float glint=pow(saturate(dot(n,normalize(sun+v))),32)*.12;
                return fixed4(_Tint.rgb*(float3(.42,.47,.52)+diffuse*float3(.66,.58,.43))+glint,1);
            }
            ENDCG
        }
    }
}
