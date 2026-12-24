Shader "Valcraft/PlanGuide"
{
    Properties { _Color ("Color", Color) = (0.34,0.9,0.7,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Cull Back ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(float4 vertex : POSITION,float2 uv : TEXCOORD0)
            { Varyings o; o.position=TransformObjectToHClip(vertex.xyz); o.uv=uv; return o; }
            half4 frag(Varyings i) : SV_Target
            {
                float2 d=min(i.uv,1-i.uv);
                float edge=1-smoothstep(.018,.045,min(d.x,d.y));
                return half4(_Color.rgb,lerp(.14,.88,edge));
            }
            ENDHLSL
        }
    }
}
