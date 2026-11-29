Shader "TrollArena/ItemPlacementGhost"
{
    Properties
    {
        _BaseMap("Item Texture", 2D) = "white" {}
        _BaseColor("Item Color", Color) = (1, 1, 1, 1)
        _GhostTint("Ghost Tint", Color) = (0.12, 0.65, 1, 0.42)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+10" }
        Pass
        {
            Name "PlacementGhost"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2; };
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _GhostTint;
                float4 _BaseMap_ST;
            CBUFFER_END
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half4 sampleColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                clip(sampleColor.a - 0.02);
                float3 normal = normalize(input.normalWS);
                float3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                float rim = pow(saturate(1.0 - abs(dot(normal, view))), 2.5);
                float light = 0.45 + 0.55 * saturate(dot(normal, normalize(float3(-0.4, 0.8, -0.5))));
                half3 color = lerp(sampleColor.rgb * _BaseColor.rgb, _GhostTint.rgb, 0.65) * light;
                color = lerp(color, _GhostTint.rgb, rim * 0.65);
                half alpha = saturate((_GhostTint.a + rim * 0.15) * sampleColor.a);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
