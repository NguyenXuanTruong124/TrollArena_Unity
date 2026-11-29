Shader "TrollArena/ItemPlacementShadow"
{
    Properties
    {
        _BaseColor("Shadow Color", Color) = (0.035, 0.18, 0.28, 0.85)
        _Banana("Banana Footprint", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+10" }
        Pass
        {
            Name "PlacementShadow"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Banana;
            CBUFFER_END
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float radius = length(p);
                float halo = (1.0 - smoothstep(0.65, 1.0, radius)) * 0.18;
                float ring = smoothstep(0.80, 0.83, radius) * (1.0 - smoothstep(0.87, 0.90, radius));
                float spokes = min(abs(p.x), min(abs(dot(p, float2(0.5, 0.8660254))),
                    abs(dot(p, float2(0.5, -0.8660254)))));
                float snowflake = (1.0 - smoothstep(0.035, 0.065, spokes)) * (1.0 - smoothstep(0.55, 0.65, radius));
                float outer = 1.0 - smoothstep(0.58, 0.64, length(p - float2(-0.12, 0.0)));
                float inner = smoothstep(0.57, 0.63, length(p - float2(0.15, 0.19)));
                float footprint = lerp(snowflake, outer * inner, saturate(_Banana));
                float alpha = max(halo, max(ring * 0.7, footprint)) * _BaseColor.a;
                return half4(_BaseColor.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
