Shader "WeatherSystem/URPWindFoliage"
{
    Properties
    {
        [MainColor] _BaseColor ("Base Color (Root)", Color) = (0.18, 0.46, 0.14, 1)
        _TipColor ("Tip / Highlight Color", Color) = (0.36, 0.68, 0.22, 1)
        _GradientPower ("Color Gradient Power", Range(0.2, 3.0)) = 1.0
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        _Smoothness ("Smoothness", Range(0.0, 1.0)) = 0.15

        [Header(Wind Sway Settings)]
        _SwayStartHeight ("Sway Start Height (OS Y)", Float) = 0.0
        _SwayFullHeight ("Sway Full Height Span (OS Y)", Float) = 1.0
        _BendAmplitude ("Primary Wind Bend (m)", Range(0.0, 4.0)) = 0.55
        _FlutterAmplitude ("Leaf / Blade Flutter (m)", Range(0.0, 1.0)) = 0.08
        _PhaseSpatialScale ("Spatial Wave Scale", Range(0.02, 1.0)) = 0.18

        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull Mode", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _TipColor;
            half _GradientPower;
            float4 _BaseMap_ST;
            half _Smoothness;
            float _SwayStartHeight;
            float _SwayFullHeight;
            float _BendAmplitude;
            float _FlutterAmplitude;
            float _PhaseSpatialScale;
            float _Cull;
        CBUFFER_END

        // Global wind uniforms driven by WindController
        // _GlobalWindDir: xyz = normalized world wind direction, w = active flag (1 = active)
        // _GlobalWindParams: x = strength, y = wave speed, z = turbulence, w = gust frequency
        float4 _GlobalWindDir;
        float4 _GlobalWindParams;

        float3 ApplyWindDisplacementWS(float3 positionOS, float3 positionWS, out float heightFactor)
        {
            float span = max(_SwayFullHeight, 0.01);
            heightFactor = saturate((positionOS.y - _SwayStartHeight) / span);
            float bendMask = heightFactor * heightFactor;

            float activeFlag = _GlobalWindDir.w;
            float strength = (activeFlag > 0.001) ? _GlobalWindParams.x : 0.0;
            if (strength <= 0.0001 || bendMask <= 0.0001)
            {
                return positionWS;
            }

            float2 windDirXZ = _GlobalWindDir.xz;
            float dirLen = length(windDirXZ);
            windDirXZ = (dirLen > 0.001) ? (windDirXZ / dirLen) : float2(1.0, 0.0);
            float2 perpDirXZ = float2(-windDirXZ.y, windDirXZ.x);

            float windSpeed = max(_GlobalWindParams.y, 0.1);
            float turbulence = _GlobalWindParams.z;
            float waveFreq = max(_GlobalWindParams.w, 0.05);

            // Anchor phase per-blade/branch in world XZ so wind gusts travel visibly in +windDirXZ
            float alongWind = dot(positionWS.xz, windDirXZ);
            float acrossWind = dot(positionWS.xz, perpDirXZ);

            float wavePhase = _Time.y * windSpeed - alongWind * (waveFreq + _PhaseSpatialScale);
            float secondaryPhase = _Time.y * (windSpeed * 1.67) - alongWind * 0.35 + acrossWind * 0.45;

            // Always positive lean in +windDirXZ with dynamic gusts pulsing forward
            float gustWave = 0.58 + 0.42 * sin(wavePhase) + 0.18 * sin(secondaryPhase);
            float mainPush = _BendAmplitude * strength * bendMask * gustWave;

            // Subtle high-frequency rustle/flutter for foliage crowns & blade tips
            float flutterSeed = dot(positionWS, float3(1.73, 2.41, 1.97));
            float flutter = sin(_Time.y * (windSpeed * 2.6) + flutterSeed) * _FlutterAmplitude * strength * (0.4 + turbulence) * heightFactor;
            float forwardFlutter = cos(_Time.y * (windSpeed * 2.1) + flutterSeed * 1.3) * (_FlutterAmplitude * 0.5) * strength * heightFactor;

            float2 totalHorizontal = windDirXZ * (mainPush + forwardFlutter) + perpDirXZ * flutter;
            positionWS.xz += totalHorizontal;

            // Slight natural arc drop so bent blades/crowns keep realistic length
            float pushMag = length(totalHorizontal);
            positionWS.y -= pushMag * 0.16 * heightFactor;

            return positionWS;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                half   heightMask : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float hFactor;
                posWS = ApplyWindDisplacementWS(input.positionOS.xyz, posWS, hFactor);

                float3 normWS = TransformObjectToWorldNormal(input.normalOS);
                // Tilt normal slightly toward up for softer, lush foliage shading
                normWS = normalize(lerp(normWS, float3(0.0, 1.0, 0.0), 0.35 * hFactor));

                output.positionWS = posWS;
                output.positionCS = TransformWorldToHClip(posWS);
                output.normalWS = normWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.heightMask = (half)hFactor;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input, half facing : VFACE) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half4 texColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half grad = pow(saturate(input.heightMask), _GradientPower);
                half3 albedo = lerp(_BaseColor.rgb, _TipColor.rgb, grad) * texColor.rgb;

                float3 normalWS = normalize(input.normalWS) * (facing >= 0 ? 1.0 : -1.0);
                // Keep double-sided grass/leaves bright on backfaces too (translucency feel)
                float3 shadingNormal = normalize(lerp(normalWS, float3(0.0, 1.0, 0.0), 0.45));

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half ndotl = saturate(dot(shadingNormal, mainLight.direction) * 0.65 + 0.35);
                half3 directLight = mainLight.color * (ndotl * lerp(0.45h, 1.0h, mainLight.shadowAttenuation));
                half3 ambient = SampleSH(shadingNormal);

                half3 color = albedo * (directLight + ambient);
                color = MixFog(color, input.fogFactor);

                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float hFactor;
                posWS = ApplyWindDisplacementWS(input.positionOS.xyz, posWS, hFactor);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - posWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif

                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, normalWS, lightDirectionWS));
                #if UNITY_REVERSED_Z
                    posCS.z = min(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    posCS.z = max(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                output.positionCS = posCS;
                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings DepthOnlyVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float hFactor;
                posWS = ApplyWindDisplacementWS(input.positionOS.xyz, posWS, hFactor);
                output.positionCS = TransformWorldToHClip(posWS);
                return output;
            }

            half4 DepthOnlyFragment(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
