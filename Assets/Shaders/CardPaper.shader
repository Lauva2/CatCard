Shader "CatCard/CardPaper"
{
    Properties
    {
        _Face ("Face", 2D) = "white" {}
        _Back ("Back", 2D) = "white" {}
        [PerRendererData] _SkinPaper ("Stock", 2D) = "white" {}
        [PerRendererData] _SkinInk ("Suit ink", Vector) = (0,0,0,0)
        [PerRendererData] _Linen ("Linen finish", 2D) = "gray" {}
        [PerRendererData] _Plates ("Portrait frames", 2D) = "black" {}
        [PerRendererData] _Parts ("Portrait pieces", 2D) = "black" {}
        [PerRendererData] _Court ("Expression", Vector) = (0,0,0,0)
        [PerRendererData] _Suit ("Printed suit", Float) = 0
        [PerRendererData] _Aim ("Directed play", Float) = 0
        [PerRendererData] _Selected ("Selected", Float) = 0
        [PerRendererData] _Link ("Matching edge", Float) = 0
        [PerRendererData] _ScoreShade ("Score shading", Float) = 0
        [PerRendererData] _Foil ("Gold reflectance", Float) = 0
        [PerRendererData] _Tally ("Score accent", Vector) = (0,0,0,0)
        [PerRendererData] _Glint ("Pointer", Vector) = (0,0,0,0)
        [PerRendererData] _Bend ("Paper flex", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGINCLUDE
        #include "UnityCG.cginc"
        float4 _Bend;
        // The same continuous surface deforms the print, bevel and shadow.
        // Correct the normal by the slopes of the bend along both axes.
        void flex(inout float4 vertex, inout float3 normal)
        {
            float2 p = vertex.xy;
            vertex.z -= dot(_Bend.xy, p * p) + _Bend.z * p.x * p.y;
            normal.xy += normal.z * (2 * _Bend.xy * p + _Bend.z * p.yx);
        }
        ENDCG
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "WindowLight.cginc"
            #include "CourtPrint.cginc"
            #include "CardSkin.cginc"
            sampler2D _Face, _Back, _Linen;
            float _Selected, _Link, _ScoreShade, _Foil, _Aim;
            float4 _Glint, _Tally;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float2 region : TEXCOORD1; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 uv : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 world : TEXCOORD2;
                SHADOW_COORDS(3)
            };
            v2f vert(appdata v)
            {
                v2f o;
                flex(v.vertex,v.normal);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = float3(v.uv, v.region.x);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.world = mul(unity_ObjectToWorld,v.vertex).xyz;
                TRANSFER_SHADOW(o)
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv.xy;
                float3 n = normalize(i.normal);
                UNITY_LIGHT_ATTENUATION(visible,i,i.world);
                float3 light = _WorldSpaceLightPos0.xyz;
                float ndl = dot(light,n);
                float3 gold = float3(1,.63,.105);
                float3 baseColor;
                if (i.uv.z > 1.5)
                {
                    // A narrow opaque paper core between the two ivory plies.
                    float depth = abs(uv.y - .5);
                    float3 stock = lerp(float3(.32,.24,.17), float3(.91,.80,.63), smoothstep(.038,.13,depth));
                    stock *= .85 + .15*smoothstep(.27,.47,depth);
                    baseColor = lerp(stock,gold,_Selected) * (.78 + .25*ndl);
                }
                else
                {
                    baseColor = i.uv.z > .5 ? tex2D(_Back,uv).rgb : tex2D(_Face,uv).rgb;
                    UNITY_BRANCH if (_Court.x > 0 && i.uv.z < .5) baseColor = courtPrint(uv,baseColor);
                    UNITY_BRANCH if (_SkinInk.w > 0 && i.uv.z < .5) baseColor = skinPrint(uv,baseColor);
                    float grain = clamp(tex2D(_Linen, uv*float2(.706,1)).r - .546, -.13, .13);
                    baseColor *= (.86 + .16*saturate(ndl)) * (1 + .91*grain);
                    float2 edge = abs(uv-.5)*float2(1,1.416667) - float2(.42,.62833);
                    float distanceToCorner = length(max(edge,0));
                    float rim = 1 - smoothstep(.053,.060, distanceToCorner);
                    baseColor = lerp(baseColor, gold, _Selected * (1-rim));
                    // A soft cool edge is distinct from the solid gold selection.
                    float link = _Link * smoothstep(.028, .066, distanceToCorner);
                    baseColor = lerp(baseColor, float3(.10,.86,.72), link);
                    baseColor += link * float3(.052,.25,.18);
                    // A second fine inner keyline differentiates a locked drop
                    // from an ordinary related card, including in greyscale.
                    float key = 1 - smoothstep(.004,.011,abs(distanceToCorner-.029));
                    float3 aimInk = _Aim > 0 ? float3(.015,.63,.40) : float3(.92,.12,.045);
                    baseColor = lerp(baseColor, aimInk, abs(_Aim)*max(key*.84,1-rim));
                    float3 view = normalize(UnityWorldSpaceViewDir(i.world));
                    float spec = pow(saturate(dot(normalize(view+light),n)),29);
                    float3 reflected = reflect(-view,n);
                    float band = saturate(1 - abs(uv.x + uv.y*.36 - .68 + reflected.x*.77
                        + reflected.z*.36 - _Glint.x*.26)*2.38);
                    float satin = (.022 + .045*_Glint.y)*spec + (.019 + .073*_Glint.y)*band*band;
                    baseColor += satin * (1 + 2.5*grain) * float3(1,.92,.79);
                    baseColor += _Selected*.03*gold;
                    // Slide the reflection over the bent paper.
                    float streak = saturate(1 - abs(uv.x + .29*uv.y - _Glint.z) * 3.3);
                    baseColor += _Glint.w * streak * streak * float3(.135,.088,.034);
                    // Ink follows the actual bevel without covering the corner indices.
                    float border = smoothstep(.039, .047, distanceToCorner);
                    baseColor = lerp(baseColor, _Tally.rgb, border * _Tally.w);
                    baseColor += _Tally.rgb * _Tally.w * (.055 + .22 * border);
                    if (_Foil > 0)
                    {
                        // Catch the window in the gilded bevel, with two brief
                        // pin highlights where the band crosses its long edges.
                        float rimLight = smoothstep(.025,.045,distanceToCorner);
                        float along = abs(uv.x + .29*uv.y - _Glint.z);
                        float flash = saturate(1 - along * 8);
                        float spark = saturate(1 - along * 27);
                        float bevel = saturate(1 - abs(distanceToCorner - .052) * 42);
                        baseColor = lerp(baseColor, float3(1,.45,.018), rimLight * _Foil);
                        baseColor += _Foil * (flash * flash * rimLight * float3(1,.48,.09)
                            + spark * spark * bevel * float3(1.5,1.22,.88));
                    }
                }
                // Only the other cards in the layout recede during the count.
                baseColor *= 1 - _ScoreShade * (1 - _Tally.w);
                float beam = windowBeam(i.world);
                baseColor *= (.825 + .155*visible + .12*visible*beam) * lerp(float3(1,1,1),_LightColor0.rgb,.22);
                return float4(baseColor,1);
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex cast
            #pragma fragment shadow
            #pragma multi_compile_shadowcaster
            struct caster { V2F_SHADOW_CASTER; };
            caster cast(appdata_base v)
            {
                caster o;
                flex(v.vertex,v.normal);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            float4 shadow(caster i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
