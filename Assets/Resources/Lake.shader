Shader "Valcraft/Lake"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ValcraftAtmosphere.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            // Bounded screen-space reflection. Sample only opaque geometry in the current camera,
            // and fall back to the analytic sky at borders, sky pixels or missed rays.
            float4 LakeSceneReflection(float3 origin,float3 direction) {
                if (_ValUltraPlus.y<.5 || direction.y<.015) return 0;
                bool haveFront=false;
                [loop] for (int stepIndex=0;stepIndex<20;stepIndex++) {
                    float t=.7+stepIndex*.85+stepIndex*stepIndex*.065;
                    float3 p=origin+direction*t;
                    float4 clipPos=TransformWorldToHClip(p);
                    if (clipPos.w<=.01) break;
                    float2 uv=clipPos.xy/clipPos.w;
                    uv=float2(uv.x,uv.y*_ProjectionParams.x)*.5+.5;
                    if (any(uv<.015) || any(uv>.985)) break;
                    float rawDepth=SampleSceneDepth(uv);
#if UNITY_REVERSED_Z
                    bool valid=rawDepth>.000001;
#else
                    bool valid=rawDepth<.999999;
#endif
                    if (!valid) { haveFront=false; continue; }
                    float sceneZ=LinearEyeDepth(rawDepth,_ZBufferParams);
                    float gap=-TransformWorldToView(p).z-sceneZ;
                    if (haveFront && gap>=0 && gap<1.6 && sceneZ>0) {
                        float edge=saturate(min(min(uv.x,uv.y),min(1-uv.x,1-uv.y))*12);
                        return float4(SampleSceneColor(uv),edge*(1-smoothstep(19,43,t)));
                    }
                    haveFront=gap<0;
                }
                return 0;
            }
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float ice : TEXCOORD1; };
            v2f vert(float4 vertex : POSITION, float2 flags : TEXCOORD0) {
                v2f o; o.ice=flags.x; o.pos=TransformObjectToHClip(vertex.xyz); o.world=TransformObjectToWorld(vertex.xyz); return o;
            }
            // Analytic waves, sampled on a coarse grid to retain the cubical world style. No extra textures or scene cameras.
            float3 LakeNormal(float2 world,float time,float detail) {
                float2 p=floor(world*(detail>1.5 ? 7 : 4))/(detail>1.5 ? 7 : 4);
                float2 a=normalize(float2(.84,.55)), b=normalize(float2(-.37,.93));
                float x=dot(p,a)*2.1-time*1.45;
                float y=dot(p,b)*3.9+time*1.1;
                float2 slope=a*(.105*cos(x))+b*(.064*cos(y));
                if (detail>1.5) {
                    float2 sweep=float2(.48,-.88);
                    slope+=sweep*.056*sin(dot(world,sweep)*.73+time*.82+sin(world.y*.29));
                    slope*=lerp(1,.27,smoothstep(24,105,length(world-_WorldSpaceCameraPos.xz)));
                }
                if (detail>1.5) {
                    float2 d=normalize(float2(.92,-.39));
                    slope+=d*(.045*cos(dot(p,d)*7.4-time*2.15));
                }
                return normalize(float3(-slope.x,1,-slope.y));
            }
            half4 frag(v2f i) : SV_Target {
                ValcraftNear(i.pos.xy);
                if (i.ice>.5) {
                    // Snap the reflected ray to the centre of one ice texel.
                    // The liquid water branch below keeps its continuous reflection.
                    float3 samplePoint=i.world;
                    samplePoint.xz=(floor(i.world.xz*16)+.5)/16;
                    float3 fromIce=_WorldSpaceCameraPos-samplePoint;
                    float iceRange=length(fromIce);
                    if (_ValUltraPlus.y<.5 || iceRange>=18 || fromIce.y<.02) discard;
                    float3 direction=normalize(fromIce);
                    float4 mirror=LakeSceneReflection(samplePoint+float3(0,.04,0),reflect(-direction,float3(0,1,0)));
                    float weight=(.015+.045*pow(1-saturate(direction.y),3))*(1-smoothstep(8,18,iceRange));
                    return half4(saturate(mirror.rgb)*float3(.88,.96,1),mirror.a*weight);
                }
                if (i.world.y>16.9) {
                    float stream=floor(i.world.x*5);
                    float pulse=sin(floor((i.world.y+i.world.z+_Time.y*6)*3)*.52+stream*8.81);
                    float foam=saturate((18.8-i.world.y)*.65)+step(.88,pulse)*.46;
                    float3 fall=lerp(float3(.08,.58,.77),float3(.88,1,1),saturate(.23+foam+.18*pulse));
                    return half4(fall*ValcraftWeatherLight(),.86);
                }
                float3 view=_WorldSpaceCameraPos-i.world;
                float fresnel=pow(1-abs(normalize(view).y),3);
                float2 p=floor(i.world.xz*float2(3,10));
                float wave=sin(p.x*.43+p.y*6.86+_Time.y*1.1)*sin(p.y*6.62-_Time.y);
                float3 c=lerp(float3(.06,.68,.74),float3(.46,.79,.96),fresnel);
                c+=step(.92,wave)*.36+wave*.05;
                float range=length(view.xz);
                float opacity=.55+fresnel*.39;
                float fog=ValcraftViewFog(range);
                if (_ValWater>.5 && view.y>0) {
                    float3 v=normalize(view);
                    float3 n=LakeNormal(i.world.xz,_Time.y,_ValWater);
                    float2 fromHull=i.world.xz-_ValWake.xy;
                    float aft=-dot(fromHull,_ValWake.zw);
                    float across=abs(dot(fromHull,float2(_ValWake.w,-_ValWake.z)));
                    float spray=_ValMedium.z*smoothstep(-.8,1.3,aft)*(1-smoothstep(3,10,aft));
                    float wake=spray*(1-smoothstep(.04,.54,abs(across-.8-.34*aft)));
                    n=normalize(n+float3(_ValWake.z,0,_ValWake.w)*wake*sin(10*aft-_Time.y*8)*.26);
                    float surfaceFresnel=pow(1-saturate(dot(v,n)),3);
                    float3 reflection=reflect(-v,n);
                    // Stylised sky reflection (not a planar/scene reflection).
                    float3 sky=lerp(ValcraftHorizon(),float3(.27,.60,.92),saturate(reflection.y*1.25));
                    float shimmer=pow(saturate(dot(reflection,normalize(_ValSun.xyz))),_ValWater>1.5 ? 72 : 40)*_ValLight.w;
                    float moon=pow(saturate(dot(reflection,-normalize(_ValSun.xyz))),48)*(1-_ValLight.w);
                    c=lerp(float3(.045,.56,.64),sky,.18+.78*surfaceFresnel);
                    if (_ValUltraPlus.y>.5 && range<55) {
                        float4 scene=LakeSceneReflection(i.world+float3(0,.035,0),reflection);
                        c=lerp(c,scene.rgb,scene.a*(.22+.68*surfaceFresnel)*(1-smoothstep(38,55,range)));
                    }
                    c+=wake*(.43+.21*wave)*float3(.78,1,1);
                    float farWater=smoothstep(18,96,length(view));
                    c+=(.055*wave+step(.94,wave)*.10)*(1-farWater);
                    float swell=sin(i.world.x*.24+sin(i.world.z*.19)+_Time.y*.48);
                    c=lerp(c,float3(.028,.35,.47)+.024*swell,farWater*.42*(1-surfaceFresnel));
                    c+=float3(.95,.74,.34)*shimmer*(.75+_ValGraphics.y)
                        +float3(.18,.30,.48)*moon;
                    fresnel=surfaceFresnel;
                    opacity=.55+fresnel*.39;
                    if (_ValVisuals.z>.5 && range<85) {
                        // Camera is perspective. Convert the opaque surface's eye depth to
                        // approximate vertical water thickness along the same viewing ray.
                        float rawDepth=SampleSceneDepth(GetNormalizedScreenSpaceUV(i.pos));
#if UNITY_REVERSED_Z
                        bool validDepth=rawDepth>.000001;
#else
                        bool validDepth=rawDepth<.999999;
#endif
                        float waterZ=-TransformWorldToView(i.world).z;
                        float sceneZ=LinearEyeDepth(rawDepth,_ZBufferParams);
                        if (validDepth && waterZ>.01 && sceneZ>waterZ && sceneZ<(_ProjectionParams.z-.1)) {
                            float depth=(sceneZ-waterZ)*view.y/waterZ;
                            float nearFade=(1-smoothstep(30,85,range))*smoothstep(.06,.18,view.y/max(length(view),.001));
                            float deep=smoothstep(1,9,depth);
                            c=lerp(c,float3(.028,.22,.38),deep*.70*nearFade*(1-fresnel));
                            if (_ValUltraPlus.y>.5 && nearFade>.01) {
                                float2 screenUV=GetNormalizedScreenSpaceUV(i.pos);
                                float2 bentUV=saturate(screenUV+n.xz*min(depth,4)*.009);
                                float bentZ=LinearEyeDepth(SampleSceneDepth(bentUV),_ZBufferParams);
                                if (bentZ>waterZ+.08 && bentZ<_ProjectionParams.z-.1)
                                    c=lerp(c,SampleSceneColor(bentUV)*float3(.60,.94,1),nearFade*(1-deep)*.37);
                            }
                            float shallow=(1-smoothstep(.35,2.1,depth))*nearFade;
                            float2 grid=floor(i.world.xz*6)/6;
                            float ripple=.16*sin(dot(grid,float2(4.5,2.3))-_Time.y*2.1);
                            float foam=(1-smoothstep(.75,1.45,depth+ripple))*shallow;
                            float caustic=saturate(1-abs(sin(grid.x*3.1+sin(grid.y*2.7+_Time.y*.7)))*3);
                            c=lerp(c,float3(.22,.80,.74),shallow*.38);
                            c+=float3(.48,.84,.83)*foam*.52+float3(.13,.21,.17)*caustic*shallow*_ValLight.w;
                            opacity=lerp(opacity,.34,shallow*(1-fresnel)*.65);
                        }
                    }
                    // Cheap, pixel-styled rain impact rings, without screen textures or extra cameras.
                    float wet=WeatherWet();
                    if (wet>.001) {
                        float2 cell=floor(i.world.xz*1.35);
                        float rnd=frac(sin(dot(cell,float2(12.9898,78.233)))*43758.5453);
                        float age=frac(_Time.y*1.8+rnd);
                        float2 delta=frac(i.world.xz*1.35)-float2(.5,.5);
                        float ring=1-smoothstep(.018,.055,abs(length(delta)-age*.40));
                        c+=wet*ring*(1-age)*.20*(1-smoothstep(18,46,range));
                    }
                }
                if (_ValWater>.5 && view.y<0) {
                    float upwards=saturate(-normalize(view).y);
                    c=lerp(float3(.018,.28,.39),float3(.42,.91,.94),smoothstep(.48,.84,upwards));
                    c+=.08*wave;
                    opacity=lerp(.90,.48,upwards);
                }
                c=lerp(c,ValcraftHorizon(),fog);
                return half4(c*ValcraftWeatherLight(),lerp(opacity,1,fog));
            }
            ENDHLSL
        }
    }
}
