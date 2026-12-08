Shader "MiddleEarth/CampaignTerrain" {
    Properties {
        _Overlay ("Map Overlay", Range(0,1)) = 0
        _Cutout ("Detail Coverage", Float) = 0
        _DetailMorph ("Terrain detail blend", Range(0,1)) = 1
        _CutBounds ("Detail Bounds", Vector) = (0,0,0,0)
        _HasCobblestone ("Scanned paving installed", Float) = 0
        _Cobblestone ("Scanned cobblestone", 2D) = "white" {}
    }
    SubShader {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            #include "SettlementFade.cginc"

            float _Overlay, _Cutout, _DetailMorph, _HasCobblestone;
            sampler2D _Cobblestone;
            float4 _CutBounds, _WorldMapOrigin, _GroundTextureOrigin, _CampaignWeather;
            struct Vertex {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                fixed4 color : COLOR;
                float4 surface : TEXCOORD0;
                float2 development : TEXCOORD1;
                float4 morph : TEXCOORD2;
            };
            struct Fragment {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 surface : TEXCOORD2;
                float pavement : TEXCOORD3;
                fixed4 color : COLOR;
            };
            Fragment Vert(Vertex input) {
                Fragment output;
                input.vertex.y+=input.morph.x*(1-_DetailMorph);
                output.position=UnityObjectToClipPos(input.vertex);
                output.world=mul(unity_ObjectToWorld,input.vertex).xyz;
                output.normal=UnityObjectToWorldNormal(lerp(input.morph.yzw,input.normal,_DetailMorph));
                output.surface=input.surface;
                output.pavement=input.development.x;
                output.color=input.color;
                return output;
            }

            float Hash(float2 p) {
                float3 q=frac(float3(p.xyx)*.1031);
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float Noise(float2 p) {
                float2 cell=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),f.x),
                    lerp(Hash(cell+float2(0,1)),Hash(cell+1),f.x),f.y);
            }
            float FilteredNoise(float2 p) {
                float footprint=max(length(ddx(p)),length(ddy(p)));
                return lerp(Noise(p),.5,smoothstep(.35,1.5,footprint));
            }
            float Stone(float3 p,float3 n) {
                float3 weights=pow(abs(n),4);
                weights/=max(.001,weights.x+weights.y+weights.z);
                float x=FilteredNoise(p.zy*float2(.46,1.45));
                float y=FilteredNoise(p.xz*.84);
                float z=FilteredNoise(p.xy*float2(.46,1.45));
                return dot(float3(x,y,z),weights);
            }
            fixed4 Frag(Fragment input) : SV_Target {
                if(_DetailMorph<1)ClipSettlement(input.position.xy,_DetailMorph,0);
                if(_Cutout>0){
                    float2 at=input.world.xz;
                    if(all(at>=_CutBounds.xy)&&all(at<=_CutBounds.zw))ClipSettlement(input.position.xy,_Cutout,1);
                }
                float3 normal=normalize(input.normal);
                float3 p=input.world;
                float3 sun=normalize(float3(-.72,.43,.55));
                float3 eye=normalize(_WorldSpaceCameraPos-p);
                p.xz+=_WorldMapOrigin.xy;
                float broad=Noise(p.xz*.075);
                float ground=FilteredNoise(p.xz*.63);
                float grit=FilteredNoise(p.xz*5.2);
                float closeGrit=FilteredNoise(p.xz*2100);
                float fineGrain=FilteredNoise(p.xz*25300);
                float rubble=FilteredNoise(p.xz*330);
                float strata=Stone(float3(p.x,p.y*30,p.z),normal);
                float diffuse=saturate(dot(normal,sun));
                float stone=saturate((1-normal.y)*2.4+input.surface.y*.82-.28);
                float3 soil=input.color.rgb*lerp(.70,1.26,broad)*lerp(.81,1.15,ground);
                soil*=1-.13*input.surface.w;
                float2 stoneCell=p.xz*float2(5300,6900);
                stoneCell.x+=fmod(abs(floor(stoneCell.y)),2)*.5;
                float2 joint=abs(frac(stoneCell)-.5);
                float grout=smoothstep(.398,.49,max(joint.x,joint.y));
                grout*=1-smoothstep(.15,.42,max(length(ddx(stoneCell)),length(ddy(stoneCell))));
                float stoneVariation=FilteredNoise(stoneCell*.75);
                float3 pavers=lerp(float3(.31,.29,.25),float3(.53,.48,.38),stoneVariation)*(.69+.31*(1-grout));
                float2 cobblesUV=input.world.xz*(2500.0/2.4)+_GroundTextureOrigin.xy;
                float3 scanned=tex2D(_Cobblestone,cobblesUV).rgb;
                pavers=lerp(pavers,scanned*.91,_HasCobblestone);
                soil=lerp(soil,pavers,input.pavement*smoothstep(.28,.55,closeGrit));
                float3 exposed=lerp(float3(.24,.223,.198),float3(.53,.49,.43),strata);
                exposed*=.88+.22*FilteredNoise(p.xz*.23+p.y*.08);
                float3 land=lerp(soil,exposed,stone*(1-input.surface.z*.86));
                land=lerp(land,float3(.79,.83,.85)*(.95+.17*ground),input.surface.z*smoothstep(.42,.89,normal.y));
                land*=(.92+grit*.16)*(.80+rubble*.21+closeGrit*.16+fineGrain*.12);
                land*=float3(.42,.49,.57)+diffuse*float3(.82,.73,.57);

                float wind=Noise(p.xz*.045);
                float wave=sin(dot(p.xz,float2(.56,.30))+_Time.y*.8+wind*6);
                float ripple=sin(dot(p.xz,float2(-1.12,.85))-_Time.y*1.07+ground*2)*.46;
                float3 waterNormal=normalize(float3((wave+ripple)*.032,1,ripple*.064-wave*.014));
                float fresnel=pow(1-saturate(dot(waterNormal,eye)),4);
                float flash=pow(saturate(dot(reflect(-sun,waterNormal),eye)),58);
                float3 water=lerp(float3(.033,.115,.133),float3(.16,.29,.32),fresnel);
                water+=float3(.62,.63,.49)*flash*.38;
                float waterMask=smoothstep(.30,.70,input.surface.x);
                float foam=(1-smoothstep(.10,.37,abs(input.surface.x-.55)))*smoothstep(.43,.82,ground)*.35;
                water=lerp(water,float3(.38,.47,.43),foam);
                land=lerp(land,input.color.rgb*(.68+.33*diffuse),_Overlay*.73);
                float3 color=lerp(land,water,waterMask);
                color*=lerp(1,.80,_CampaignWeather.z*(1-waterMask));
                float haze=1-exp(-length(_WorldSpaceCameraPos-input.world)*(.00075+_CampaignWeather.x));
                color=lerp(color,float3(.425,.50,.54),haze*.76);
                return fixed4(color,1);
            }
            ENDCG
        }
    }
}
