Shader "CatCard/Tabletop"
{
    Properties
    {
        _TableMap ("Base colour", 2D) = "white" {}
        _Relief ("Fibre relief", Range(0,6)) = 1.3
        _Reflection ("Sheen", Range(0,.1)) = .02
        _Detail ("Fine texture", Range(0,1)) = .35
        _Tint ("Surface tint", Color) = (1,1,1,1)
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
            sampler2D _TableMap;
            float4 _TableMap_TexelSize, _Tint;
            float _Relief, _Reflection, _Detail;
            float4 _CatContact[10];
            sampler2D _SkyMask;
            float4 _SkyPass; // centre XZ, signed intensity (shadow or reflection), wing span

            // Distance to the nearest point of a projected line segment. Points
            // use a zero-length segment. Blend at joints without double shadows.
            float contactShade(float2 positionXZ)
            {
                float occlusion = 0;
                [unroll] for (int i=0; i<10; i+=2)
                {
                    float4 lineData = _CatContact[i];
                    float4 shape = _CatContact[i+1];
                    float2 d = positionXZ - lineData.xy;
                    d -= lineData.zw * saturate(dot(d, shape.xy));
                    float falloff = 1-smoothstep(0, 1, dot(d,d)*shape.z);
                    occlusion = max(occlusion, shape.w * falloff);
                }
                return occlusion;
            }

            struct vertex { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct v2f
            {
                float4 pos:SV_POSITION;
                float2 uv:TEXCOORD0;
                float3 world:TEXCOORD1;
                float3 normal:TEXCOORD2;
                float3 tint:COLOR;
                SHADOW_COORDS(3)
            };
            v2f vert(vertex v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                o.tint = GammaToLinearSpace(v.color.rgb);
                TRANSFER_SHADOW(o)
                return o;
            }
            float4 frag(v2f i):SV_Target
            {
                UNITY_LIGHT_ATTENUATION(visible, i, i.world);
                // Real model UVs, including the bevels. Keep the weave at the same
                // physical scale even when extra table width is visible.
                float width = _CatLamp.x > .001 ? _CatLamp.x : 1;
                float2 uv = float2((i.uv.x-.5)*width+.5, i.uv.y);
                float2 p = float2(i.world.x/width, i.world.z);
                float edge = smoothstep(4.4,8.5,length(p*float2(1,1.08)));
                float2 stepUV = _TableMap_TexelSize.xy;
                float3 base = tex2D(_TableMap,uv).rgb;
                float3 soft = tex2Dbias(_TableMap,float4(uv,0,2.55)).rgb;
                float3 dx = tex2D(_TableMap,uv+float2(stepUV.x,0)).rgb-base;
                float3 dz = tex2D(_TableMap,uv+float2(0,stepUV.y)).rgb-base;
                float3 lum = float3(.26,.61,.13);
                // Keep the fibre contrast strongest by the trim and quieter behind the cards.
                float detail = lerp(_Detail,.73,edge);
                float3 slope = float3(dot(dx,lum),0,dot(dz,lum));
                float3 n = normalize(i.normal - slope * (_Relief*detail*saturate(i.normal.y)));
                float3 reflection = normalize(_WorldSpaceLightPos0.xyz+normalize(UnityWorldSpaceViewDir(i.world)));
                float highlight = pow(saturate(dot(n,reflection)),32) * _Reflection * visible;
                float3 paper = lerp(soft,base,detail) * _Tint.rgb * i.tint;
                // Project the two prints on the wood only. A flying shadow
                // interrupts the sun, leaving ambient and indirect light intact.
                UNITY_BRANCH if (_SkyPass.z < 0)
                {
                    float2 offset = p - _SkyPass.xy;
                    float2 bird = float2(dot(offset,float2(.95,-.32)),dot(offset,float2(.32,.95)));
                    float2 mask = float2(.5,.625) + bird * float2(.39,.4 / _SkyPass.w);
                    mask.y = max(.25, mask.y);
                    visible *= saturate(1 + .76 * _SkyPass.z * tex2D(_SkyMask,mask).a);
                }
                float3 light = roomLight(i.world,n,visible);
                float3 color = paper * light + highlight * _LightColor0.rgb;
                float sunset = saturate(-_CatWindow.y);
                // The dark walnut desk catches the last of the afternoon sun.
                if (sunset > 0)
                    color += windowBeam(i.world) * visible * (paper*float3(2.67,2.01,1.86)+float3(.22,.105,.041));
                if (_CatWindow.w > .5)
                {
                    // Reflect the warm paper lights on the upper part of the varnished sill.
                    float2 d = lanternOffset(i.world);
                    float glow = exp2(-dot(d*float2(.61,1.25),d));
                    float streak = exp2(-dot(d*float2(3.4,.47),d));
                    float3 amber = lerp(float3(.168,.071,.016), float3(.21,.049,.023), step(0,p.x));
                    color += _CatRoom.z * (glow + .33 * streak) * amber * (.51+paper*3);
                }
                float across = min(8.14-abs(p.x),4.57-abs(p.y-.53));
                color *= lerp(.61,1,smoothstep(.02,.64,across));

                // Colour grading around the edge keeps the type on quiet values.
                float header = smoothstep(1.4,3.95,p.y) * (1-smoothstep(5.2,7.8,p.x));
                float cards = 1-smoothstep(.84,2.48,length(p-float2(7.2,1.75)));
                float sound = smoothstep(2.95,4.64,p.y)*smoothstep(6.45,7.86,p.x);
                float shade = lerp(max(header,cards*.65),sound,sunset);
                color *= (1-.25*edge-.13*shade)/(1+dot(color,lum)*(.89+5.15*shade));
                UNITY_BRANCH if (_SkyPass.z > 0)
                {
                    float2 offset = p - _SkyPass.xy;
                    float2 trail = float2(dot(offset,float2(.91,.417)),dot(offset,float2(-.417,.91)));
                    float2 mask = .125 + trail * .45;
                    mask.y = min(.25, mask.y);
                    color += _SkyPass.z * tex2D(_SkyMask,mask).a * float3(.22,.36,.52);
                }
                color *= 1-contactShade(i.world.xz)*smoothstep(-.5,0,i.world.y);
                return float4(color,1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
