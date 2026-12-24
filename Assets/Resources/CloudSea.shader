Shader "Valcraft/CloudSea"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ValcraftAtmosphere.hlsl"
            float4 _Pass;
            struct V {float4 pos:SV_POSITION; float3 world:TEXCOORD0;};
            V vert(float4 vertex:POSITION)
            {
                V o;
                o.world=TransformObjectToWorld(vertex.xyz);
                o.pos=TransformWorldToHClip(o.world);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float2 d=i.world.xz-_WorldSpaceCameraPos.xz;
                float2 p=floor((i.world.xz+_Time.y*float2(.7,.19))/4)*.123;
                float f=sin(p.x+sin(p.y*1.7))*.35+sin(p.y+cos(p.x*.67))*.35;
                f+=cos((p.x+p.y)*2.1+i.world.y*.16)*.14;
                float a=smoothstep(-.38,.35,f)*.52;
                float high=smoothstep(164,205,_WorldSpaceCameraPos.y);
                a*=lerp(.34,1,high)*(1-smoothstep(_ValViewDistance*.64,_ValViewDistance,length(d)));
                a*=smoothstep(0,5,abs(i.world.y-_WorldSpaceCameraPos.y));
                a*=lerp(1,smoothstep(12,40,length(i.world.xz-_Pass.xy)),_Pass.z);
                float3 tint=lerp(float3(.71,.81,1),float3(1,.95,.86),saturate(f+.45));
                return half4(tint*ValcraftWeatherLight(),a);
            }
            ENDHLSL
        }
    }
}
