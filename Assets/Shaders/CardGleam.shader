Shader "CatCard/Card gleam"
{
    Properties
    {
        _MainTex ("Table glints", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "ForceNoShadowCasting"="True" }
        Blend One One
        ColorMask RGB
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;

            v2f_img vert(appdata_img v)
            {
                v2f_img o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                // The four-point glint and its soft halo share the table's tap atlas.
                float2 p = (i.uv - .5) * .226;
                half star = tex2D(_MainTex, p + float2(.875,.125)).a;
                half halo = tex2D(_MainTex, p + float2(.375,.875)).a;
                return half4(star * half3(1,.74,.31) + halo * half3(.45,.20,.052), 1);
            }
            ENDCG
        }
    }
}
