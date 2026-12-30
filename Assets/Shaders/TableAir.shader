Shader "CatCard/Table air"
{
    Properties
    {
        _MainTex ("Motes, light and steam", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "ForceNoShadowCasting"="True" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _CatWindow, _CatRoom;
            struct Vertex { float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct Air { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 tint:COLOR; };

            Air vert(Vertex v)
            {
                Air o;
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                float motion = _CatRoom.y;
                float t = _CatWindow.x, seed = v.color.a;
                float a = t * (.52 + .41 * seed) + 37 * seed;
                float opacity;
                // Each patch is part of the imported mesh. All its vertices share
                // a phase in the alpha channel, with UVs pointing to a single print.
                if (v.uv.x > .5)
                {
                    float rise = v.uv.y;
                    float s = a * 1.85 - rise * 6;
                    world.x += motion * rise * (.12 * sin(s) + .045 * cos(2*s));
                    world.y += motion * rise * .12 * sin(.83*a);
                    opacity = .163 + motion * .063 * sin(s + rise*2);
                }
                else if (v.uv.y > .5)
                {
                    world += motion * float3(.31*sin(.78*a),.17*sin(a),.23*cos(.7*a));
                    float glint = .5 + .5 * cos(a*1.18 + seed);
                    opacity = .045 + .49 * lerp(.35, glint * glint, saturate(motion));
                    opacity *= _CatWindow.z;
                }
                else
                {
                    opacity = _CatRoom.z * (.58 + motion*.074*sin(a*1.51));
                }
                o.pos = mul(UNITY_MATRIX_VP,float4(world,1));
                o.uv = v.uv;
                o.tint = float4(GammaToLinearSpace(v.color.rgb), opacity * _CatRoom.x);
                return o;
            }

            fixed4 frag(Air i):SV_Target
            {
                return fixed4(i.tint.rgb, i.tint.a * tex2D(_MainTex, i.uv).a);
            }
            ENDCG
        }
    }
}
