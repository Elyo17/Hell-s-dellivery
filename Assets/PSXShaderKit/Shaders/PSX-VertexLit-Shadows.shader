Shader "PSX/Pixel Lit Shadows"
{
    Properties
    {
        _Color("Color (RGBA)", Color) = (1, 1, 1, 1)
        _EmissionColor("Emission Color", Color) = (0, 0, 0, 0)
        _MainTex("Texture", 2D) = "white" {}
        _EmissiveTex("Emissive", 2D) = "black" {}
        _ObjectDithering("Per-Object Dithering Enable", Range(0,1)) = 1
        _CustomDepthOffset("Custom Depth Offset", Float) = 0
        _DitherScale("Dithering Pixel Scale", Range(1, 4)) = 1
        _DitherStrength("Dithering Strength", Range(0, 1)) = 1
    }
        SubShader
        {
            Tags { "RenderType" = "Opaque" }
            LOD 200

            CGPROGRAM
            // Surface shader Built-in : lumières par pixel + ombres reçues et projetées.
            // Modèle d'éclairage "PSX" : identique à Lambert, sauf quand le mot-clé global
            // PSX_ENABLE_CUSTOM_VERTEX_LIGHTING est actif (case "Use retro vertex lighting" du
            // PSXShaderManager) : le N.L et le falloff sont alors calculés par sommet.
            #pragma surface surf PSX vertex:vert finalcolor:fin addshadow fullforwardshadows exclude_path:deferred exclude_path:prepass
            #pragma target 3.0
            #pragma multi_compile_fog
            #pragma multi_compile __ PSX_ENABLE_CUSTOM_VERTEX_LIGHTING

            sampler2D _MainTex;
            sampler2D _EmissiveTex;
            fixed4 _Color;
            fixed4 _EmissionColor;
            float _ObjectDithering;
            float _CustomDepthOffset;
            float _DitherScale;
            float _DitherStrength;
            // Globals définies par PSXShaderManager.cs (comme dans le shader PSX d'origine)
            float _PSX_GridSize;
            float _PSX_VertexWobbleMode; // 0 = snap en espace vue, 1 = snap en espace clip
            float _PSX_LightingNormalFactor;
            float _PSX_LightFalloffPercent;

            struct SurfaceOutputPSX
            {
                fixed3 Albedo;
                fixed3 Normal;
                fixed3 Emission;
                half Specular;
                fixed Gloss;
                fixed Alpha;
                half VtxDiff; // N.L (+ falloff) calculé par sommet, mode retro uniquement
                half Shadow;  // ombre seule, pour les point lights en mode retro
            };

            struct Input
            {
                float2 uv_MainTex;
                float4 screenPos;
                float3 worldPos;
#ifdef PSX_ENABLE_CUSTOM_VERTEX_LIGHTING
                float vtxDiff;
#endif
                UNITY_FOG_COORDS(3)

            };

            static const float bayer4x4[16] = {
                 0.0,  8.0,  2.0, 10.0,
                12.0,  4.0, 14.0,  6.0,
                 3.0, 11.0,  1.0,  9.0,
                15.0,  7.0, 13.0,  5.0
            };

            // Vertex wobbling PSX + Depth Offset + éclairage par sommet (mode retro)
            void vert(inout appdata_full v, out Input o)
            {
                UNITY_INITIALIZE_OUTPUT(Input, o);
#ifndef UNITY_PASS_SHADOWCASTER
                if (_PSX_GridSize > 0.00001)
                {
                    float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                    float3 viewPos = mul(UNITY_MATRIX_V, float4(worldPos, 1)).xyz;

                    float3 viewSnapped = floor(viewPos * _PSX_GridSize) / _PSX_GridSize;

                    float4 clipPos = mul(UNITY_MATRIX_P, float4(viewPos, 1));
                    float2 clipSnap = floor(clipPos.xy * _PSX_GridSize) / _PSX_GridSize;

                    float3 viewClip = viewPos;
                    viewClip.x = (clipSnap.x - UNITY_MATRIX_P[0][2] * viewPos.z - UNITY_MATRIX_P[0][3]) / UNITY_MATRIX_P[0][0];
                    viewClip.y = (clipSnap.y - UNITY_MATRIX_P[1][2] * viewPos.z - UNITY_MATRIX_P[1][3]) / UNITY_MATRIX_P[1][1];

                    float3 newView = lerp(viewSnapped, viewClip, _PSX_VertexWobbleMode);

                    // Custom Depth Offset : même principe que le shader PSX original
                    newView.z += _CustomDepthOffset;

                    float3 worldDelta = mul(newView - viewPos, (float3x3)UNITY_MATRIX_V);
                    v.vertex = mul(unity_WorldToObject, float4(worldPos + worldDelta, 1));
                }
                else if (_CustomDepthOffset != 0)
                {
                    float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;

                    // Décalage le long de l'axe Z de la vue, converti en espace monde
                    float3 worldDelta = mul(float3(0, 0, _CustomDepthOffset), (float3x3)UNITY_MATRIX_V);
                    v.vertex = mul(unity_WorldToObject, float4(worldPos + worldDelta, 1));
                }
#endif

#if defined(PSX_ENABLE_CUSTOM_VERTEX_LIGHTING) && !defined(UNITY_PASS_SHADOWCASTER)
                // Éclairage rétro par sommet pour la lumière de cette passe
                // (lumière principale en ForwardBase, une lumière par passe en ForwardAdd)
                {
                    float3 lightWorldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                    float3 lightNormal = UnityObjectToWorldNormal(v.normal);
                    float3 toLight = _WorldSpaceLightPos0.xyz - lightWorldPos * _WorldSpaceLightPos0.w;
                    toLight *= rsqrt(max(dot(toLight, toLight), 0.000001));
                    float diff = max(0, dot(lightNormal, toLight));

                    float falloff = 1;
#if defined(UNITY_PASS_FORWARDADD) && defined(POINT)
                    // Même falloff linéaire que ShadePSXVertexLightsFull (distance normalisée par la portée)
                    float3 lc = mul(unity_WorldToLight, float4(lightWorldPos, 1)).xyz;
                    falloff = saturate((1.0 - length(lc)) / max(1.0 - _PSX_LightFalloffPercent, 0.0001));
#endif
                    o.vtxDiff = lerp(1, diff, _PSX_LightingNormalFactor) * 0.25 * falloff;
                }
#endif

                float4 clipPos = UnityObjectToClipPos(v.vertex);
                UNITY_TRANSFER_FOG(o, clipPos);
            }

            void surf(Input IN, inout SurfaceOutputPSX o)
            {
                fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
                o.Albedo = c.rgb;
                o.Alpha = c.a;
                o.Emission = tex2D(_EmissiveTex, IN.uv_MainTex).rgb * _EmissionColor.rgb;

                o.VtxDiff = 0;
                o.Shadow = 1;
#ifdef PSX_ENABLE_CUSTOM_VERTEX_LIGHTING
                o.VtxDiff = IN.vtxDiff;
    #if defined(UNITY_PASS_FORWARDADD) && defined(POINT)
                // Pour les point lights, l'atténuation d'Unity mélange distance et ombre :
                // on récupère l'ombre seule pour garder le falloff PSX par sommet.
                o.Shadow = UnityComputeForwardShadows(float2(0, 0), IN.worldPos, IN.screenPos);
    #endif
#endif
            }

            // Modèle d'éclairage : Lambert classique, ou N.L par sommet en mode retro.
            half4 LightingPSX(SurfaceOutputPSX s, half3 lightDir, half atten)
            {
                half4 c;
#ifdef PSX_ENABLE_CUSTOM_VERTEX_LIGHTING
                half a = atten;
    #if defined(UNITY_PASS_FORWARDADD) && defined(POINT)
                a = s.Shadow; // le falloff PSX est déjà dans VtxDiff
    #endif
                c.rgb = s.Albedo * _LightColor0.rgb * s.VtxDiff * a;
#else
                half d = max(0, dot(s.Normal, lightDir));
                c.rgb = s.Albedo * _LightColor0.rgb * d * atten;
#endif
                c.a = s.Alpha;
                return c;
            }

            // Dithering PSX : matrice de Bayer 4x4 + quantification 5 bits par canal
            // Appliqué à toutes les passes (base et lumières supplémentaires).
            void fin(Input IN, SurfaceOutputPSX o, inout fixed4 color)
            {
#ifdef UNITY_PASS_FORWARDADD
                UNITY_APPLY_FOG_COLOR(IN.fogCoord, color, fixed4(0, 0, 0, 0));
#else
                UNITY_APPLY_FOG(IN.fogCoord, color);
#endif
                if (_ObjectDithering > 0.0)
                {
                    float2 sp = IN.screenPos.xy / IN.screenPos.w * _ScreenParams.xy;

                    // Une case de la matrice ne peut pas être plus petite qu'un pixel d'écran :
                    // en dessous de 1 le motif ne devient pas plus fin, il crénelle.
                    sp /= max(_DitherScale, 1.0);

                    int x = (int)fmod(floor(sp.x), 4.0);
                    int y = (int)fmod(floor(sp.y), 4.0);

                    // _DitherStrength réduit l'amplitude du motif pour le rendre moins visible
                    float d = (bayer4x4[y * 4 + x] / 16.0 - 0.5) / 31.0 * _DitherStrength;
                    float3 q = floor(saturate(color.rgb + d) * 31.0 + 0.5) / 31.0;

                    color.rgb = lerp(color.rgb, q, _ObjectDithering);
                }
            }
            ENDCG
        }
            Fallback "Diffuse"
}