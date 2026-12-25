#ifndef VALCRAFT_ATMOSPHERE_INCLUDED
#define VALCRAFT_ATMOSPHERE_INCLUDED
float4 _ValLight, _ValSun, _ValGraphics, _ValHaze;
float _ValWater;
// Each restored island expands from its central stone into the neighbouring rock.
float4 _ValRealms[7];
float3 ValcraftRealm(float3 c,float3 p) {
    if(p.y<189) return c;
    float grey=0;
    [unroll] for(int k=0;k<7;k++) {
        float4 sphere=_ValRealms[k];
        float d=distance(p.xz,sphere.xy);
        float mask=1-smoothstep(sphere.z-1,sphere.z+1,d);
        float edge=sphere.w*(sphere.z+7)-3;
        grey=max(grey,mask*smoothstep(edge-2,edge+2,d));
    }
    float light=dot(c,float3(.27,.61,.12));
    return lerp(c,light*float3(.65,.72,.81)+float3(.06,.068,.087),grey*.97);
}
float4 _ValMedium; // cave, immersion, wake intensity, scattering sample count
float4 _ValWake;   // boat XZ, forward XZ
// 0.17 visual options; deliberately separate from G1/G2 parameters.
float4 _ValVisuals;
float _ValAurora;
float4 _ValWeather;
// x = reserved, y = screen reflections, z = moving cloud shadows.
float4 _ValUltraPlus;
float _ValViewDistance;
// A stable threshold per screen pixel. The same opaque pixel is owned by
// either the proxy or the detailed mesh, including the depth and water passes.
float _ValSectorCut;
float ValcraftCoverage(float2 screen) {
    return frac(52.982e0*frac(dot(floor(screen),float2(.06711056,.00583715))));
}
void ValcraftNear(float2 screen) {
    if (_ValSectorCut>0) clip(ValcraftCoverage(screen)-_ValSectorCut);
}
float ValcraftCloudShade(float3 world) {
    if (_ValUltraPlus.z<.5) return 1;
    float2 p=world.xz*.052+float2(_Time.y*.025,_Time.y*.013);
    float shape=sin(p.x+sin(p.y*.82))*sin(p.y*.73+sin(p.x*.62));
    float shade=smoothstep(.15,.64,shape);
    return 1-.22*shade*_ValLight.w*smoothstep(17,24,world.y)*(1-.5*saturate(_ValWeather.y));
}
// _ValWeather: x precipitation type, y strength, z storm glow.
float WeatherAmount() { return _ValGraphics.x>.5 ? saturate(_ValWeather.y) : 0; }
float WeatherWet() { return WeatherAmount()*step(.5,_ValWeather.x)*(1-step(2.5,_ValWeather.x)); }
float3 WeatherTint() {
    if (_ValWeather.x>4.5) return float3(.50,.44,.47); // ash
    if (_ValWeather.x>3.5) return float3(.78,.61,.40); // sand
    if (_ValWeather.x>2.5) return float3(.77,.85,.92); // snow
    if (_ValWeather.x>1.5) return float3(.38,.47,.59); // storm
    return float3(.52,.63,.74); // rain
}
float3 ValcraftWeatherLight() {
    float a=WeatherAmount();
    float shade=_ValWeather.x>1.5 && _ValWeather.x<2.5 ? .47 : _ValWeather.x>2.5 && _ValWeather.x<3.5 ? .16 : .30;
    return _ValLight.rgb*lerp(1,1-shade,a);
}
float ValcraftWeatherFog(float range,float baseFog) {
    return max(baseFog,WeatherAmount()*.72*smoothstep(18,96,range));
}
// All three surfaces use horizontal distance, so altitude never consumes the view radius.
float ValcraftViewFog(float range) {
    float t=saturate(range/max(128.0,_ValViewDistance));
    float high=smoothstep(42,108,_WorldSpaceCameraPos.y);
    float mist=lerp(.42,.16,high)*t*t;
    float rim=smoothstep(lerp(.64,.79,high),1.0,t);
    return ValcraftWeatherFog(range,lerp(mist,1.0,rim));
}
// One horizon colour shared by terrain, water, sky and creatures. Reference mode is independent of runtime globals.
float3 ValcraftHorizon() {
    float3 h=_ValGraphics.x > .5 ? _ValHaze.rgb : float3(.69,.85,.96);
    return lerp(h,WeatherTint(),WeatherAmount()*.82);
}
float ValcraftLightGain() { return _ValGraphics.x > .5 ? _ValGraphics.w : 1; }
#endif
