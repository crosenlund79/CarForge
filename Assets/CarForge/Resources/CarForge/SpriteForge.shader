// CarForge sprite generation and composition. Driven only through CommandBuffers with explicit matrices, so it does
// not depend on the active render pipeline, scene lights or cameras. Colours are handled in gamma space until output.
Shader "Hidden/CarForge/SpriteForge"
{
    HLSLINCLUDE
    #pragma target 4.5
    #include "UnityCG.cginc"

    #define KIND_CHROME 1
    #define KIND_GLASS 2
    #define KIND_EMISSIVE 3
    #define KIND_CATCHER 4
    #define PART_STRIDE 48

    float4x4 _Model, _NormalM, _SpriteVP, _LightVP;
    float3 _CamFwd, _LightDir;          // both point away from their source, into the scene
    float4 _MatColor[48], _MatProps[48]; // props: kind, voting priority, gloss, texture noise
    float _PartId, _Ambient, _ShadowBias;
    Texture2D<float> _ShadowMap;
    float _ShadowSize;

    struct MeshIn { float3 pos : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
    struct MeshOut { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; nointerpolation float mat : TEXCOORD2; float3 op : TEXCOORD3; };

    MeshOut Vert(MeshIn v, float4x4 vp)
    {
        MeshOut o;
        float4 w = mul(_Model, float4(v.pos, 1));
        o.wp = w.xyz;
        o.op = v.pos;
        o.pos = mul(vp, w);
        o.n = mul((float3x3)_NormalM, v.normal);
        o.mat = v.uv.x;
        return o;
    }
    float4 FullVert(uint id : SV_VertexID) : SV_POSITION
    {
        return float4(id == 1 ? 3 : -1, id == 2 ? 3 : -1, 0.5, 1);
    }
    float Bayer(int2 p)
    {
        static const float m[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        return (m[(p.y & 3) * 4 + (p.x & 3)] + 0.5) / 16.0 - 0.5;
    }
    float Hash(float3 p) { return frac(sin(dot(floor(p), float3(12.9898, 78.233, 37.719))) * 43758.5453); }
    ENDHLSL

    SubShader
    {
        Cull Off

        Pass // 0: light depth
        {
            ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            MeshOut vert(MeshIn v) { return Vert(v, _LightVP); }
            float frag(MeshOut i) : SV_Target
            {
                clip(_MatProps[(int)round(i.mat)].x == KIND_CATCHER ? -1 : 1);
                return dot(i.wp, _LightDir);
            }
            ENDHLSL
        }

        Pass // 1: surface buffer at supersampled resolution
        {
            ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            MeshOut vert(MeshIn v) { return Vert(v, _SpriteVP); }

            float Lit(float3 wp, float3 n)
            {
                float4 lp = mul(_LightVP, float4(wp + n * 0.02, 1));
                float2 uv = lp.xy * 0.5 + 0.5;
                #if UNITY_UV_STARTS_AT_TOP
                uv.y = 1 - uv.y;
                #endif
                float d = dot(wp, _LightDir) - _ShadowBias;
                float lit = 0;
                [unroll] for (int y = 0; y < 2; y++) [unroll] for (int x = 0; x < 2; x++)
                {
                    int2 t = clamp(int2(uv * _ShadowSize - 0.5) + int2(x, y), 0, (int)_ShadowSize - 1);
                    lit += _ShadowMap.Load(int3(t, 0)) >= d ? 0.25 : 0;
                }
                return lit;
            }

            struct Out { float4 surf : SV_Target0; float4 info : SV_Target1; float depth : SV_Target2; };
            Out frag(MeshOut i)
            {
                Out o;
                int mat = (int)round(i.mat);
                float4 props = _MatProps[mat];
                float3 face = normalize(cross(ddy(i.wp), ddx(i.wp)));
                if (dot(face, _CamFwd) > 0) face = -face;
                float3 n = normalize(i.n);
                if (dot(n, face) < 0) n = -n;
                float lit = Lit(i.wp, face);
                float3 base = _MatColor[mat].rgb;
                float cover = 1, L;

                if (props.x == KIND_CATCHER)
                {
                    clip(0.5 - lit);
                    L = 0; cover = 0.5;
                }
                else if (props.x == KIND_EMISSIVE) L = props.z > 0 ? props.z : 1.2; // gloss sets brightness; 0.75 is the plain colour
                else
                {
                    float3 r = reflect(_CamFwd, n);
                    float direct = saturate(dot(n, -_LightDir)) * lit;
                    L = _Ambient * (0.7 + 0.3 * n.y) + (1 - _Ambient) * direct;
                    if (props.x == KIND_CHROME)
                    {
                        float sky = r.y > 0.12 ? lerp(0.85, 1.35, saturate(r.y * 1.3)) : (r.y > -0.18 ? 0.12 : 0.62);
                        L = sky * (0.72 + 0.28 * lit);
                    }
                    else if (props.x == KIND_GLASS)
                    {
                        float streak = frac((i.wp.x + i.wp.y * 1.4 + i.wp.z) * 1.1);
                        L = 0.30 + 0.55 * saturate(r.y) + (streak > 0.78 ? 0.35 : 0) + 0.12 * lit;
                    }
                    else
                    {
                        float3 h = normalize(-_LightDir - _CamFwd);
                        L += props.z * pow(saturate(dot(n, h)), 40) * lit;
                        L += props.z * 0.22 * smoothstep(0.55, 1, n.y);
                        if (props.w > 0) L += (Hash(i.op * 5) - 0.5) * props.w;
                    }
                }
                o.surf = float4(base, saturate(L / 1.5));
                o.info = float4(_PartId * PART_STRIDE + mat, props.y, cover, 0);
                o.depth = dot(i.wp, _CamFwd);
                return o;
            }
            ENDHLSL
        }

        Pass // 2: vote one surface per output pixel
        {
            ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex FullVert
            #pragma fragment frag
            Texture2D<float4> _Surf, _Info; Texture2D<float> _DepthTex;
            float _Super;
            struct Out { float4 surf : SV_Target0; float4 info : SV_Target1; float depth : SV_Target2; };
            Out frag(float4 pos : SV_POSITION)
            {
                Out o; o.surf = 0; o.info = 0; o.depth = 1000;
                int S = (int)_Super; int2 p = int2(pos.xy) * S;
                int count = S * S, k, j;
                float4 s[16], q[16]; float z[16];
                float solid = 0, shade = 0, shadeZ = 0;
                for (k = 0; k < count; k++)
                {
                    int3 t = int3(p + int2((uint)k % (uint)S, (uint)k / (uint)S), 0);
                    s[k] = _Surf.Load(t); q[k] = _Info.Load(t); z[k] = _DepthTex.Load(t);
                    if (q[k].z > 0.9) solid++;
                    else if (q[k].z > 0.1) { shade++; shadeZ += z[k]; }
                }
                if (solid < count * 0.4)
                {
                    if (shade > 0 && shade + solid >= count * 0.5) { o.info.z = 0.5; o.depth = shadeZ / shade; }
                    return o;
                }
                float best = -1; int win = 0;
                for (k = 0; k < count; k++)
                {
                    if (q[k].z < 0.9) continue;
                    float w = 0;
                    for (j = 0; j < count; j++) if (q[j].z > 0.9 && q[j].x == q[k].x) w += q[j].y;
                    if (w > best + 0.001) { best = w; win = k; }
                }
                float L = 0, d = 0, nn = 0;
                for (k = 0; k < count; k++)
                    if (q[k].z > 0.9 && q[k].x == q[win].x) { L += s[k].a; d += z[k]; nn++; }
                o.surf = float4(s[win].rgb, L / nn);
                o.info = float4(q[win].xy, 1, 0);
                o.depth = d / nn;
                return o;
            }
            ENDHLSL
        }

        Pass // 3: ramp, dither, outlines
        {
            ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex FullVert
            #pragma fragment frag
            Texture2D<float4> _Surf, _Info; Texture2D<float> _DepthTex;
            float4 _Size;
            float _Steps, _Dither, _Outline, _Inner, _Shadow, _Saturation, _Contrast;
            struct Out { float4 col : SV_Target0; float depth : SV_Target1; };

            float3 Ramp(float3 base, float L)
            {
                float3 dark = base * float3(0.26, 0.27, 0.40) + float3(0.012, 0.014, 0.035);
                float3 light = lerp(base, float3(1.0, 0.97, 0.88), 0.62);
                return L < 0.75 ? lerp(dark, base, saturate(L / 0.75)) : lerp(base, light, saturate((L - 0.75) / 0.6));
            }
            Out frag(float4 pos : SV_POSITION)
            {
                Out o; o.col = 0; o.depth = 1000;
                int2 p = int2(pos.xy);
                float4 q = _Info.Load(int3(p, 0));
                float d = _DepthTex.Load(int3(p, 0));
                if (q.z < 0.1) return o;
                o.depth = d;
                if (q.z < 0.9) { o.col = float4(0.01, 0.012, 0.03, _Shadow); return o; }

                float4 s = _Surf.Load(int3(p, 0));
                float L = (s.a * 1.5 - 0.6) * _Contrast + 0.6;
                static const int2 off[4] = { int2(1, 0), int2(-1, 0), int2(0, 1), int2(0, -1) };
                float edge = 0, inner = 0;
                int part = (int)(q.x / PART_STRIDE);
                [unroll] for (int k = 0; k < 4; k++)
                {
                    int2 t = p + off[k];
                    bool inside = all(t >= 0) && all(t < int2(_Size.xy));
                    float4 nq = inside ? _Info.Load(int3(t, 0)) : 0;
                    if (nq.z < 0.9) { edge = 1; continue; }
                    float nd = _DepthTex.Load(int3(t, 0));
                    if (nd < d - 0.16) inner = 1;                                      // something stands in front
                    else if (k % 2 == 0 && (int)(nq.x / PART_STRIDE) != part) inner = max(inner, 0.45); // module seam
                }
                if (_Steps > 0.5)
                {
                    L = floor(L * _Steps + 0.5 + Bayer(p) * _Dither) / _Steps;
                }
                float3 c = Ramp(s.rgb, L);
                float grey = dot(c, float3(0.3, 0.59, 0.11));
                c = saturate(lerp(grey.xxx, c, _Saturation));
                float3 ink = s.rgb * float3(0.16, 0.15, 0.24) + float3(0.02, 0.02, 0.045);
                c = lerp(c, ink, saturate(max(edge * _Outline, inner * _Inner)));
                o.col = float4(GammaToLinearSpace(c), 1);
                return o;
            }
            ENDHLSL
        }

        Pass // 4: compose opaque sprite pixels with per-pixel depth
        {
            ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #define COMPOSE_OPAQUE 1
            #include "SpriteCompose.hlsl"
            ENDHLSL
        }

        Pass // 5: compose cast shadows once per pixel
        {
            ZWrite Off ZTest LEqual
            Blend 0 SrcAlpha OneMinusSrcAlpha
            ColorMask RGBA 0
            ColorMask 0 1
            Stencil { Ref 1 Comp NotEqual Pass Replace }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "SpriteCompose.hlsl"
            ENDHLSL
        }

        Pass // 6: local light on the finished canvas, brightening what is within reach in 3D
        {
            ZWrite Off ZTest Always
            Blend DstColor One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment glow
            #include "SpriteCompose.hlsl"
            Texture2D<float> _CanvasZ;
            float4 _Glow, _GlowCol; // canvas pixel x, y, depth in metres, radius in metres
            float _Density;
            float4 glow(V2F i) : SV_Target
            {
                int2 p = int2(floor(i.uv * _Rect.zw + _Rect.xy));
                float z = (_CanvasZ.Load(int3(p, 0)) - 0.5) * _DepthRange;
                float f = saturate(1 - length(float3((p + 0.5 - _Glow.xy) / _Density, z - _Glow.z)) / _Glow.w);
                f = floor(f * f * 7 + Bayer(p) + 0.5) / 7;
                return float4(_GlowCol.rgb * f, 0);
            }
            ENDHLSL
        }
    }
}
