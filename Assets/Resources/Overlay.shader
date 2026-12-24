Shader "Valcraft/Overlay"
{
    Properties { _MainTex ("Image",2D) = "white" {} _FontMask ("Font mask",Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Cull Off ZTest Always ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float _FontMask;
            CBUFFER_END
            struct Attributes { float3 positionOS:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Varyings { float4 pos:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            Varyings vert(Attributes v) {
                Varyings o;
                // Mesh coordinates are already in normalized screen space.
                o.pos=float4(v.positionOS.x,v.positionOS.y*_ProjectionParams.x,UNITY_NEAR_CLIP_VALUE,1);
                o.color=v.color; o.uv=v.uv; return o;
            }
            half4 frag(Varyings i) : SV_Target {
                half4 pixel=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                pixel.rgb=lerp(pixel.rgb,1,_FontMask);
                return i.color*pixel;
            }
            ENDHLSL
        }
    }
}
