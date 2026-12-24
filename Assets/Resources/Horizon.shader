Shader "Valcraft/Horizon"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ValcraftAtmosphere.hlsl"
            struct Attributes { float4 vertex : POSITION; half4 color : COLOR; };
            struct Varyings { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 tint : COLOR; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.world=TransformObjectToWorld(v.vertex.xyz);
                o.pos=TransformWorldToHClip(o.world);
                o.tint=v.color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.tint*=o.tint;
                #endif
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float range=length(i.world.xz-_WorldSpaceCameraPos.xz);
                clip(_ValViewDistance-range);
                float3 color=i.tint*ValcraftCloudShade(i.world);
                return half4(lerp(ValcraftRealm(color,i.world),ValcraftHorizon(),ValcraftViewFog(range))*ValcraftWeatherLight(),1);
            }
            ENDHLSL
        }
    }
}
