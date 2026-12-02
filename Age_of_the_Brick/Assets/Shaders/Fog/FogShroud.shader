Shader "AgeOfTheBrick/FogShroud"
{
    Properties
    {
        _VisionTex ("Vision Tex", 2D) = "black" {}
        _UnexploredColor ("Unexplored Color", Color) = (0,0,0,1)
        _UnexploredTex ("Unexplored Tex", 2D) = "white" {}
        _UseUnexploredTex ("Use Unexplored Tex", Float) = 0
        _ExploredDarken ("Explored Darken", Range(0,1)) = 0.45
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "FogShroud"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_VisionTex); SAMPLER(sampler_VisionTex);
            TEXTURE2D(_UnexploredTex); SAMPLER(sampler_UnexploredTex);
            float4 _UnexploredColor;
            float _UseUnexploredTex;
            float _ExploredDarken;

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 rg = SAMPLE_TEXTURE2D(_VisionTex, sampler_VisionTex, i.uv).rg;
                float explored = rg.r;
                float visible = rg.g;

                float aUnexplored = saturate(1.0 - explored);
                float aExploredDim = saturate(explored * (1.0 - visible)) * _ExploredDarken;

                float3 unexploredRgb = _UnexploredColor.rgb;
                if (_UseUnexploredTex > 0.5)
                    unexploredRgb = SAMPLE_TEXTURE2D(_UnexploredTex, sampler_UnexploredTex, i.uv).rgb;

                // Layer unexplored over explored dim (standard over compositing)
                float exploredA = aExploredDim * (1.0 - aUnexplored);
                float alpha = saturate(aUnexplored + exploredA);
                float3 rgb = unexploredRgb * aUnexplored + float3(0, 0, 0) * exploredA;
                if (alpha > 1e-4)
                    rgb /= alpha;
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}