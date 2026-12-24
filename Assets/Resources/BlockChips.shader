Shader "Valcraft/BlockChips"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+5" }
        Pass
        {
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct InputVertex { float4 positionOS : POSITION; half4 tint : COLOR; };
            struct OutputVertex { float4 positionCS : SV_POSITION; half4 tint : COLOR; };
            OutputVertex vert(InputVertex input)
            {
                OutputVertex output;
                output.positionCS=TransformObjectToHClip(input.positionOS.xyz);
                output.tint=input.tint;
                return output;
            }
            half4 frag(OutputVertex input) : SV_Target { return input.tint; }
            ENDHLSL
        }
    }
}
