Shader "Valcraft/WeatherParticles"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+15" "RenderType"="Transparent" }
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
                float coverage=(1-smoothstep(.55,1,uv.x))*(1-smoothstep(.65,1,uv.y));
                if (_ValWeather.x>2.5 && _ValWeather.x<3.5) {
                    float2 q=i.uv*2-1;
                    float a=atan2(q.y,q.x+.00001)+_Time.y*.54;
                    float radius=length(q);
                    float arms=pow(abs(cos(a*3)),6);
                    coverage=(1-smoothstep(.22,.47+.51*arms,radius))*.91;
                }
                float fade=smoothstep(.8,2,d)*(1-smoothstep(12,21,d));
                clip(i.world.y-17.02);
                return half4(i.color.rgb*lerp(.60,1,_ValLight.w),i.color.a*coverage*fade*_ValWeather.y);
            }
            ENDHLSL
        }
    }
}
