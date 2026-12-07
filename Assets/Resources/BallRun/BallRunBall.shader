// Ball Run (132_SLOPE) ball: unlit glossy sphere. Vertical gradient between
// the original material's up/down colours, soft rolling bands in object space
// (so rolling is visible), a white highlight and a pink rim.
// Independently written; built-in render pipeline, WebGL-safe.
Shader "PocketArcade/BallRunBall"
{
    Properties
    {
        _ColorUp ("Up", Color) = (1, 0, 0.796, 1)
        _ColorDown ("Down", Color) = (0.263, 0.027, 0.388, 1)
        _RimColor ("Rim", Color) = (0.965, 0.306, 0.965, 1)
        _Bands ("Band strength", Float) = 0.12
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
            #include "UnityCG.cginc"

            fixed4 _ColorUp;
            fixed4 _ColorDown;
            fixed4 _RimColor;
            float _Bands;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 viewDir : TEXCOORD1;
                float3 local : TEXCOORD2;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.viewDir = WorldSpaceViewDir(v.vertex);
                o.local = v.vertex.xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float3 v = normalize(i.viewDir);
                float g = saturate(n.y * 0.55 + 0.5 - n.x * 0.12);
                fixed3 c = lerp(_ColorDown.rgb, _ColorUp.rgb, g);
                float band = sin(atan2(i.local.y, i.local.z) * 6.0) * 0.5 + 0.5;
                c *= 1.0 - _Bands + _Bands * 2.0 * band;
                float3 light = normalize(float3(-0.45, 0.85, -0.35));
                float3 h = normalize(light + v);
                float spec = pow(saturate(dot(n, h)), 48.0);
                float sheen = pow(saturate(dot(n, light)), 6.0) * 0.18;
                float rim = pow(1.0 - saturate(dot(n, v)), 3.0);
                c += spec * 0.85 + sheen + rim * _RimColor.rgb * 0.45;
                return fixed4(saturate(c), 1);
            }
            ENDCG
        }
    }
    FallBack Off
}
