#ifndef VALCRAFT_FROST_INCLUDED
#define VALCRAFT_FROST_INCLUDED
float2 SnowHash(float2 cell)
{
    float3 a=frac(cell.xyx*float3(.1031,.1030,.0973));
    a+=dot(a,a.yzx+33.33);
    return frac((a.xx+a.yz)*a.zy);
}
float3 SnowSurface(float3 world,float3 n,float3 v,float3 baseColor)
{
    float2 p=abs(n.y)>.6 ? world.xz : (abs(n.x)>.6 ? world.zy : world.xy);
    float nearDetail=1-smoothstep(12,46,distance(world,_WorldSpaceCameraPos));
    float fleck=SnowHash(floor(p*17)).x;
    float drift=.5+.5*sin(p.x*1.56+sin(p.y*.93)*2.1);
    float3 reflected=reflect(-v,n);
    float sparkle=smoothstep(.965,1,fleck)*pow(saturate(dot(reflected,_ValSun.xyz)*.5+.5),9);
    return baseColor*(.93+.065*drift+.08*nearDetail*(fleck-.5))+nearDetail*sparkle*.44;
}
#endif
