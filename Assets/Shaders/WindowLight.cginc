#ifndef CATCARD_WINDOW_LIGHT
#define CATCARD_WINDOW_LIGHT
#include "UnityCG.cginc"
#include "Lighting.cginc"
#include "AutoLight.cginc"

float4 _CatWindow;   // local time, side of the room, intensity, moonlight
float4 _CatLamp;     // width relative to 16:9, breeze, beam drift, transmission
float4 _CatRoom;     // air opacity, motion, festoon brightness, reading lamp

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
    // The open sill has no mullions. A broad shaft of blue light reaches
    // across the boards. Warm lights are carried by the festoon separately.
    if (_CatWindow.w > .5)
    {
        float moon = (p.x + .82*p.y + 3.8) * .278;
        return _CatWindow.z * _CatLamp.w * (.035 + .83*exp2(-moon*moon*1.92));
    }
    // A shaded lamp above the left side of the knitting, with a soft falloff.
    if (_CatRoom.w > .5)
    {
        float2 lamp = (p + float2(5.6,1.25))*float2(.172,.239);
        return _CatWindow.z * (.91*exp2(-dot(lamp,lamp)*1.32) + .10);
    }
    float2 pane = float2(p.x+.58*p.y, p.y-.28*p.x);
    float band = smoothstep(-9.8,-7.7,pane.x) * (1-smoothstep(-3.6,-.22,pane.x));
    band *= smoothstep(-2.6,1.4,pane.y);
    float vertical = abs(frac((pane.x+.28)*.297)-.5);
    float horizontal = abs(frac((pane.y-1.2)*.245)-.5);
    float bars = smoothstep(.007,.104,vertical) * smoothstep(.006,.110,horizontal);
    float2 q = p+float2(.19*_CatLamp.y,.19*sin(_CatWindow.x*.82));
    float branch = leafShade(q-float2(-6.38,2.12),float2(.72,-.69));
    branch += leafShade(q-float2(-5.41,2.73),float2(.99,.14));
    branch += leafShade(q-float2(-7.22,1.62),float2(.33,-.94));
    branch += leafShade(q-float2(-6.63,3.57),float2(.5,.864));
    branch += leafShade(q-float2(-5.02,1.57),float2(.82,-.57));
    return _CatWindow.z * _CatLamp.w * saturate(band * (.055+.86*bars) * (1-.89*saturate(branch)));
}

// The hanging lights share the scale of the play area on narrow screens
// and stop moving apart at 16:9. Keep the reflected pools underneath them.
float2 lanternOffset(float3 world)
{
    return float2(abs(world.x) / clamp(_CatLamp.x, .1, 1) - 4.80, world.z - 4.2);
}

float3 roomLight(float3 world, float3 normal, float visibility)
{
    float moon = _CatWindow.w;
    float diffuse = saturate(dot(normal, _WorldSpaceLightPos0.xyz));
    float sky = .55 + .45 * saturate(normal.y);
    float beam = windowBeam(world);
    float3 indirect = lerp(float3(.375,.36,.385),float3(.32,.38,.54),moon) * sky;
    float3 sun = _LightColor0.rgb * (.49 + 2.2*beam) * diffuse * visibility;
    float3 light = indirect + sun;
    if (moon > .5)
    {
        float2 offset = lanternOffset(world);
        float spill = exp2(-dot(offset*float2(.41,1.1),offset));
        light += _CatRoom.z * spill * float3(2.1,.74,.22);
    }
    return light;
}
#endif
