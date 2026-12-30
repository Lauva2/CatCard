Shader "CatCard/Next meld"
{
    Properties
    {
        [PerRendererData] _Face ("Face", 2D) = "white" {}
        [PerRendererData] _Glint ("Focus", Vector) = (0,0,0,0)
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
            #include "UnityCG.cginc"
            sampler2D _Face;
            float4 _Glint;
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
                float3 face = tex2D(_Face,uv).rgb;
                float2 edge = abs(uv-.5)*float2(1,1.416667) - float2(.42,.62833);
                float rim = max(step(.5, i.uv.z), smoothstep(.048,.06,length(max(edge,0))));
                float paper = smoothstep(.58,.90,dot(face,float3(.25,.6,.15)));
                float3 tint = lerp(face,float3(1,.86,.54),paper);
                float opacity = lerp(.99,.52 + .20*_Glint.y,paper);
                return float4(lerp(tint,float3(1,.58,.065),rim),lerp(opacity,.99,rim));
            }
            ENDCG
        }
    }
}
