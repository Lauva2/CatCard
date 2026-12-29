Shader "CatCard/CardPaper"
{
    Properties
    {
        _Faces ("Faces (6x6)", 2D) = "white" {}
        _Back ("Back", 2D) = "white" {}
        [PerRendererData] _Cell ("Cell, selected, preview", Vector) = (0,5,0,0)
        [PerRendererData] _Glint ("Pointer", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Faces, _Back;
            float4 _Cell, _Glint;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float2 region : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float3 uv : TEXCOORD0; float3 normal : TEXCOORD1; float3 view : TEXCOORD2; };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = float3(v.uv, v.region.x);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.view = WorldSpaceViewDir(v.vertex);
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv.xy;
                float3 n = normalize(i.normal);
                float3 light = normalize(float3(-.42,.95,.27));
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
                    float spec = pow(saturate(dot(normalize(normalize(i.view)+light),n)),35);
                    float band = saturate(1-abs(uv.x+uv.y*.38-.69-_Glint.x*.65)*3.5);
                    baseColor += (.022*spec + _Glint.y*(.10*band*band + .075*spec)) * float3(1,.90,.72);
                    baseColor += _Cell.z*.03*gold;
                }
                float grey = dot(baseColor,float3(.24,.66,.10));
                baseColor = lerp(baseColor,lerp(float3(.04,.19,.16),float3(.44,.59,.43),grey),_Cell.w*.8);
                return float4(baseColor,1);
            }
            ENDCG
        }
    }
}
