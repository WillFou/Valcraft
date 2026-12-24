Shader "Valcraft/SevenTrail"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 position:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            V vert(float4 vertex:POSITION,half4 color:COLOR,float2 uv:TEXCOORD0)
            {
                V o;
                o.position=TransformObjectToHClip(vertex.xyz);
                o.color=color;
                o.uv=uv;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float width=abs(i.uv.y*2-1);
                return half4(i.color.rgb+.23*(1-smoothstep(0,.37,width)),
                    i.color.a*(1-smoothstep(.48,1,width))*.92);
            }
            ENDHLSL
        }
    }
}
