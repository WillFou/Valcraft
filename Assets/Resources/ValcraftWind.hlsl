#ifndef VALCRAFT_WIND_INCLUDED
#define VALCRAFT_WIND_INCLUDED
#include "ValcraftAtmosphere.hlsl"
float ValcraftTile(float2 uv) { float2 t=floor(uv*8); return t.x+t.y*8; }
// Only the crossed quads of decorative grass/daisies/poppies (49..51).
// Their vertices stay within the original voxel footprint, and their roots are fixed.
// Share this function across visible, depth and shadow passes.
float3 ValcraftWindPosition(float3 world,float2 uv) {
    float tile=ValcraftTile(uv);
    if (_ValVisuals.y<=0) return world;
    if ((tile==6 || tile==7) && _ValGraphics.x>1.5) {
        float gust=sin(dot(world.xz,float2(.41,.19))+world.y*.31-_Time.y*1.65);
        world.xz+=float2(.26,.12)*gust*_ValVisuals.y*(1+WeatherAmount());
        return world;
    }
    if (tile<49 || tile>51) return world;
    float h=smoothstep(.04,.96,frac(uv.y*8));
    float2 cell=floor(world.xz);
    float phase=dot(cell,float2(.71,.39));
    float gust=sin(_Time.y*1.7+phase)*.7+sin(_Time.y*.83+phase*.47)*.3;
    float front=sin(dot(cell,float2(.093,.056))-_Time.y*1.35);
    gust=lerp(gust,front,.42)+.24*WeatherWet()*sin(_Time.y*3+phase);
    float crossWind=cos(_Time.y*1.2+phase*.73)*.55;
    float wind=_ValVisuals.y*h*h*lerp(.65,1,WeatherAmount())*(1-.82*_ValMedium.x);
    world.xz+=float2(gust,crossWind)*wind;
    return world;
}
#endif
