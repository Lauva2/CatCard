Shader "CatCard/Table tap"
{
    Properties
    {
        _MainTex ("Paw, arcs, shavings and thread", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent-15" "RenderType"="Transparent" "ForceNoShadowCasting"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Hits[6]; // board x, world z, life remaining, turn
            float4 _Finish; // aspect correction, surface index
            struct Patch { float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 part:TEXCOORD1; };
            struct Ink { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 tint:COLOR; };

            float2 turn(float2 p, float a)
            {
                float s, c;
                sincos(a, s, c);
                return float2(c*p.x - s*p.y, s*p.x + c*p.y);
            }

            Ink vert(Patch v)
            {
                Ink o;
                float4 hit = _Hits[(int)v.part.x];
                if (hit.z <= 0)
                {
                    o.pos = float4(0,0,0,1);
                    o.tint = 0;
                    o.uv = 0;
                    return o;
                }

                float t = 1 - hit.z, part = v.part.y;
                float material = _Finish.y;
                bool cloth = material == 2;
                bool moon = material == 3;
                float3 gleam = moon ? float3(.49,.78,1) : cloth ? float3(.85,.96,.75) :
                    material == 1 ? float3(1,.69,.26) : float3(1,.61,.19);
                float3 shadow = moon ? float3(.026,.031,.085) : cloth ?
                    float3(.013,.068,.048) : float3(.092,.026,.006);
                float2 centre = hit.xy * float2(_Finish.x, 1);
                float2 corner = v.uv - .5;
                float angle = hit.w * .88;
                float y = .014;
                float tile, size, opacity;
                float3 ink;
                if (part < .5)
                {
                    // A soft contact darkens the material before the pad lifts.
                    tile = 1;
                    ink = shadow;
                    size = .55 + .54 * smoothstep(0,.34,t);
                    opacity = .62 * (1 - smoothstep(.06,.53,t));
                }
                else if (part < 2.5)
                {
                    // Offset the edge highlight one or two pixels from the
                    // impression, keeping both on the plane of the actual desk.
                    float press = smoothstep(0,.12,t) - .32 * smoothstep(.12,.3,t);
                    tile = 0;
                    size = .39 + .23 * press - .08 * smoothstep(.47,1,t);
                    opacity = 1 - smoothstep(.28,.96,t);
                    if (part < 1.5)
                    {
                        centre += float2(.009,-.024);
                        ink = gleam;
                        opacity *= .89;
                    }
                    else
                    {
                        ink = lerp(shadow, gleam, .68 * (1 - smoothstep(.01,.21,t)));
                        opacity *= moon ? .68 : .79;
                    }
                }
                else if (part < 3.5)
                {
                    // Broken brush strokes, expanding quickly and then easing.
                    tile = 2;
                    float u = saturate(t * 1.72);
                    size = .41 + (cloth ? .67 : 1.02) * (1 - (1-u)*(1-u));
                    opacity = (cloth ? .34 : .79) * (1 - smoothstep(.055,.53,t));
                    angle = hit.w * 7 + u * .21;
                    ink = gleam;
                }
                else
                {
                    // The off-line mesh supplies a different heading and flight
                    // duration for each fleck. Slow fibres hang in the air.
                    float seed = v.part.w;
                    float u = saturate(t * (cloth ? 1.12 : 1.32) / (.73 + seed * .51));
                    float arc = 4*u*(1-u);
                    float reach = (.43 + seed*.53) * (cloth ? .78 : 1);
                    float2 direction = turn(float2(1,0), v.part.z + hit.w*5);
                    centre += direction * (.14 + reach * (1-(1-u)*(1-u)));
                    y += arc * (.085 + .18 * seed);
                    float spin = hit.w + v.part.z + u * (2 + 3 * seed);
                    angle = moon ? .42*spin : spin;
                    bool mote = part >= 11;
                    if (!mote && !cloth && !moon) corner.y *= .35 + .65*abs(cos(spin));
                    tile = mote ? 3 : 4 + material + 4*fmod(part,3);
                    size = (mote ? .053 : cloth || moon ? .166 : .123) * (.65 + seed*.67) * (.45+.55*arc);
                    ink = lerp(gleam, float3(1,.94,.80), .52*seed);
                    if (!moon && !mote && seed < .41) ink = lerp(shadow,gleam,.42);
                    opacity = smoothstep(0,.09,u) * (1 - smoothstep(.55,1,u));
                }
                float2 p = centre + turn(corner * size, angle);
                // Keep the ground print inside the rim of the physical model.
                float edge = min(8.11-abs(p.x / _Finish.x),min(p.y+4, (moon ? 4.43 : 5.04)-p.y));
                opacity *= smoothstep(-.02,.12,edge);
                o.pos = mul(UNITY_MATRIX_VP,float4(p.x,y,p.y,1));
                float2 cell = float2(fmod(tile,4),3-floor(tile*.25));
                o.uv = (cell + .012 + v.uv * .976) * .25;
                o.tint = float4(ink,opacity);
                return o;
            }

            float4 frag(Ink i) : SV_Target
            {
                return float4(i.tint.rgb,tex2D(_MainTex,i.uv).a * i.tint.a);
            }
            ENDCG
        }
    }
}
