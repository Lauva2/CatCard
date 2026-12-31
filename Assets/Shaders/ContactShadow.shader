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
            float4 _Slope, _CatWindow, _CatRoom;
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
                float spread=saturate((height-.045)*.56);
                float2 xy=abs(p)-float2(.41,.62);
                float d=length(max(xy,0))+min(max(xy.x,xy.y),0)-.09;
                // Knit diffuses the contact edge. The lower evening sun and
                // the cooler skylight on the roof have different penumbras.
                float knit = _CatRoom.w, night = _CatWindow.w;
                float warm = saturate(-_CatWindow.y);
                float blur = min(.23,.032 + .024*knit + .29*height);
                float tight = (1-smoothstep(-blur,blur,d))/(1+18*height*height);
                float outer = .145 + .039*knit + .029*warm + .116*spread;
                float diffuse = (1-smoothstep(-outer,outer,d-.038*spread))/(1+1.08*height);
                float a = tight*.41 + diffuse*(.29-.039*night-.026*knit);
                return float4(lerp(float3(.019,.008,.003),float3(.003,.008,.027),night),a);
            }
            ENDCG
        }
    }
}
