#ifndef CATCARD_WINDOW_LIGHT
#define CATCARD_WINDOW_LIGHT
#include "UnityCG.cginc"
#include "Lighting.cginc"
#include "AutoLight.cginc"

float4 _CatWindow;   // local time, side of the room, intensity, moonlight
float4 _CatLamp;     // width relative to 16:9, breeze, beam drift, transmission

float leafShade(float2 p, float2 direction)
{
    float2 q = float2(dot(p,direction), dot(p,float2(-direction.y,direction.x)));
    float outline = abs(q.x) * .93 + q.y*q.y*8.4;
    return 1-smoothstep(.46,1.31,outline);
}

float windowBeam(float3 world)
{
    // Intersect the light ray with the table. Panes line up on the top, the
    // raised rim and the cards, including cards flipping through the light.
    float2 p = world.xz - world.y * _WorldSpaceLightPos0.xz / max(.25, _WorldSpaceLightPos0.y);
    p.x *= _CatWindow.y / max(.1, _CatLamp.x);
    p += float2(1,.33) * _CatLamp.z;
    float2 pane = float2(p.x+.58*p.y, p.y-.28*p.x);
    float band = smoothstep(-9.8,-7.7,pane.x) * (1-smoothstep(-3.6,-.22,pane.x));
    band *= smoothstep(-2.6,1.4,pane.y);
    float vertical = abs(frac((pane.x+.28)*.297)-.5);
    float horizontal = abs(frac((pane.y-1.2)*.245)-.5);
    float bars = smoothstep(.014,.086,vertical) * smoothstep(.011,.092,horizontal);
    float2 q = p+float2(.19*_CatLamp.y,.19*sin(_CatWindow.x*.82));
    float branch = leafShade(q-float2(-6.38,2.12),float2(.72,-.69));
    branch += leafShade(q-float2(-5.41,2.73),float2(.99,.14));
    branch += leafShade(q-float2(-7.22,1.62),float2(.33,-.94));
    branch += leafShade(q-float2(-6.63,3.57),float2(.5,.864));
    branch += leafShade(q-float2(-5.02,1.57),float2(.82,-.57));
    return _CatWindow.z * _CatLamp.w * saturate(band * (.045+.955*bars) * (1-.87*saturate(branch)));
}

float3 roomLight(float3 world, float3 normal, float visibility)
{
    float moon = _CatWindow.w;
    float diffuse = saturate(dot(normal, _WorldSpaceLightPos0.xyz));
    float sky = .55 + .45 * saturate(normal.y);
    float beam = windowBeam(world);
    float3 indirect = lerp(float3(.375,.36,.385),float3(.32,.38,.54),moon) * sky;
    float3 sun = _LightColor0.rgb * (.49 + 2.2*beam) * diffuse * visibility;
    return indirect + sun;
}
#endif
