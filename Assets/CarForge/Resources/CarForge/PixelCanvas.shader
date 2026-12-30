// Shows the low-resolution canvas on screen. Whole-number scales give exact square pixels; in between, only the
// seams between canvas pixels are blended, so every density can be shown at the same framing without uneven pixels.
Shader "Hidden/CarForge/PixelCanvas"
{
    Properties { _MainTex ("Canvas", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off ZWrite Off ZTest Always Blend Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_TexelSize;
            struct V2F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V2F vert(appdata_img v) { V2F o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
            float4 frag(V2F i) : SV_Target
            {
                float2 p = i.uv * _MainTex_TexelSize.zw, seam = floor(p + 0.5);
                p = seam + clamp((p - seam) / max(fwidth(p), 1e-5), -0.5, 0.5);
                return float4(tex2Dlod(_MainTex, float4(p * _MainTex_TexelSize.xy, 0, 0)).rgb, 1);
            }
            ENDHLSL
        }
    }
}
