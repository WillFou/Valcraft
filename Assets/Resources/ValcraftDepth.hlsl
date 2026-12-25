#ifndef VALCRAFT_DEPTH_INCLUDED
#define VALCRAFT_DEPTH_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#ifdef VALCRAFT_ALPHA_CLIP
#include "ValcraftWind.hlsl"
TEXTURE2D(_MainTex);
SAMPLER(sampler_MainTex);
#endif
struct ValcraftDepthInput { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
struct ValcraftDepthOutput { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float range : TEXCOORD1; };
ValcraftDepthOutput ValcraftDepthVertex(ValcraftDepthInput v) {
    ValcraftDepthOutput o;
    float3 world=TransformObjectToWorld(v.positionOS.xyz);
#ifdef VALCRAFT_ALPHA_CLIP
    world=ValcraftWindPosition(world,v.uv);
#endif
    o.positionCS=TransformWorldToHClip(world);
    o.uv=v.uv;
    o.range=length(world.xz-_WorldSpaceCameraPos.xz);
    return o;
}
half4 ValcraftDepthFragment(ValcraftDepthOutput i) : SV_Target {
#ifdef VALCRAFT_ALPHA_CLIP
    ValcraftNear(i.positionCS.xy);
    clip(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a-.45);
#elif defined(VALCRAFT_CREATURE_DEPTH)
    clip((_ValFlightGate>.5?max(350.0,_ValViewDistance):123.0)-i.range);
#else
    clip(123-i.range);
#endif
    return 0;
}
#endif
