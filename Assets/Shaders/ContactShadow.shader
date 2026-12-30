Shader "CatCard/Contact"
{
    Properties
    {
        [PerRendererData] _Lift ("Height", Float) = 0
        [PerRendererData] _Slope ("Card tilt", Vector) = (0,0,0,0)
    }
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
            float4 _Slope;
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy; return o;
            }
            float4 frag(v2f i):SV_Target
            {
                float2 p=(i.uv-.5)*float2(1.65,2.07);
                // Each edge sees a different portion of the room. The edge
                // still touching the table stays sharp while the far one lifts.
                float height=max(.01, _Lift+dot(p,_Slope.xy));
                float spread=saturate((height-.055)*1.42);
                float2 xy=abs(p)-float2(.41,.62);
                float d=length(max(xy,0))+min(max(xy.x,xy.y),0)-.09;
                float blur=min(.305,.042+.38*height);
                float a=(1-smoothstep(-blur,blur,d))*.43;
                float outer=min(.32,.20+.12*spread);
                a+=(1-smoothstep(-outer,outer,d-.043*spread))*.23;
                a/=1+3.6*height*height;
                return float4(.004,.008,.012,a);
            }
            ENDCG
        }
    }
}
