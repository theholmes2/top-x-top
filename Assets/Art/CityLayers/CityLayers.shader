Shader "TopXTop/CityLayers"
{
    Properties
    {
        [NoScaleOffset] _Sky ("Far sky", 2D) = "white" {}
        [NoScaleOffset] _Mid ("Landmarks", 2D) = "black" {}
        [NoScaleOffset] _Ground ("Stone ledge", 2D) = "black" {}
        _SkyRate ("Sky scroll", Range(0,1)) = 0.16
        _MidRate ("Landmark scroll", Range(0,1)) = 0.5
        _Layout ("Landmark width, height, center Y, phase", Vector) = (3.35,1.16,0.27,0.5)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Pixel
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Sky);
            SAMPLER(sampler_Sky);
            TEXTURE2D(_Mid);
            SAMPLER(sampler_Mid);
            TEXTURE2D(_Ground);
            SAMPLER(sampler_Ground);
            CBUFFER_START(UnityPerMaterial)
                float4 _Layout;
                float _SkyRate;
                float _MidRate;
            CBUFFER_END
            struct Output
            {
                float4 pos : SV_POSITION;
                float2 world : TEXCOORD0;
            };
            Output Vertex(float3 pos : POSITION)
            {
                Output o;
                o.pos = TransformObjectToHClip(pos);
                o.world = TransformObjectToWorld(pos).xy;
                return o;
            }
            half4 Pixel(Output i) : SV_Target
            {
                float y = floor((i.world.y + 0.18) * 100) * 0.01 + 0.005;
                if (y < 0.01)
                {
                    float u = (floor(i.world.x * 100) + 0.5) / 200;
                    return half4(SAMPLE_TEXTURE2D(_Ground, sampler_Ground, float2(u,1+(y-0.01)/0.68)).rgb,1);
                }

                float cameraX = _WorldSpaceCameraPos.x;
                float2 x = i.world.x - cameraX + cameraX * float2(_SkyRate, _MidRate);
                x = (floor(x * 100) + 0.5) * 0.01;
                float2 skyUV = float2(x.x / 3.9 + 0.5, y / 1.02 + 0.08);
                float2 midUV = float2(x.y, y - _Layout.z) / _Layout.xy + float2(_Layout.w,0.5);
                half3 sky = SAMPLE_TEXTURE2D(_Sky, sampler_Sky, skyUV).rgb;
                half4 mid = SAMPLE_TEXTURE2D(_Mid, sampler_Mid, midUV);
                return half4(lerp(sky, mid.rgb * 0.82, mid.a), 1);
            }
            ENDHLSL
        }
    }
}
