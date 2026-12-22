Shader "Beatitude/Stone"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Pearl ("Pearl finish", Range(0,1)) = 0
        [HideInInspector] _LanternMap ("Explored passages", 2D) = "white" {}
        [HideInInspector] _LanternShape ("Grid scale", Vector) = (0,0,0,0)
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
            TEXTURE2D(_LanternMap);
            SAMPLER(sampler_LanternMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Pearl;
                float4 _PearlPosition;
                half4 _IslandSun;
                half4 _IslandGlow;
                float4 _IslandBeacon;
                float4 _LanternShape;
                float4x4 _LanternBoard;
            CBUFFER_END
            struct Attributes { float4 pos : POSITION; half4 color : COLOR; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 pos : SV_POSITION; half3 color : TEXCOORD0; float3 world : TEXCOORD1; float2 uv : TEXCOORD2; half3 normal : TEXCOORD3; half3 local : TEXCOORD4; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.pos = TransformObjectToHClip(input.pos.xyz);
                float3 normal = TransformObjectToWorldNormal(input.normal);
                output.world = TransformObjectToWorld(input.pos.xyz);
                output.uv = input.uv;
                output.normal = normal;
                output.local = input.normal;
                float3 sun = normalize(lerp(float3(-0.5,0.9,-0.4), _IslandSun.xyz, _IslandSun.w));
                half light = saturate(dot(normal, sun));
                half3 color = lerp(input.color.rgb, half3(1,1,1), _Pearl);
                #ifndef UNITY_COLORSPACE_GAMMA
                    color = SRGBToLinear(color);
                #endif
                output.color = color * _Tint.rgb * lerp(0.68h, 1.07h, light);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                if (_Pearl > 0.5h)
                {
                    half3 n = normalize(input.normal);
                    float3 view = GetWorldSpaceNormalizeViewDir(input.world);
                    half fresnel = pow(1.0h - saturate(dot(n, view)), 3.0h);
                    half3 sun = normalize(half3(-0.5h, 0.9h, -0.4h));
                    half highlight = pow(saturate(dot(n, normalize(sun + view))), 48.0h);
                    half vein = 1.0h - smoothstep(0.01h, 0.055h, abs(input.local.y + 0.24h * sin(input.local.x * 4.0h)));
                    half3 glass = lerp(input.color * 0.82h, half3(0.97h,0.8h,0.39h), vein * 0.65h);
                    glass += half3(0.34h,0.58h,0.61h) * fresnel + highlight * 0.95h;
                    return half4(glass, 1);
                }

                float2 edge = min(input.uv, 1.0 - input.uv);
                half bevel = 1.0h - smoothstep(0.0, 0.035, min(edge.x,edge.y));
                float3 p = input.world * 67.0;
                float3 grain = frac(p * float3(0.1031,0.1030,0.0973));
                grain += dot(grain, grain.yzx + 33.33);
                half noise = frac((grain.x + grain.y) * grain.z) - 0.5h;
                half3 stone = input.color * (1.0h + noise * 0.042h + bevel * 0.09h);
                float2 offset = input.world.xz - _PearlPosition.xz - float2(0.06,0.04);
                // Apply before lantern masking so the beam cannot reveal hidden Void cells.
                float2 delta = input.world.xz - _IslandBeacon.xy;
                half beam = saturate(1 - dot(delta,delta) * _IslandBeacon.w * .37);
                half polish = saturate(1 - dot(offset,offset) * _IslandBeacon.w);
                half response = bevel * .35h + beam * beam * _IslandBeacon.z + polish * .42h;
                stone += _IslandGlow.rgb * (_IslandGlow.w * response);
                UNITY_BRANCH
                if (_LanternShape.x > 0.0)
                {
                    float2 cell = mul(_LanternBoard, float4(input.world, 1)).xz * _LanternShape.z;
                    // Limit filtering to the edges, keeping crystals, clues and the arch crisp.
                    float2 baseCell = floor(cell + 0.5);
                    float2 local = cell - baseCell;
                    float2 uv = (baseCell + 0.5 + sign(local) * smoothstep(0.32, 0.5, abs(local)) * 0.5)
                        * _LanternShape.xy;
                    half2 field = SAMPLE_TEXTURE2D(_LanternMap, sampler_LanternMap, uv).rg;
                    half light = max(field.r, field.g);
                    float2 distanceXZ = (input.world.xz - _PearlPosition.xz) * _LanternShape.z;
                    half glow = field.r * (1.0h - smoothstep(0.0, 5.76, dot(distanceXZ, distanceXZ)));
                    half3 haze = half3(0.071h, 0.067h, 0.133h);
                    half3 moonlight = half3(0.106h, 0.219h, 0.292h);
                    #ifndef UNITY_COLORSPACE_GAMMA
                        haze = SRGBToLinear(haze);
                        moonlight = SRGBToLinear(moonlight);
                    #endif
                    stone = lerp(haze, stone, light) + moonlight * glow;
                }
                half shade = 1.0h - smoothstep(0.015, 0.15, dot(offset,offset));
                stone *= 1.0h - 0.32h * shade * (1.0h - smoothstep(0.01,0.08,abs(input.world.y)));
                return half4(stone,1);
            }
            ENDHLSL
        }
    }
}
