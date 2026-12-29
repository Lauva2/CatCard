Shader "CatCard/Table accent"
{
    Properties
    {
        _Softness ("Fibre sheen", Range(0,1)) = 0
        _Gloss ("Gloss", Range(0,1)) = .2
        _Metal ("Metal", Range(0,1)) = 0
        _Glow ("Emission", Range(0,1)) = 0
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
            float _Softness, _Gloss, _Metal, _Glow;
            struct vertex { float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct v2f
            {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 normal:TEXCOORD1;
                float2 uv:TEXCOORD2;
                float3 tint:COLOR;
                SHADOW_COORDS(3)
            };
            v2f vert(vertex v)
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
            float grain(float2 p)
            {
                float3 v=frac(float3(p.xyx)*float3(.1031,.11369,.13787));
                v+=dot(v,v.yzx+19.19);
                return frac((v.x+v.y)*v.z);
            }
            float4 frag(v2f i):SV_Target
            {
                UNITY_LIGHT_ATTENUATION(visible,i,i.world);
                float3 v=normalize(UnityWorldSpaceViewDir(i.world));
                float3 n=normalize(i.normal);
                float3 h=normalize(v+_WorldSpaceLightPos0.xyz);
                float rim=pow(1-saturate(dot(n,v)),2);
                float shine=pow(saturate(dot(n,h)),lerp(16,96,_Gloss));
                float2 fibre=i.uv*float2(143,32);
                fibre.x+=sin(i.uv.y*24)*.7;
                float fine=grain(floor(fibre))-.5;
                float3 skin=i.tint * (1+fine*(.046+.157*_Softness));
                float ao=.65+.35*smoothstep(.015,.27,i.world.y);
                float3 light=roomLight(i.world,n,visible);
                light=lerp(light,min(light,1.04),_Softness);
                float3 diffuse=skin * light * ao;
                float3 env=reflect(-v,n);
                float metal=lerp(.14,1.17,smoothstep(-.24,.31,env.y))+
                    .37*exp2(-20*abs(env.x+.23));
                diffuse=lerp(diffuse,skin*metal,_Metal);
                diffuse+=(_Gloss*_Gloss*shine*(.45+_Metal)*visible)*_LightColor0.rgb;
                diffuse+=rim*(.052*_Softness+.12*_Metal)*(.42+skin);
                diffuse+=_Glow*skin*(.9+.1*sin(3*i.world.x+_CatWindow.x*1.9));
                return float4(diffuse,1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
