Shader "Beatitude/Stone"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Pearl ("Pearl finish", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Pearl;
            CBUFFER_END
            struct Attributes { float4 pos : POSITION; half4 color : COLOR; float3 normal : NORMAL; };
            struct Varyings { float4 pos : SV_POSITION; half3 color : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.pos = TransformObjectToHClip(input.pos.xyz);
                float3 normal = TransformObjectToWorldNormal(input.normal);
                float3 sun = normalize(float3(-0.5,0.9,-0.4));
                half light = saturate(dot(normal, sun));
                half3 color = lerp(input.color.rgb, half3(1,1,1), _Pearl);
                #ifndef UNITY_COLORSPACE_GAMMA
                    color = SRGBToLinear(color);
                #endif
                output.color = color * _Tint.rgb * lerp(0.68h, 1.07h, light);
                float3 view = GetWorldSpaceNormalizeViewDir(TransformObjectToWorld(input.pos.xyz));
                half sheen = pow(saturate(dot(normal, normalize(sun + view))), 16);
                output.color += _Pearl * sheen * half3(0.7,0.8,0.85);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target { return half4(input.color,1); }
            ENDHLSL
        }
    }
}
