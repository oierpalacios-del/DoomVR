
Shader "ShieldEffect/HexShield"
{
    Properties
    {
        [Header(Appearance)]
        [HDR] _BaseColor("Hex Line Color", Color) = (0, 1, 0.15, 1)
        _GlowIntensity("Glow Intensity", Range(0, 10)) = 3
        _FresnelPower("Fresnel Power", Range(0.1, 10)) = 3

        [Header(Hex Grid)]
        _HexScale("Hex Scale", Float) = 12
        _LineWidth("Line Width", Range(0.01, 0.2)) = 0.035
        _ScrollSpeed("Scroll Speed", Float) = 0.15

        [Header(Transparency)]
        _LineOpacity("Line Opacity", Range(0, 1)) = 0.9
        _CellOpacity("Cell Opacity", Range(0, 0.2)) = 0

    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        LOD 100

        Pass
        {
            Name "HexShield"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;

                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float2 uv : TEXCOORD0;

                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)

                float4 _BaseColor;

                float _GlowIntensity;
                float _FresnelPower;

                float _HexScale;
                float _LineWidth;
                float _ScrollSpeed;

                float _LineOpacity;
                float _CellOpacity;

            CBUFFER_END

            // --------------------------------
            // HEXAGON DISTANCE
            // --------------------------------

            float hexDist(float2 p)
            {
                p = abs(p);

                return max(
                    dot(p, normalize(float2(1.0, 1.73205))),
                    p.x
                );
            }

            // --------------------------------
            // HEXAGON GRID
            // --------------------------------

            float hexGrid(float2 p)
            {
                float2 r = float2(1.0, 1.73205);
                float2 h = r * 0.5;

                float2 a = p - r * floor(p / r) - h;

                float2 q = p - h;
                float2 b = q - r * floor(q / r) - h;

                float2 nearestCell =
                    dot(a, a) < dot(b, b) ? a : b;

                return hexDist(nearestCell);
            }

            // --------------------------------
            // VERTEX
            // --------------------------------

            Varyings vert(Attributes input)
            {
                Varyings output;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs pos =
                    GetVertexPositionInputs(input.positionOS.xyz);

                VertexNormalInputs norm =
                    GetVertexNormalInputs(input.normalOS);

                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.normalWS = norm.normalWS;
                output.uv = input.uv;

                return output;
            }

            // --------------------------------
            // FRAGMENT
            // --------------------------------

            float4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // VIEW DIRECTION

                float3 viewDir = normalize(
                    GetWorldSpaceViewDir(input.positionWS)
                );

                float3 normal = normalize(input.normalWS);

                // DOUBLE SIDED FRESNEL

                float fresnelDot = abs(dot(normal, viewDir));

                float fresnel = pow(
                    1.0 - saturate(fresnelDot),
                    _FresnelPower
                );

                // ANIMATED UV

                float2 uv = input.uv * _HexScale;

                uv.y += _Time.y * _ScrollSpeed;

                // HEXAGON DISTANCE

                float distanceToEdge = hexGrid(uv);

                // DISTANCE TO HEXAGON BORDER
                // The hexagon boundary is at 0.5.

                float edgeDistance = abs(distanceToEdge - 0.5);

                // ANTI ALIASING

                float aa = max(fwidth(edgeDistance), 0.001);

                // HEXAGON OUTLINES

                float lineMask = 1.0 - smoothstep(
                    _LineWidth - aa,
                    _LineWidth + aa,
                    edgeDistance
                );

                // FRESNEL AFFECTS ONLY THE LINES

                float lineGlow = lineMask * (
                    0.35 + fresnel * 0.65
                );

                // CELL INTERIOR

                float cellFill = _CellOpacity;

                // FINAL ALPHA

                float alpha = saturate(
                    lineGlow * _LineOpacity +
                    cellFill
                ) * _BaseColor.a;

                // FINAL COLOR

                float3 color = _BaseColor.rgb *
                    _GlowIntensity *
                    (lineGlow + cellFill);

                return float4(color, alpha);
            }

            ENDHLSL
        }
    }

    FallBack Off
}
