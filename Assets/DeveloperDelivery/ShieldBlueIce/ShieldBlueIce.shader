Shader "TrollArena/Preview/ShieldEggShellBlue"
{
    Properties
    {
        _BodyColor("Transparent Blue", Color) = (0.04, 0.4, 1, 0.045)
        [HDR] _RimColor("Bright Rim", Color) = (0.05, 1.2, 3.5, 1)
        _RimPower("Rim Softness", Range(1, 8)) = 3.2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Name "Blue Egg Shell"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 localPosition : TEXCOORD2; };
            CBUFFER_START(UnityPerMaterial)
                half4 _BodyColor;
                half4 _RimColor;
                float _RimPower;
            CBUFFER_END
            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.localPosition = input.positionOS.xyz;
                return o;
            }
            float3 IceHash(float3 p)
            {
                return frac(sin(float3(dot(p,float3(127.1,311.7,74.7)),dot(p,float3(269.5,183.3,246.1)),dot(p,float3(113.5,271.9,124.6)))) * 43758.5453);
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                float3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                float edge = saturate(1.0 - abs(dot(normal, view)));
                float rim = pow(edge, _RimPower);
                float thinEdge = pow(edge, 11.0);
                float energy = pow(saturate(0.5 + 0.5 * sin(input.positionWS.y * 9.0 - _Time.y * 1.5)), 24.0) * rim;
                float3 p = input.localPosition * 5.0;
                float3 cell = floor(p), f = frac(p);
                float nearest = 100.0, second = 100.0;
                [unroll] for(int z=-1; z<=1; z++)
                [unroll] for(int y=-1; y<=1; y++)
                [unroll] for(int x=-1; x<=1; x++)
                {
                    float3 offset = float3(x,y,z);
                    float3 delta = offset + IceHash(cell + offset) - f;
                    float d = dot(delta,delta);
                    if(d < nearest) { second=nearest; nearest=d; } else second=min(second,d);
                }
                float vein = 1.0 - smoothstep(0.012,0.055,second-nearest);
                float frost = vein * (0.18 + 0.55 * edge);
                float speck = pow(saturate(sin(p.x*43.0+p.y*29.0)*sin(p.z*37.0-p.y*31.0)),34.0);
                half3 color = _BodyColor.rgb + _RimColor.rgb * (rim * 1.3 + thinEdge * 0.45 + energy * 0.08)
                    + half3(0.3,1.25,2.2) * frost + half3(0.6,1.4,2.0) * speck * 0.4;
                half alpha = saturate(_BodyColor.a + rim * 0.47 + thinEdge * 0.18 + frost * 0.48 + speck * 0.12);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
