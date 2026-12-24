#ifndef VALCRAFT_VOLUME_INCLUDED
#define VALCRAFT_VOLUME_INCLUDED

// Bounded single scattering along the camera-to-fragment ray, in world units.
// Sample the URP main light shadow map in each stratum, including across cascade boundaries.
float3 ValcraftShafts(float3 direction, float distanceToSurface, float2 pixel)
{
#if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
    float limit=min(distanceToSurface,64.0);
    float forward=saturate(dot(direction,_ValSun.xyz));
    float strength=(1-.92*_ValMedium.x)*_ValLight.w*(.14+.86*forward*forward*forward)*(1-.70*WeatherAmount());
    if (_ValMedium.w<1 || strength<.025 || limit<1.5) return 0;
    int count=(int)_ValMedium.w;
    float offset=frac(52.982*frac(dot(floor(pixel),float2(.06711056,.00583715))));
    float stride=limit/count;
    float scatter=0;
    [loop] for (int j=0;j<count;j++)
    {
        float t=(j+.18+offset*.64)*stride;
        float3 probe=_WorldSpaceCameraPos+direction*t;
        float4 shadowCoord=TransformWorldToShadowCoord(probe);
        float visibility=GetMainLight(shadowCoord,probe,half4(1,1,1,1)).shadowAttenuation;
        float density=exp2(-.024*max(0,probe.y-21)-.017*t);
        scatter+=visibility*density;
    }
    float3 tint=lerp(float3(1,.84,.57),float3(.20,.86,.92),_ValMedium.y);
    return tint*(scatter*stride*.0075*strength);
#else
    return 0;
#endif
}
float3 ValcraftMedium(float3 lit,float3 world,float3 ray,float dist,float2 pixel,float emitter)
{
    if (_ValGraphics.x<.5) return lit;
    if (_ValMedium.x>.001)
    {
        float cave=_ValMedium.x*(1-emitter);
        float attenuation=1-exp2(-dist*.061);
        float3 mist=lerp(float3(.036,.054,.107),float3(.13,.21,.28),saturate(world.y*.027));
        lit=lerp(lit,lit*float3(.22,.29,.43)+float3(.005,.008,.016),cave);
        lit=lerp(lit,mist,cave*attenuation*.29);
    }
    if (_ValMedium.y>.001)
    {
        float2 uv=world.xz*1.72+world.y*.34;
        float t=_Time.y*.85;
        float a=sin(uv.x+sin(uv.y+t)+t)+cos(uv.y*1.31+sin(uv.x-t)-t);
        float crestMask=1-smoothstep(.04,.19,abs(a));
        float3 transmission=exp2(-dist*float3(.145,.065,.044));
        float3 water=float3(.024,.32,.42)*(.55+.45*_ValLight.w);
        float3 bottom=lit+crestMask*float3(.13,.29,.26)*_ValLight.w;
        lit=lerp(lit,lerp(water,bottom,transmission),_ValMedium.y);
    }
    return lit+ValcraftShafts(ray/max(.001,dist),dist,pixel);
}
#endif
