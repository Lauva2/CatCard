Shader "CatCard/Desk objects"
{
    Properties
    {
        [PerRendererData] _Touch ("Activity", Vector) = (0,0,0,0)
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
            float4 _Touch;
            struct appdata
            {
                float4 vertex:POSITION;
                float3 normal:NORMAL;
                float4 color:COLOR;
                float2 uv:TEXCOORD0;
            };
            struct v2f
            {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 normal:TEXCOORD1;
                float2 uv:TEXCOORD2;
                float3 tint:COLOR;
                SHADOW_COORDS(3)
            };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.tint=GammaToLinearSpace(v.color.rgb);
                o.uv=v.uv;
                TRANSFER_SHADOW(o)
                return o;
            }
            float ink(float2 uv)
            {
                float3 p=frac(float3(uv,uv.x)*float3(.147,.126,.155));
                p+=dot(p,p.yzx+18.45);
                return frac((p.x+p.y)*p.z)-.5;
            }
            half4 frag(v2f i):SV_Target
            {
                UNITY_LIGHT_ATTENUATION(shadow,i,i.world);
                float3 n=normalize(i.normal);
                float3 eye=normalize(UnityWorldSpaceViewDir(i.world));
                float3 h=normalize(eye+_WorldSpaceLightPos0.xyz);
                float shine=pow(saturate(dot(n,h)),44);
                float side=1-saturate(n.y);
                float3 light=clamp(roomLight(i.world,n,shadow),.26,1.32);
                // Keep ink legible under both the window beam and the night lanterns.
                float3 col=i.tint*lerp(.98,light,.58)*(1-.46*side);
                col*=1+.047*ink(floor(i.uv*99));
                col+=shine*(.045+.16*side)*shadow*_LightColor0.rgb+.043*pow(1-saturate(dot(n,eye)),3);
                float grey=dot(col,float3(.265,.63,.105));
                col=lerp(col,grey*float3(.98,.84,.69),_Touch.z*.76);
                col*=1+.13*_Touch.x-.17*_Touch.y-.23*_Touch.z;
                return half4(col,1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
