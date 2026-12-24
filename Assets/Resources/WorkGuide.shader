Shader "Valcraft/WorkGuide"
{
    Properties { _Color ("Color", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            CBUFFER_END
            struct v2f { float4 pos : SV_POSITION; float3 local : TEXCOORD0; };
            v2f vert(float4 vertex : POSITION) {
                v2f o; o.pos=TransformObjectToHClip(vertex.xyz); o.local=vertex.xyz; return o;
            }
            half4 frag(v2f i) : SV_Target {
                float3 d=abs(i.local);
                float edge=max(min(d.x,d.y),max(min(d.x,d.z),min(d.y,d.z)));
                return half4(_Color.rgb,lerp(.13,.96,smoothstep(.479,.494,edge)));
            }
            ENDHLSL
        }
    }
}
