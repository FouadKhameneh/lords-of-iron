Shader "MiddleEarth/DistantSettlement" {
    SubShader {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            #include "SettlementFade.cginc"

            float4 _SettlementSites[128];
            float _SettlementPixelScale;
            struct Vertex {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                fixed4 color : COLOR;
                float3 site : TEXCOORD0;
            };
            struct Varyings {
                float4 position : SV_POSITION;
                fixed4 color : COLOR;
                float3 normal : TEXCOORD0;
                float detail : TEXCOORD1;
            };
            Varyings Vert(Vertex input){
                Varyings output;
                float4 site=_SettlementSites[(int)input.site.x];
                float depth=-mul(UNITY_MATRIX_V,float4(site.xyz,1)).z;
                float pixelSize=depth*_SettlementPixelScale;
                float scale=max(1,pixelSize*input.site.y);
                float tall=lerp(max(scale,pixelSize*input.site.z),scale,saturate(site.w*1.6));
                float3 world=site.xyz+input.vertex.xyz*float3(scale,tall,scale);
                output.position=UnityWorldToClipPos(world);
                output.detail=site.w;
                output.normal=input.normal;
                output.color=input.color;
                return output;
            }
            fixed4 Frag(Varyings input):SV_Target{
                ClipSettlement(input.position.xy,input.detail,1);
                float light=saturate(dot(normalize(input.normal),normalize(float3(-.59,.64,.43))));
                return fixed4(input.color.rgb*(.60+.44*light),1);
            }
            ENDCG
        }
    }
}
