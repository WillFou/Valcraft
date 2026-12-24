Shader "Valcraft/TidalGlass"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 pos:SV_POSITION; float2 p:TEXCOORD0; };
            V vert(float4 v:POSITION)
            {
                V o; o.pos=TransformObjectToHClip(v.xyz); o.p=v.xz;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float2 p=floor(i.p*4)*.25;
                float r=length(p);
                float t=_Time.y;
                float wave=sin(p.x*.8+t+sin(.4*p.y))+cos(1.13*p.y-t*.53+sin(.8*p.x+t));
                float crest=smoothstep(1.66,1.98,wave)*.36+smoothstep(42,44,r+.4*wave)*.52;
                return half4(lerp(float3(.03,.38,.54),float3(.67,1,.97),crest+.16*wave),.48+crest*.48);
            }
            ENDHLSL
        }
    }
}
