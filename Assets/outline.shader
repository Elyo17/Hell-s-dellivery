Shader "Custom/outline"
{
    Properties
    {
        _OutlineScale("Outline Scale", Range(0, 0.1)) = 0.02
        _OutlineColor("Outline Color", Color) = (0, 0, 0, 1)
    }

        SubShader
    {
        Tags { "RenderType" = "Opaque" }

        Pass
        {
            Cull Front
            ZWrite On
            ZTest LEqual

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _OutlineScale;
            fixed4 _OutlineColor;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
            };

            v2f vert(appdata v)
            {
                v2f o;

                float3 normal = normalize(v.normal);
                v.vertex.xyz += normal * _OutlineScale;

                o.vertex = UnityObjectToClipPos(v.vertex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return _OutlineColor;
            }
            ENDCG
        }
    }
}
