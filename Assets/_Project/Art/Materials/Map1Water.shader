Shader "Project/Map1 Water"
{
    Properties
    {
        _DeepColor ("Agua", Color) = (0.035,0.24,0.30,1)
        _RippleColor ("Ondas", Color) = (0.16,0.48,0.49,1)
        _WaveScale ("Escala de ondas", Float) = 2.5
        _WaveSpeed ("Velocidad", Float) = 0.6
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _RippleColor;
                float _WaveScale;
                float _WaveSpeed;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half fog : TEXCOORD1;
            };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.positionWS.xz * _WaveScale;
                float time = _Time.y * _WaveSpeed;
                float wave = sin(p.x + sin(p.y * .7 + time) * .65 + time)
                    * sin(p.y * 1.3 - time * .7);
                float ripple = smoothstep(.64,.94,wave) * .32;
                half3 color = lerp(_DeepColor.rgb, _RippleColor.rgb, ripple + .08);
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }
    }
}
