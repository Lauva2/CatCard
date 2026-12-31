Shader "CatCard/Next meld"
{
    Properties
    {
        [PerRendererData] _Face ("Face", 2D) = "white" {}
        [PerRendererData] _SkinPaper ("Stock", 2D) = "white" {}
        [PerRendererData] _SkinInk ("Suit ink", Vector) = (0,0,0,0)
        [PerRendererData] _Glint ("Focus", Vector) = (0,0,0,0)
        [PerRendererData] _Ghost ("Vacated position opacity", Float) = -1
        [PerRendererData] _Missing ("Empty slot", Float) = 0
        [NoScaleOffset] _Guide ("Empty slot print", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent-5" "RenderType"="Transparent" "ForceNoShadowCasting"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "CardSkin.cginc"
            sampler2D _Face, _Guide;
            float4 _Glint;
            float _Ghost, _Missing;
            struct Print { float4 pos:SV_POSITION; float3 uv:TEXCOORD0; };

            Print vert(appdata_full v)
            {
                Print o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = float3(v.texcoord.xy, v.texcoord1.x);
                return o;
            }

            float4 frag(Print i) : SV_Target
            {
                // Only the paper is translucent. Opaque ink keeps the indices
                // readable over the wood grain and over the other cards.
                float2 uv = i.uv.xy;
                if (_Missing > .5) return i.uv.z > .5 ? 0 : tex2D(_Guide,uv);
                float3 face = tex2D(_Face,uv).rgb;
                float2 edge = abs(uv-.5)*float2(1,1.416667) - float2(.42,.62833);
                float rim = max(step(.5, i.uv.z), smoothstep(.048,.06,length(max(edge,0))));
                float paper = smoothstep(.58,.90,dot(face,float3(.25,.6,.15)));
                UNITY_BRANCH if (_SkinInk.w > 0) face = skinPrint(uv,face);
                if (_Ghost >= 0)
                {
                    float3 print = lerp(face, float3(.35,.95,.81), rim);
                    return float4(print, _Ghost * lerp(1,.48,paper * (1-rim)));
                }
                float3 tint = _SkinInk.w > 0 ? face : lerp(face,float3(1,.86,.54),paper);
                float opacity = lerp(.99,(_SkinInk.w > 0 ? .69 : .52) + .20*_Glint.y,paper);
                return float4(lerp(tint,float3(1,.58,.065),rim),lerp(opacity,.99,rim));
            }
            ENDCG
        }
    }
}
