Shader "Custom/VertexWobbleLit"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        _Smoothness("Smoothness", Range(0, 1)) = 0.1
        _Resolution("Resolution (x,y)", Vector) = (450, 300, 0, 0)
        _RefDistance("Reference Distance", Float) = 3
        _MaxResolution("Max Resolution", Float) = 600
    }

        SubShader
        {
            Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

            Pass
            {
                Name "ForwardLit"
                Tags { "LightMode" = "UniversalForward" }

                HLSLPROGRAM
                #pragma vertex vert
                #pragma fragment frag

                #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
                #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
                #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
                #pragma multi_compile _ _FORWARD_PLUS
                #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
                #pragma multi_compile_fragment _ _SHADOWS_SOFT

                #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
                #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

                struct Attributes
                {
                    float4 positionOS : POSITION;
                    float3 normalOS   : NORMAL;
                    float2 uv         : TEXCOORD0;
                };

                struct Varyings
                {
                    float4 positionHCS : SV_POSITION;
                    float2 uv          : TEXCOORD0;
                    float3 positionWS  : TEXCOORD1;
                    float3 normalWS    : TEXCOORD2;
                };

                TEXTURE2D(_BaseMap);
                SAMPLER(sampler_BaseMap);

                CBUFFER_START(UnityPerMaterial)
                    half4 _BaseColor;
                    float4 _BaseMap_ST;
                    float4 _Resolution;
                    half _Smoothness;
                    float _RefDistance;
                    float _MaxResolution;
                CBUFFER_END

                Varyings vert(Attributes IN)
                {
                    Varyings OUT;

                    VertexPositionInputs posnInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                    VertexNormalInputs normalInputs = GetVertexNormalInputs(IN.normalOS);
                    float4 positionCS = posnInputs.positionCS;

                    // Snap des vertices dans l'espace écran
                    // Distance caméra <-> pivot de l'objet (même grille pour tout l'objet)
                    float3 objectPosWS = float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23);
                    float dist = distance(_WorldSpaceCameraPos, objectPosWS);

                    // Plus on est loin, plus la grille est fine
                    float scale = max(1.0, dist / _RefDistance);
                    float2 viewportResolution = min(_Resolution.xy * scale, _MaxResolution);
                    float2 posnNDC = positionCS.xy / positionCS.w;
                    float2 screenPos = (posnNDC + 1) * 0.5;
                    screenPos.x = floor(screenPos.x * viewportResolution.x) / viewportResolution.x;
                    screenPos.y = floor(screenPos.y * viewportResolution.y) / viewportResolution.y;
                    screenPos = (screenPos * 2) - 1;
                    positionCS.xy = screenPos.xy * positionCS.w;

                    OUT.positionHCS = positionCS;
                    OUT.positionWS = posnInputs.positionWS;
                    OUT.normalWS = normalInputs.normalWS;
                    OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                    return OUT;
                }

                half4 frag(Varyings IN) : SV_Target
                {
                    half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;

                    InputData inputData = (InputData)0;
                    inputData.positionWS = IN.positionWS;
                    inputData.normalWS = normalize(IN.normalWS);
                    inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                    inputData.shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                    inputData.bakedGI = SampleSH(inputData.normalWS);
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionHCS);
                    inputData.shadowMask = half4(1, 1, 1, 1);

                    SurfaceData surfaceData = (SurfaceData)0;
                    surfaceData.albedo = tex.rgb;
                    surfaceData.alpha = tex.a;
                    surfaceData.metallic = 0;
                    surfaceData.smoothness = _Smoothness;
                    surfaceData.occlusion = 1;
                    surfaceData.normalTS = half3(0, 0, 1);

                    return UniversalFragmentPBR(inputData, surfaceData);
                }
                ENDHLSL
            }

            UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        }
}