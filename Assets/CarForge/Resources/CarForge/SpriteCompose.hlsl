#ifndef CARFORGE_SPRITE_COMPOSE
#define CARFORGE_SPRITE_COMPOSE
// Places one generated sprite on the low-resolution canvas. Depth is metres along the camera axis.
Texture2D<float4> _SpriteCol; Texture2D<float> _SpriteDepth;
float4 _Rect;        // x, y, w, h in canvas pixels
float2 _TexSize;
float _AnchorDepth, _DepthRange;
float4 _Tint;        // rgb + amount
float4 _Fade;        // x = threshold, y = 1 shows the pixels below it, 0 those above: two sprites can dissolve into each other
float4 _Cut;         // height in metres, side (1 below, -1 above, 0 off), dither band, metres per pixel
float4 _Anchor;      // pivot pixel x, y, camera up.y, camera forward.y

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
struct Pixel { float4 col : SV_Target0; float z : SV_Target1; float depth : SV_Depth; };
Pixel frag(V2F i)
{
    Pixel o;
    int3 t = int3(clamp(int2(i.uv * _TexSize), 0, int2(_TexSize) - 1), 0);
    float4 c = _SpriteCol.Load(t);
    float d = _SpriteDepth.Load(t), z = _AnchorDepth + d;
    int2 fromPivot = t.xy - int2(_Anchor.xy);
    float b = Bayer(fromPivot) + 0.5;
    clip(_Fade.y > 0.5 ? _Fade.x - b : b - _Fade.x);
    #ifdef COMPOSE_OPAQUE
    clip(c.a - 0.95);
    if (_Cut.y != 0)
    {   // height above the sprite's own ground, rebuilt from pixel position and stored depth
        float h = (fromPivot.y + 0.5) * _Cut.w * _Anchor.z + d * _Anchor.w;
        bool below = h < _Cut.x + (b - 0.5) * _Cut.z;
        clip(below == (_Cut.y > 0) ? 1 : -1);
    }
    #else
    clip(c.a < 0.02 || c.a > 0.95 ? -1 : 1);
    z -= 0.2; // win against the floor, lose against anything standing on it
    #endif
    c.rgb = lerp(c.rgb, _Tint.rgb, _Tint.a);
    o.col = c;
    o.z = saturate(z / _DepthRange + 0.5);
    o.depth = o.z;
    #if UNITY_REVERSED_Z
    o.depth = 1 - o.depth;
    #endif
    return o;
}
#endif
