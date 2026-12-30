#ifndef CARFORGE_SPRITE_COMPOSE
#define CARFORGE_SPRITE_COMPOSE
// Places one generated sprite on the low-resolution canvas. Depth is metres along the camera axis.
Texture2D<float4> _SpriteCol; Texture2D<float> _SpriteDepth;
float4 _Rect;        // x, y, w, h in canvas pixels
float2 _TexSize;
float _AnchorDepth, _DepthRange;
float4 _Tint;        // rgb + amount

struct V2F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
V2F vert(uint id : SV_VertexID)
{
    static const float2 c[6] = { float2(0, 0), float2(0, 1), float2(1, 1), float2(0, 0), float2(1, 1), float2(1, 0) };
    V2F o;
    float2 uv = c[id];
    o.pos = mul(_SpriteVP, float4(_Rect.xy + uv * _Rect.zw, 0, 1));
    o.uv = uv; // row 0 is the bottom of the image: every sprite pass uses render-texture projection
    return o;
}
float4 frag(V2F i, out float depth : SV_Depth) : SV_Target
{
    int3 t = int3(clamp(int2(i.uv * _TexSize), 0, int2(_TexSize) - 1), 0);
    float4 c = _SpriteCol.Load(t);
    float z = _AnchorDepth + _SpriteDepth.Load(t);
    #ifdef COMPOSE_OPAQUE
    clip(c.a - 0.95);
    #else
    clip(c.a < 0.02 || c.a > 0.95 ? -1 : 1);
    z -= 0.2; // win against the floor, lose against anything standing on it
    #endif
    c.rgb = lerp(c.rgb, _Tint.rgb, _Tint.a);
    depth = saturate(z / _DepthRange + 0.5);
    #if UNITY_REVERSED_Z
    depth = 1 - depth;
    #endif
    return c;
}
#endif
