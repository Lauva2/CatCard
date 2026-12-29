Shader "CatCard/Contact"
{
    Properties { [PerRendererData] _Lift ("Height", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            ColorMask RGB
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Lift;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy; return o;
            }
            float4 frag(v2f i):SV_Target
            {
                float2 xy=abs(i.uv-.5)*float2(1.65,2.07)-float2(.41,.62);
                float d=length(max(xy,0))+min(max(xy.x,xy.y),0)-.09;
                float blur=.047+.21*_Lift;
                float a=(1-smoothstep(-blur,blur,d))*(.45-.22*_Lift);
                a+=(1-smoothstep(-.19,.20,d))*.25;
                return float4(.004,.008,.012,a);
            }
            ENDCG
        }
    }
}
