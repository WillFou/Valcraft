Shader "Valcraft/AmbientParticles"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off ZTest LEqual
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ValcraftAtmosphere.hlsl"
            struct Attributes { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Varyings { float4 pos:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; };
            Varyings vert(Attributes v) {
                Varyings o; o.pos=TransformObjectToHClip(v.vertex.xyz); o.world=TransformObjectToWorld(v.vertex.xyz);
                o.color=v.color; o.uv=v.uv; return o;
            }
            half4 frag(Varyings i):SV_Target {
                float d=distance(i.world,_WorldSpaceCameraPos);
                float2 uv=abs(i.uv-.5)*2;
                float coverage=1-smoothstep(.28,1,length(uv));
                float fade=smoothstep(.8,2,d)*(1-smoothstep(10,16,d));
                // No particles below the surface of the lake.
                clip(i.world.y-17.02);
                return half4(i.color.rgb*(.82+.4*_ValGraphics.y),i.color.a*coverage*fade);
            }
            ENDHLSL
        }
    }
}
