Shader "CatCard/Felt"
{
    Properties { _Felt ("Cloth", Color) = (.15,.39,.32,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Felt;
            struct v2f { float4 pos:SV_POSITION; float4 screen:TEXCOORD0; float2 world:TEXCOORD1; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.screen=ComputeScreenPos(o.pos);
                o.world=mul(unity_ObjectToWorld,v.vertex).xz;
                return o;
            }
            float hash(float2 p) { return frac(52.982 * frac(dot(p,float2(.06711056,.00583715)))); }
            float4 frag(v2f i):SV_Target
            {
                float2 uv=i.screen.xy/i.screen.w;
                float2 p=uv-.5;
                float2 edge=(.5-abs(p))*float2(_ScreenParams.x/_ScreenParams.y,1);
                float cloth=hash(floor(i.world*133))-.5;
                float grain=hash(i.pos.xy)-.5;
                float2 pos=i.world;
                float3 col=_Felt.rgb*(1.27-1.22*length(p*float2(.86,1.1)));
                col+=float3(.040,.048,.021)*saturate(.48+p.y-p.x);
                col*=1+.115*cloth+.12*grain+.015*sin(980*pos.y);
                float band=uv.x-.35*uv.y;
                float sun=smoothstep(-.29,-.03,band)*(1-smoothstep(.19,.30,band));
                col+=float3(.055,.043,.016)*sun*(1-.72*smoothstep(.024,.055,.085-abs(band-.10)));
                float dist=min(edge.x,edge.y);
                float3 brass=float3(.72,.45,.18);
                if (dist < .028)
                {
                    float wood=(edge.x<edge.y?pos.x:pos.y)*125;
                    float f=wood+sin(.9*pos.x+2*pos.y)*2+grain;
                    col=float3(.185,.071,.034)*(.88+.13*sin(f)+.12*sin(.22*f)+.15*grain);
                    col*=.65+.35*sin(saturate(dist/.028)*3.142);
                    col+=brass*.53*(1-smoothstep(.0006,.0019,abs(dist-.018)));
                }
                else
                {
                    col*=.48+.52*smoothstep(.028,.043,dist);
                    float dash=frac((edge.x<edge.y?uv.y:uv.x*_ScreenParams.x/_ScreenParams.y)*78);
                    col=lerp(col,brass,(1-smoothstep(.00055,.0016,abs(dist-.047)))*.48*step(.35,dash));
                }
                return float4(col,1);
            }
            ENDCG
        }
    }
}
