Shader "MiddleEarth/FieldLit" {
    Properties {
        _Visibility ("Formation visibility", Range(0,1)) = 1
        _CultureRow ("Culture atlas row", Float) = 0
        _UnitSurfaces ("Cloth, leather and armour atlas", 2D) = "white" {}
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        Pass {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            #include "SettlementFade.cginc"
            float _Visibility, _CultureRow;
            sampler2D _UnitSurfaces;
            float4 _UnitSurfaces_TexelSize;
            struct Vertex { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float2 surface : TEXCOORD0; };
            struct Varying {
                float4 screen : SV_POSITION; float3 normal : TEXCOORD0; float3 world : TEXCOORD1;
                float3 local : TEXCOORD2; float3 localNormal : TEXCOORD3; float surface : TEXCOORD4; fixed4 color : COLOR;
            };
            Varying Vert(Vertex src){
                Varying dst;
                dst.screen=UnityObjectToClipPos(src.vertex);
                dst.normal=UnityObjectToWorldNormal(src.normal);
                dst.world=mul(unity_ObjectToWorld,src.vertex).xyz;
                dst.local=src.vertex.xyz;
                dst.localNormal=src.normal;
                dst.surface=src.surface.x;
                dst.color=src.color;
                return dst;
            }
            float SurfacePattern(float2 uv,float column){
                const float2 tile=float2(1.0/6,1.0/8);
                float2 pad=_UnitSurfaces_TexelSize.xy*2;
                float2 area=tile-2*pad;
                float2 at=float2(column,_CultureRow)*tile+pad+frac(uv)*area;
                float2 footprint=max(abs(ddx(uv)),abs(ddy(uv)));
                float detail=1-smoothstep(.04,.31,max(footprint.x,footprint.y));
                if(detail<=0)return .74;
                float pigment=tex2Dgrad(_UnitSurfaces,at,ddx(uv)*area,ddy(uv)*area).r;
                return lerp(.74,pigment,detail);
            }
            fixed4 Frag(Varying src) : SV_Target {
                if(_Visibility<1)ClipSettlement(src.screen.xy,_Visibility,0);
                float3 n=normalize(src.normal),sun=normalize(float3(-.59,.64,.43));
                float3 v=normalize(_WorldSpaceCameraPos-src.world);
                float diffuse=saturate(dot(n,sun));
                float metal=src.color.a;
                float glint=pow(saturate(dot(n,normalize(sun+v))),lerp(13,44,metal))*lerp(.021,.39,metal);
                float rim=pow(1-saturate(dot(n,v)),3)*saturate(n.y*.6+.4);
                float column=floor(src.surface+.5);
                float3 p=src.local*(column==4?3.7:2.9);
                float3 weights=pow(abs(normalize(src.localNormal)),4);
                weights/=max(.001,weights.x+weights.y+weights.z);
                float detailPigment=SurfacePattern(p.zy,column)*weights.x+SurfacePattern(p.xz,column)*weights.y+
                    SurfacePattern(p.xy,column)*weights.z;
                float3 fill=lerp(float3(.35,.32,.30),float3(.54,.60,.67),saturate(n.y*.48+.52));
                float3 tint=src.color.rgb*(fill+diffuse*float3(.74,.65,.52))*(.68+.46*detailPigment);
                return fixed4(tint+glint*detailPigment*float3(1,.87,.68)+rim*metal*float3(.05,.075,.092),1);
            }
            ENDCG
        }
    }
}
