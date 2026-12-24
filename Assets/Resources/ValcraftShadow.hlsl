#ifndef VALCRAFT_SHADOW_INCLUDED
#define VALCRAFT_SHADOW_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
float3 _LightDirection, _LightPosition;
#ifdef VALCRAFT_ALPHA_CLIP
#include "ValcraftWind.hlsl"
TEXTURE2D(_MainTex);
SAMPLER(sampler_MainTex);
#endif
struct ValcraftShadowInput {
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float2 uv : TEXCOORD0;
};
struct ValcraftShadowOutput {
    float4 positionCS : SV_POSITION;
    float2 uv : TEXCOORD0;
};
ValcraftShadowOutput ValcraftShadowVertex(ValcraftShadowInput v) {
    ValcraftShadowOutput o;
    float3 positionWS=TransformObjectToWorld(v.positionOS.xyz);
#ifdef VALCRAFT_ALPHA_CLIP
    positionWS=ValcraftWindPosition(positionWS,v.uv);
#endif
    float3 normalWS=TransformObjectToWorldNormal(v.normalOS);
    float3 lightDirection=_LightDirection;
#if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
    lightDirection=normalize(_LightPosition-positionWS);
#endif
    o.positionCS=ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS,normalWS,lightDirection)));
    o.uv=v.uv;
    return o;
}
half4 ValcraftShadowFragment(ValcraftShadowOutput i) : SV_Target {
#ifdef VALCRAFT_ALPHA_CLIP
    clip(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a-.45);
#endif
    return 0;
}
#endif
