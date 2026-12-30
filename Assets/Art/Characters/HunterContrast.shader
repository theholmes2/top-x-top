Shader "TopXTop/HunterContrast"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [PerRendererData] _Wear ("Fatigue", Range(0,1)) = 0
        [PerRendererData] _WoundFlash ("Graze", Range(0,1)) = 0
        _Saturation ("Saturation", Range(0, 2)) = 1.38
        _Shadow ("Shadow", Color) = (0.025, 0.045, 0.09, 0.8)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Pixel
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                half _Saturation;
                float _Wear;
                float _WoundFlash;
                half4 _Shadow;
            CBUFFER_END
            struct Input
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
            };
            struct Output
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 tint : COLOR;
            };
            Output Vertex(Input v)
            {
                Output o;
                SetUpSpriteInstanceProperties();
                o.pos = TransformObjectToHClip(UnityFlipSprite(v.positionOS, unity_SpriteProps.xy));
                o.uv = v.uv;
                o.tint = v.tint * unity_SpriteColor;
                return o;
            }
            half4 Pixel(Output i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                // 원화의 살색과 가죽·갑옷 팔레트만 골라 자세가 달라져도 실루엣을 유지합니다.
                if (_Wear > 0 || _WoundFlash > 0)
                {
                    float3 palette = c.rgb;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    palette = LinearToSRGB(palette);
                    #endif
                    palette = round(palette * 255);
                    float2 dotXY = floor(float2(i.uv.x, 1 - i.uv.y) * _MainTex_TexelSize.zw);
                    bool skin = distance(palette, float3(238,195,154)) < 3;
                    bool leather = distance(palette, float3(128,77,54)) < 3 || distance(palette, float3(143,86,59)) < 3;
                    bool armor = distance(palette, float3(132,126,135)) < 3 || distance(palette, float3(107,105,112)) < 3;
                    if (skin && dotXY.y < 25 && dotXY.x >= 24 && fmod(dotXY.x + dotXY.y, 4) < 2)
                    {
                        c.rgb = lerp(c.rgb, half3(.44,.008,.012), .9);
                    }
                    float dirt = frac(dot(floor(dotXY * .6), float2(.31,.73)));
                    if ((leather || armor) && dotXY.y > 15 && dirt < _Wear * .8)
                    {
                        c.rgb = lerp(c.rgb, half3(.073,.018,.011), .82);
                    }
                    c.rgb = lerp(c.rgb, half3(1,.055,.028), _WoundFlash * .38);
                }
                half luminance = dot(c.rgb, half3(0.2126h, 0.7152h, 0.0722h));
                c.rgb = saturate(lerp(luminance.xxx, c.rgb, _Saturation));
                float2 uv = i.uv + _MainTex_TexelSize.xy * float2(-1, 1);
                half mask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(uv)).a;
                half shade = mask * _Shadow.a * (1 - c.a);
                half alpha = c.a + shade;
                half3 rgb = (c.rgb * c.a + _Shadow.rgb * shade) / max(alpha, 0.001h);
                return half4(rgb, alpha) * i.tint;
            }
            ENDHLSL
        }
    }
}
