Shader "CatCard/Table accent"
{
    Properties
    {
        _Softness ("Fibre sheen", Range(0,1)) = 0
        _Gloss ("Gloss", Range(0,1)) = .2
        _Metal ("Metal", Range(0,1)) = 0
        _Glow ("Emission", Range(0,1)) = 0
        [Toggle(_PRINTED)] _Printed ("Printed surface", Float) = 0
        _Print ("Colour map", 2D) = "white" {}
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
            #pragma shader_feature_local _PRINTED
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "WindowLight.cginc"
            sampler2D _Print;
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
                // Group each house's windows in the unscaled night street.
                // Only the distant emissive panes change, never the festoon.
                if (_Glow > 0 && _CatWindow.w > .5 && o.world.z > 4.96 && o.world.y < .21)
                {
                    float house = floor(.685 * o.world.x / max(.1, _CatLamp.x) + .02);
                    float phase = house * 2.4 + step(5.5, o.world.z);
                    float lit = smoothstep(-.78,-.55, sin(phase + .238 * _CatWindow.x));
                    o.tint *= lerp(1, .042 + 1.14 * lit, saturate(_CatRoom.x * _CatRoom.y));
                }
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
                #if defined(_PRINTED)
                    skin *= tex2D(_Print, i.uv).rgb;
                #endif
                float ao=.65+.35*smoothstep(.015,.27,i.world.y);
                float3 light=roomLight(i.world,n,visible);
                light=lerp(light,min(light,1.04),_Softness);
                float3 diffuse=skin * light * ao;
                float3 env=reflect(-v,n);
                float metal=lerp(.14,1.17,smoothstep(-.24,.31,env.y))+
                    .37*exp2(-20*abs(env.x+.23));
                // Glazed ceramic picks up a warm return from the wood below the rim.
                float glaze = smoothstep(.42,.71,_Gloss) * (1-_Metal);
                float reflection = pow(saturate(dot(env,float3(.77,.43,-.47))),16);
                diffuse += glaze * (skin*float3(.22,.136,.07)*saturate(-n.y+.26)
                    + float3(.35,.32,.28)*(reflection+.29*rim));
                diffuse=lerp(diffuse,skin*metal,_Metal);
                diffuse+=(_Gloss*_Gloss*shine*(.45+_Metal)*visible)*_LightColor0.rgb;
                diffuse+=rim*(.052*_Softness+.12*_Metal)*(.42+skin);
                #if defined(_PRINTED)
                    diffuse += _Glow * skin;
                #else
                    // The folds and the rounded bulbs scatter light differently.
                    // Preserve their local shading when the hanging lights brighten.
                    float lamp = smoothstep(.17,.39,i.world.y);
                    float fold = saturate(dot(n,float3(-.65,.61,.45)));
                    float3 paper = skin * (.26 + .72*fold) + .07*rim;
                    diffuse = lerp(diffuse, paper, lamp*saturate(_Glow*1.8));
                    float blink = sin(3*i.world.x+_CatWindow.x*1.9);
                    float power = lerp(.93, .96*_CatRoom.z, lamp);
                    diffuse += _Glow*skin*(power+.1*blink*_CatRoom.y);
                #endif
                return float4(diffuse,1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
