#ifndef CATCARD_COURT_PRINT
#define CATCARD_COURT_PRINT

sampler2D _Plates, _Parts;
float4 _Court; // rank, head or ruff, left ear/blink/gaze X, right ear/gaze Y
float _Suit;

// Registration is measured on the exported 576 x 816 print from the upper
// left. Each sprite is rigid. Only the pivots and offsets change at runtime.
float2 courtLocal(float2 p, float2 pivot, float radians)
{
    float s, c;
    sincos(radians,s,c);
    p -= pivot;
    return pivot + float2(p.x*c + p.y*s, p.y*c - p.x*s);
}

float2 courtUV(float2 p, float2 cell, float2 grid)
{
    float2 local = (p - float2(80,112)) / float2(416,512);
    float2 uv = (clamp(local,.008,.992) + cell) / grid;
    return float2(uv.x, 1 - uv.y);
}

float3 courtLayer(float3 bg, float2 p, float2 cell, float opacity)
{
    float4 ink = tex2D(_Parts,courtUV(p,cell,float2(2,2)));
    return lerp(bg,ink.rgb,ink.a * opacity);
}

float3 courtPrint(float2 uv, float3 original)
{
    float2 p = float2(uv.x, 1-uv.y) * float2(576,816);
    float2 edge = min(p-float2(80,112),float2(496,624)-p);
    float mask = smoothstep(8,16,min(edge.x,edge.y));
    float3 paper = original;
    if (_Court.x == 12)
    {
        float2 ruff = p + float2(-1.5,7.5)*_Court.y;
        paper = courtLayer(original,ruff,float2(0,0),_Court.y);
        float blink = _Court.z;
        paper = courtLayer(paper,p,float2(1,0),smoothstep(.02,.27,blink));
        paper = courtLayer(paper,p,float2(0,1),smoothstep(.32,.67,blink));
        paper = courtLayer(paper,p+float2(0,3*blink),float2(1,1),blink);
    }
    else
    {
        float2 cell = float2(_Court.x == 13 ? 1 : 0,_Suit);
        paper = tex2D(_Plates,courtUV(p,cell,float2(2,4))).rgb;
        if (_Court.x == 11)
        {
            float2 head = courtLocal(p+float2(0,3)*_Court.y,float2(290,428),.104*_Court.y);
            float2 left = courtLocal(head,float2(193,302),.161*_Court.z);
            float2 right = courtLocal(head,float2(382,290),-.17*_Court.w);
            paper = courtLayer(paper,left,float2(1,0),1);
            paper = courtLayer(paper,right,float2(0,1),1);
            paper = courtLayer(paper,head,float2(0,0),1);
            paper = courtLayer(paper,p,float2(1,1),1);
        }
        else
        {
            float2 head = courtLocal(p+float2(-2,14)*_Court.y,float2(295,464),-.031*_Court.y);
            float2 pupils = head - float2(5.3,-3.4)*_Court.zw;
            paper = courtLayer(paper,head,float2(0,0),1);
            paper = courtLayer(paper,pupils,float2(1,0),1);
            paper = courtLayer(paper,p,float2(0,1),1);
        }
    }
    return lerp(original,paper,mask);
}
#endif
