Shader "MiddleEarth/MedievalProps" {
    Properties {
        _MainTex ("Palette", 2D) = "white" {}
        _SettlementDetail ("Settlement detail", Range(0,1)) = 1
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        Pass {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            #include "SettlementFade.cginc"
            sampler2D _MainTex;
            float _SettlementDetail;
            float4 _CampaignWeather;
            struct Varyings { float4 screen:SV_POSITION; float2 uv:TEXCOORD0; float3 norm:TEXCOORD1; float3 world:TEXCOORD2; };
            Varyings Vert(appdata_base v){
                Varyings o;
                o.screen=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                o.norm=UnityObjectToWorldNormal(v.normal);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                return o;
            }
            fixed4 Frag(Varyings i):SV_Target {
                if(_SettlementDetail<1)ClipSettlement(i.screen.xy,_SettlementDetail,0);
                float3 sun=normalize(float3(-.59,.64,.43));
                float light=saturate(dot(normalize(i.norm),sun));
                float3 palette=tex2D(_MainTex,i.uv).rgb;
                palette=lerp(palette,dot(palette,float3(.29,.60,.11)),.23);
                palette*=float3(.49,.51,.52)+light*float3(.56,.49,.40);
                float haze=1-exp(-length(_WorldSpaceCameraPos-i.world)*_CampaignWeather.x);
                return fixed4(lerp(palette,float3(.425,.50,.54),haze*.76),1);
            }
            ENDCG
        }
    }
}
