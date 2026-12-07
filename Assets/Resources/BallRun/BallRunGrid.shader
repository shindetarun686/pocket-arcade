// Ball Run (132_SLOPE) neon grid surface: unlit face colour with tile border
// lines from the mesh UVs (one UV unit = one tile), faded to black with view
// distance (the original darkens the far track with black fog planes).
// Independently written; built-in render pipeline, WebGL-safe.
Shader "PocketArcade/BallRunGrid"
{
    Properties
    {
        _FaceColor ("Face", Color) = (0.043, 0.059, 0.224, 1)
        _LineColor ("Line", Color) = (0.345, 0.392, 0.992, 1)
        _LineWidth ("Line width (tile fraction)", Float) = 0.045
        _FogColor ("Fog", Color) = (0, 0, 0, 1)
        _FogStart ("Fog start", Float) = 70
        _FogEnd ("Fog end", Float) = 118
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            ZWrite On
            ZTest LEqual
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            fixed4 _FaceColor;
            fixed4 _LineColor;
            fixed4 _FogColor;
            float _LineWidth;
            float _FogStart;
            float _FogEnd;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 view : TEXCOORD1;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.view = UnityObjectToViewPos(v.vertex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 f = frac(i.uv);
                float2 edge = min(f, 1.0 - f);
                float2 w = max(fwidth(i.uv), 0.0001);
                float2 l = 1.0 - smoothstep(_LineWidth - w, _LineWidth + w, edge);
                float lineMask = max(l.x, l.y);
                fixed4 c = lerp(_FaceColor, _LineColor, lineMask);
                float fog = saturate((length(i.view) - _FogStart) / max(1.0, _FogEnd - _FogStart));
                c.rgb = lerp(c.rgb, _FogColor.rgb, fog);
                c.a = 1;
                return c;
            }
            ENDCG
        }
    }
    FallBack Off
}
