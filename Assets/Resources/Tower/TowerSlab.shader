// Tower (139_TOWER) slab shader: unlit, per-vertex colour (faces are shaded
// in the mesh colours) with a world-height fog that fades the lower tower
// into the sky's bottom colour, like the original StackMat fog settings.
// Independently written; built-in render pipeline, WebGL-safe.
Shader "PocketArcade/TowerSlab"
{
    Properties
    {
        _FogColor ("Fog Colour", Color) = (0.8, 0.63, 0.74, 1)
        _FogTop ("Fog Top Y", Float) = -10
        _FogBottom ("Fog Bottom Y", Float) = -22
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

            fixed4 _FogColor;
            float _FogTop;
            float _FogBottom;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float y = mul(unity_ObjectToWorld, v.vertex).y;
                float t = saturate((y - _FogBottom) / max(0.001, _FogTop - _FogBottom));
                o.color = lerp(_FogColor, v.color, t);
                o.color.a = 1;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return i.color;
            }
            ENDCG
        }
    }
    Fallback Off
}
