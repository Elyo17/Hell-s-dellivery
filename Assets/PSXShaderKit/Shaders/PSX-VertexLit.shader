Shader "PSX/Vertex Lit"
{
    Properties
    {
        _Color("Color (RGBA)", Color) = (1, 1, 1, 1)
        _EmissionColor("Emission Color (RGBA)", Color) = (0,0,0,0)
        _CubemapColor("Cubemap Color (RGBA)", Color) = (0,0,0,0)
        _MainTex("Texture", 2D) = "white" {}
        _EmissiveTex("Emissive", 2D) = "black" {}
        _Cubemap("Cubemap", Cube) = "" {}
        _ReflectionMap("Reflection Map", 2D) = "white" {}
        _ObjectDithering("Per-Object Dithering Enable", Range(0,1)) = 1
        _FlatShading("Flat Shading", Range(0,1)) = 0
        _CustomDepthOffset("Custom Depth Offset", Float) = 0
    }
        SubShader
        {
            Tags {"RenderType" = "Opaque" }
            ZWrite On
            LOD 100

            // ------------------------------------------------------------------
            // NOUVEAU : passes Forward avec ombres (Built-in, rendu Forward).
            // ForwardBase = ambiant + lumiere directionnelle principale + emission + cubemap
            // ForwardAdd  = une passe par lumiere supplementaire (point, spot...)
            // ------------------------------------------------------------------
            Pass
            {
                Tags { "LightMode" = "ForwardBase" }
                CGPROGRAM
                #pragma vertex vert
                #pragma geometry geom
                #pragma fragment frag
                #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
                #pragma multi_compile_fog
                #pragma multi_compile __ PSX_ENABLE_CUSTOM_VERTEX_LIGHTING
                #pragma multi_compile_geometry __ PSX_FLAT_SHADING_MODE_CENTER
                #pragma multi_compile PSX_TRIANGLE_SORT_OFF PSX_TRIANGLE_SORT_CENTER_Z PSX_TRIANGLE_SORT_CLOSEST_Z PSX_TRIANGLE_SORT_CENTER_VIEWDIST PSX_TRIANGLE_SORT_CLOSEST_VIEWDIST PSX_TRIANGLE_SORT_CUSTOM

                #include "UnityCG.cginc"
                #include "Lighting.cginc"
                #include "AutoLight.cginc"
                #include "PSX-Utils.cginc"

                samplerCUBE _Cubemap;
                sampler2D _ReflectionMap;
                float4 _CubemapColor;

                #define PSX_VERTEX_LIT
                #define PSX_FORWARD_LIGHTING
                #define PSX_CUBEMAP _Cubemap
                #define PSX_CUBEMAP_COLOR _CubemapColor

                #include "PSX-ShaderSrc.cginc"
            ENDCG
            }

            Pass
            {
                Tags { "LightMode" = "ForwardAdd" }
                Blend One One
                ZWrite Off
                ZTest LEqual
                CGPROGRAM
                #pragma vertex vert
                #pragma geometry geom
                #pragma fragment frag
                #pragma multi_compile_fwdadd_fullshadows
                #pragma skip_variants POINT_COOKIE DIRECTIONAL_COOKIE
                #pragma multi_compile_fog
                #pragma multi_compile __ PSX_ENABLE_CUSTOM_VERTEX_LIGHTING
                #pragma multi_compile_geometry __ PSX_FLAT_SHADING_MODE_CENTER
                #pragma multi_compile PSX_TRIANGLE_SORT_OFF PSX_TRIANGLE_SORT_CENTER_Z PSX_TRIANGLE_SORT_CLOSEST_Z PSX_TRIANGLE_SORT_CENTER_VIEWDIST PSX_TRIANGLE_SORT_CLOSEST_VIEWDIST PSX_TRIANGLE_SORT_CUSTOM

                #include "UnityCG.cginc"
                #include "Lighting.cginc"
                #include "AutoLight.cginc"
                #include "PSX-Utils.cginc"

                #define PSX_VERTEX_LIT
                #define PSX_FORWARD_LIGHTING
                #define PSX_FORWARD_ADD

                #include "PSX-ShaderSrc.cginc"
            ENDCG
            }

                // Permet a la voiture (et aux objets PSX) de projeter des ombres
                Pass
                {
                    Name "ShadowCaster"
                    Tags { "LightMode" = "ShadowCaster" }
                    ZWrite On
                    ZTest LEqual
                    CGPROGRAM
                    #pragma vertex vertShadow
                    #pragma fragment fragShadow
                    #pragma multi_compile_shadowcaster

                    #include "UnityCG.cginc"

                    struct v2fShadow
                    {
                        V2F_SHADOW_CASTER;
                    };

                    v2fShadow vertShadow(appdata_base v)
                    {
                        v2fShadow o;
                        TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                        return o;
                    }

                    float4 fragShadow(v2fShadow i) : SV_Target
                    {
                        SHADOW_CASTER_FRAGMENT(i)
                    }
                ENDCG
                }

                // ------------------------------------------------------------------
                // ORIGINAL (inchange) : utilise en Vertex Lit rendering path / lightmaps
                // ------------------------------------------------------------------
                //Vertex lighting requires two passes to be defined. One used with lightmaps and one without.
                Pass
                {
                    Tags { "LightMode" = "VertexLM" }
                    CGPROGRAM
                    #pragma vertex vert
                    #pragma geometry geom
                    #pragma fragment frag
                    #pragma multi_compile_fog
                    #pragma multi_compile_geometry __ PSX_ENABLE_CUSTOM_VERTEX_LIGHTING
                    #pragma multi_compile_geometry __ PSX_FLAT_SHADING_MODE_CENTER
                    #pragma multi_compile PSX_TRIANGLE_SORT_OFF PSX_TRIANGLE_SORT_CENTER_Z PSX_TRIANGLE_SORT_CLOSEST_Z PSX_TRIANGLE_SORT_CENTER_VIEWDIST PSX_TRIANGLE_SORT_CLOSEST_VIEWDIST PSX_TRIANGLE_SORT_CUSTOM

                    #include "UnityCG.cginc"
                    #include "PSX-Utils.cginc"

                    samplerCUBE _Cubemap;
                    sampler2D _ReflectionMap;
                    float4 _CubemapColor;

                    #define PSX_VERTEX_LIT
                    #define PSX_CUBEMAP _Cubemap
                    #define PSX_CUBEMAP_COLOR _CubemapColor

                    #include "PSX-ShaderSrc.cginc"

                ENDCG
                }

                Pass
                {
                    Tags { "LightMode" = "Vertex" }
                    CGPROGRAM
                    #pragma vertex vert
                    #pragma geometry geom
                    #pragma fragment frag
                    #pragma multi_compile_fog
                    #pragma multi_compile_geometry __ PSX_ENABLE_CUSTOM_VERTEX_LIGHTING
                    #pragma multi_compile_geometry __ PSX_FLAT_SHADING_MODE_CENTER
                    #pragma multi_compile PSX_TRIANGLE_SORT_OFF PSX_TRIANGLE_SORT_CENTER_Z PSX_TRIANGLE_SORT_CLOSEST_Z PSX_TRIANGLE_SORT_CENTER_VIEWDIST PSX_TRIANGLE_SORT_CLOSEST_VIEWDIST PSX_TRIANGLE_SORT_CUSTOM

                    #include "UnityCG.cginc"
                    #include "PSX-Utils.cginc"

                    samplerCUBE _Cubemap;
                    sampler2D _ReflectionMap;
                    float4 _CubemapColor;

                    #define PSX_VERTEX_LIT
                    #define PSX_CUBEMAP _Cubemap
                    #define PSX_CUBEMAP_COLOR _CubemapColor

                    #include "PSX-ShaderSrc.cginc"
                ENDCG
                }
        }
            Fallback "PSX/Lite/Vertex Lit"
}