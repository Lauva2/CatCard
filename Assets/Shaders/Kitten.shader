Shader "CatCard/Kitten"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "WindowLight.cginc"
            #include "UnitySprites.cginc"

            struct Paper
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                fixed4 color : COLOR;
            };

            Paper vert(appdata_t v)
            {
                Paper o;
                float4 pos = UnityFlipSprite(v.vertex.xyz, _Flip);
                o.vertex = UnityObjectToClipPos(pos);
                o.world = mul(unity_ObjectToWorld, pos).xyz;
                o.uv = v.texcoord;
                o.color = v.color * _Color * _RendererColor;
                return o;
            }

            fixed4 frag(Paper i) : SV_Target
            {
                // Only the window changes the ink. No specular highlights
                // or surface normals on the illustrated face.
                fixed4 c = SampleSpriteTexture(i.uv) * i.color;
                float sun = windowBeam(i.world);
                c.rgb *= lerp(float3(.97,.94,.91), float3(1.09,1.05,1.01), sun);
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
