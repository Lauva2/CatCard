Shader "CatCard/CardPaper"
{
    Properties
    {
        _Faces ("Faces (6x6)", 2D) = "white" {}
        _Back ("Back", 2D) = "white" {}
        [PerRendererData] _Cell ("Cell, selected", Vector) = (0,5,0,0)
        [PerRendererData] _Glint ("Pointer", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "WindowLight.cginc"
            sampler2D _Faces, _Back;
            float4 _Cell, _Glint;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float2 region : TEXCOORD1; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 uv : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 world : TEXCOORD2;
                SHADOW_COORDS(3)
            };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = float3(v.uv, v.region.x);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.world = mul(unity_ObjectToWorld,v.vertex).xyz;
                TRANSFER_SHADOW(o)
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv.xy;
                float3 n = normalize(i.normal);
                UNITY_LIGHT_ATTENUATION(visible,i,i.world);
                float3 light = _WorldSpaceLightPos0.xyz;
                float ndl = dot(light,n);
                float3 gold = float3(1,.63,.105);
                float3 baseColor;
                if (i.uv.z > 1.5)
                {
                    float band = 0.06 * sin(uv.y * 20);
                    baseColor = lerp(float3(.75,.60,.39),gold,_Cell.z) * (.66 + .32*ndl + band);
                }
                else
                {
                    baseColor = i.uv.z > .5 ? tex2D(_Back,uv).rgb : tex2D(_Faces,(_Cell.xy+uv*.988+.006)/6).rgb;
                    baseColor *= .86 + .16*saturate(ndl);
                    float2 edge = abs(uv-.5)*float2(1,1.416667) - float2(.42,.62833);
                    float rim = 1 - smoothstep(.053,.060, length(max(edge,0)));
                    baseColor = lerp(baseColor, gold, _Cell.z * (1-rim));
                    float3 view = normalize(UnityWorldSpaceViewDir(i.world));
                    float spec = pow(saturate(dot(normalize(view+light),n)),35);
                    float band = saturate(1-abs(uv.x+uv.y*.38-.69-_Glint.x*.65)*3.5);
                    baseColor += (.022*spec + _Glint.y*(.10*band*band + .075*spec)) * float3(1,.90,.72);
                    baseColor += _Cell.z*.03*gold;
                }
                float beam = windowBeam(i.world);
                baseColor *= (.825 + .155*visible + .12*visible*beam) * lerp(float3(1,1,1),_LightColor0.rgb,.22);
                return float4(baseColor,1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
