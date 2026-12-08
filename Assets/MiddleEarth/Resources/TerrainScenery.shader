Shader "MiddleEarth/TerrainScenery" {
    Properties {
        _Tint ("Tint", Color) = (1,1,1,1)
        _SettlementDetail ("Settlement detail", Range(0,1)) = 1
        _SceneryPatch ("Uses ground blend", Float) = 0
        _GroundMorph ("Ground blend", Range(0,1)) = 1
    }
    SubShader {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            #include "SettlementFade.cginc"
            fixed4 _Tint;
            float _SettlementDetail, _SceneryPatch, _GroundMorph;
            struct AppData {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                fixed4 color : COLOR;
                float2 ground : TEXCOORD0;
            };
            struct Varyings {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                fixed4 color : COLOR;
                float edge : TEXCOORD2;
            };
            Varyings Vert(AppData input) {
                Varyings output;
                input.vertex.y+=input.ground.x*(1-_GroundMorph)*_SceneryPatch;
                output.position=UnityObjectToClipPos(input.vertex);
                output.world=mul(unity_ObjectToWorld,input.vertex).xyz;
                output.normal=UnityObjectToWorldNormal(input.normal);
                output.color=input.color;
                output.edge=lerp(1,input.ground.y,_SceneryPatch);
                return output;
            }
            fixed4 Frag(Varyings input) : SV_Target {
                float coverage=saturate(_SettlementDetail*input.edge);
                if(coverage<1)ClipSettlement(input.position.xy,coverage,0);
                float diffuse=saturate(dot(normalize(input.normal),normalize(float3(-.59,.64,.43))));
                float3 color=input.color.rgb*_Tint.rgb*(.54+.53*diffuse);
                float haze=1-exp(-length(_WorldSpaceCameraPos-input.world)*.00065);
                return fixed4(lerp(color,float3(.39,.49,.56),haze*.74),1);
            }
            ENDCG
        }
    }
}
