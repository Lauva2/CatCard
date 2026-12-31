#ifndef CATCARD_CARD_SKIN
#define CATCARD_CARD_SKIN
sampler2D _SkinPaper;
float4 _SkinInk; // Linear ink colour, then print type (0 classic, 1 pips, 2 portrait).

float3 skinPrint(float2 uv, float3 original)
{
    float3 stock = tex2D(_SkinPaper, uv).rgb;
    // Every original ink has one dark channel. The ivory paper has a
    // minimum channel of .896 in linear space. Keep the antialiased edges.
    float white = min(original.r,min(original.g,original.b));
    float coverage = saturate((.875-white)/.84);
    if (_SkinInk.w > 1.5)
    {
        // The corner indices use the new ink. Keep the central panel, its
        // reversed suit marks and the animated portraits in their own colours.
        float2 indexUV = uv.y > .5 ? float2(uv.x,1-uv.y) : float2(1-uv.x,uv.y);
        if (indexUV.x > .21 || indexUV.y > .33)
        {
            float2 d = abs(uv-.5)*float2(360,510);
            if (d.x < 99 && d.y < 217 && d.x+d.y < 295) return original;
            return lerp(original,stock,smoothstep(.46,.88,white));
        }
    }
    return lerp(stock,_SkinInk.rgb,coverage);
}
#endif
