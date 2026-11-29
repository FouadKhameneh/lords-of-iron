Shader "MiddleEarth/WorldSky" {
    SubShader {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off
        Pass {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            float4 _CampaignWeather;
            struct Varying { float4 screen : SV_POSITION; float3 ray : TEXCOORD0; };
            Varying Vert(appdata_base input){
                Varying output;
                output.screen=UnityObjectToClipPos(input.vertex);
                output.ray=input.vertex.xyz;
                return output;
            }
            float CloudNoise(float2 p){
                float2 j=floor(p),q=frac(p);
                q=q*q*(3-2*q);
                float4 k=dot(j,float2(39.45,95.21))+float4(0,39.45,95.21,134.66);
                float4 r=frac(sin(k)*40234.51);
                return lerp(lerp(r.x,r.y,q.x),lerp(r.z,r.w,q.x),q.y);
            }
            fixed4 Frag(Varying input) : SV_Target {
                float3 direction=normalize(input.ray);
                float altitude=pow(saturate(direction.y),.55);
                float3 horizon=float3(.49,.60,.66);
                float3 zenith=float3(.17,.32,.52);
                float sun=saturate(dot(direction,normalize(float3(-.59,.64,.43))));
                float glow=(pow(sun,85)*.14+pow(sun,725)*.75)*(1-_CampaignWeather.y*.76);
                float2 plane=direction.xz/max(.22,direction.y+.23)*2.6;
                plane+=float2(.024,.012)*_Time.y;
                float c=CloudNoise(plane)*.65+CloudNoise(plane*2.7)*.25+CloudNoise(plane*6.1)*.10;
                float cloud=smoothstep(.63-_CampaignWeather.y*.23,.83-_CampaignWeather.y*.22,c)*smoothstep(.015,.19,direction.y);
                float3 blue=lerp(horizon,zenith,altitude);
                return fixed4(lerp(blue,lerp(float3(.57,.63,.65),float3(.83,.84,.80),c),cloud*.91)+glow*float3(1,.88,.70),1);
            }
            ENDCG
        }
    }
}
