Shader "TopXTop/TitleLight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        [Toggle] _Crest ("Logo", Float) = 0
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Crest;
            struct Vertex { float4 p:POSITION; float2 uv:TEXCOORD0; half4 tint:COLOR; };
            struct Varying { float4 p:SV_POSITION; float2 uv:TEXCOORD0; half4 tint:COLOR; };
            Varying vert(Vertex v)
            {
                Varying o;
                o.p = UnityObjectToClipPos(v.p);
                o.uv = v.uv;
                o.tint = v.tint;
                return o;
            }
            half4 frag(Varying i):SV_Target
            {
                float t = _Time.y;
                half4 c = tex2D(_MainTex, i.uv);
                float2 uv = float2(i.uv.x, 1-i.uv.y);
                if (_Crest > .5)
                {
                    float edge = abs(uv.x + uv.y*.13 - (frac(t/5)*5 - .25));
                    c.rgb += half3(.55,.52,.37) * (1-smoothstep(.01,.065,edge));
                }
                else
                {
                    float2 grid = floor(uv*float2(320,180))/float2(320,180);
                    float d = length((uv-float2(.797,.37))*float2(1,1.65));
                    c.rgb += half3(.015,.28,.33)*saturate(1-d*11)*(.52+.48*sin(t*1.7));
                    // 두 안개 층은 산등성이 부근에서 서로 다른 속도로 흘러갑니다.
                    float mist = saturate(1-abs(grid.y-.553)*37)*saturate(.5+.5*sin(grid.x*27-t*.32+grid.y*132));
                    mist += saturate(1-abs(grid.y-.622)*54)*saturate(.5+.5*sin(grid.x*21-t*.68+grid.y*173));
                    c.rgb += half3(.06,.145,.16)*mist*smoothstep(.12,.32,grid.x)*(1-smoothstep(.8,.95,grid.x));
                }
                return c*i.tint;
            }
            ENDHLSL
        }
    }
}