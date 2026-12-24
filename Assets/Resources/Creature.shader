Shader "Valcraft/Creature" {
    Properties {
        _Color ("Color", Color) = (1,1,1,1)
        _ValCreatureEmission ("Magic emission", Float) = 0
        _ValCreatureDetail ("Dragon scales", Float) = 0
        _ValFlightGate ("Long distance guide", Float) = 0
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ VALCRAFT_FLOCK
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ValcraftAtmosphere.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _ValCreatureEmission;
            float _ValCreatureDetail;
            float _ValFlightGate;
            CBUFFER_END
            struct V {
                float4 pos:SV_POSITION; float3 color:COLOR; float range:TEXCOORD0;
                float2 skin:TEXCOORD1; float sheen:TEXCOORD2;
                #ifdef VALCRAFT_FLOCK
                half4 surface:TEXCOORD3;
                #endif
            };
            struct Attributes {
                float4 vertex:POSITION; float3 normal:NORMAL;
                #ifdef VALCRAFT_FLOCK
                half4 tint:COLOR; float2 mapping:TEXCOORD0;
                #endif
            };
            V vert(Attributes v) {
                V o;
                o.pos=TransformObjectToHClip(v.vertex.xyz);
                o.range=length(TransformObjectToWorld(v.vertex.xyz).xz-_WorldSpaceCameraPos.xz);
                float3 n=TransformObjectToWorldNormal(v.normal);
                #ifdef VALCRAFT_FLOCK
                float3 tint=v.tint.rgb;
                float emit=step(.8,v.tint.a);
                o.surface=half4(tint,step(.3,v.tint.a)-emit);
                o.skin=v.mapping;
                #else
                float3 tint=_Color.rgb;
                float emit=_ValCreatureEmission;
                float3 a=abs(v.normal);
                o.skin=(a.y>.5 ? v.vertex.xz : a.x>.5 ? v.vertex.zy : v.vertex.xy)+.5;
                #endif
                o.color=tint*ValcraftWeatherLight()*(.82+.24*n.y-.13*n.x-.06*n.z)
                    +tint*emit*_ValGraphics.y*1.4;
                o.sheen=saturate(dot(n,_ValSun.xyz))*_ValLight.w;
                return o;
            }
            half4 frag(V i):SV_Target {
                // Only the active course marker should outlive the creature cull.
                if (_ValFlightGate>.5) {
                    float reach=max(350.0,_ValViewDistance);
                    clip(reach-i.range);
                    float mist=smoothstep(.74*reach,reach,i.range);
                    return half4(lerp(i.color,ValcraftHorizon()*ValcraftWeatherLight(),mist),1);
                }
                clip(123-i.range);
                float3 c=i.color;
                #ifdef VALCRAFT_FLOCK
                float4 surface=i.surface;
                #else
                float4 surface=float4(_Color.rgb,_ValCreatureDetail);
                #endif
                if (_ValVisuals.x>0 && surface.a>.5 && i.range<25) {
                    float2 p=floor(i.skin*24)/24*float2(6,5);
                    p.x+=.5*fmod(floor(p.y),2);
                    float2 q=abs(frac(p)-.5);
                    float rim=smoothstep(.27,.46,q.x+q.y*.5);
                    float strength=_ValVisuals.x*(1-smoothstep(10,25,i.range));
                    c*=1+strength*(.12-.25*rim);
                    c+=surface.rgb*i.sheen*strength*(1-rim)*.09;
                }
                return half4(lerp(c,ValcraftHorizon()*ValcraftWeatherLight(),ValcraftWeatherFog(i.range,smoothstep(80,123,i.range))),1);
            }
            ENDHLSL
        }
        Pass {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ValcraftDepthVertex
            #pragma fragment ValcraftDepthFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _ValCreatureEmission;
            float _ValCreatureDetail;
            float _ValFlightGate;
            CBUFFER_END
            #define VALCRAFT_CREATURE_DEPTH 1
            float _ValViewDistance;
            #include "ValcraftDepth.hlsl"
            ENDHLSL
        }
        Pass {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ValcraftShadowVertex
            #pragma fragment ValcraftShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _ValCreatureEmission;
            float _ValCreatureDetail;
            float _ValFlightGate;
            CBUFFER_END
            #include "ValcraftShadow.hlsl"
            ENDHLSL
        }
    }
}
