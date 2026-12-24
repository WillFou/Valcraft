Shader "Valcraft/Dawn"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ValcraftAtmosphere.hlsl"
            float _ValSevenLight;
            float _ValMoonNight;
            struct v2f { float4 pos : SV_POSITION; float3 ray : TEXCOORD0; };
            v2f vert(float4 vertex : POSITION) {
                v2f o; o.pos=TransformObjectToHClip(vertex.xyz); o.ray=vertex.xyz; return o;
            }
            float hash(float2 p) { return frac(sin(dot(p,float2(45.31,97.3)))*4537.4); }
            float noise(float2 p) {
                float2 u=frac(p), i=floor(p);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),u.x),
                            lerp(hash(i+float2(0,1)),hash(i+1),u.x),u.y);
            }
            float cloud(float2 p) {
                p=floor(p*1.6)/1.6;
                return step(.69,noise(p*.064)+.18*noise(p*.2));
            }
            half4 frag(v2f i) : SV_Target {
                float3 dir=normalize(i.ray);
                float3 c=lerp(float3(1,.905,.78),float3(.24,.63,.94),saturate(dir.y*1.85));
                c=lerp(c,float3(.09,.36,.78),saturate(dir.y-.48));
                float3 sun=_ValSun.xyz;
                float night=1-_ValLight.a;
                float3 dark=lerp(float3(.16,.22,.42),float3(.018,.035,.13),saturate(dir.y*1.7));
                float2 sky=dir.xz/(1+max(0,dir.y))*150;
                float seed=hash(floor(sky));
                float spark=step(.974,seed)*step(length(frac(sky)-.5),.09+.13*hash(floor(sky)+4));
                dark+=spark*smoothstep(.04,.3,dir.y)*(.74+.22*sin(_Time.y*2+seed*400));
                c=lerp(c,dark,night);
                c+=float3(.6,.15,.035)*exp(-abs(sun.y)*8-dir.y*3)*saturate(dot(dir,sun));
                if (_ValGraphics.x>1.5) {
                    float dusk=exp(-abs(sun.y)*6)*smoothstep(.01,.12,dir.y)*(1-smoothstep(.16,.62,dir.y));
                    c=lerp(c,float3(1,.38,.16),dusk*(.23+.46*saturate(dot(dir,sun))));
                }
                float3 moon=dir+sun;
                c+=float3(.24,.35,.55)*exp(-length(moon)*7);
                float3 q=dir-sun;
                float d=length(q);
                c+=float3(.42,.29,.12)*exp(-length(q)*5.5);
                float2 p=dir.xz/max(.01,dir.y)*22+float2(_Time.y*.52,0);
                float shade=cloud(p+float2(.45,1.25));
                float cl=cloud(p);
                if (_ValGraphics.x>2.5 && dir.y>.015) {
                    // Integrate density in eight strata of the cloud layer, with a sun-side sample.
                    float transmission=1;
                    float3 radiance=0;
                    float low=154, high=184;
                    float startY=max(low,_WorldSpaceCameraPos.y);
                    float stride=max(0,high-startY)/8;
                    float sunset=exp(-abs(sun.y)*6);
                    [unroll] for (int layer=0;layer<8;layer++) {
                        float h=startY+stride*(layer+.5);
                        float2 pointXZ=_WorldSpaceCameraPos.xz+dir.xz*((h-_WorldSpaceCameraPos.y)/max(.06,dir.y));
                        float2 uvw=pointXZ*.012+float2(-_Time.y*.027,h*.009);
                        float mask=1-abs(h-169)/15;
                        float detail=noise(uvw*3.4+h*.024);
                        float density=smoothstep(.60,.86,noise(uvw)+detail*.22+mask*.20)*mask;
                        float shadeSun=saturate(.55+(noise(uvw)-noise(uvw+sun.xz*.19))*3);
                        float3 baseTone=lerp(float3(.41,.53,.69),float3(1,.97,.90),saturate(.55*shadeSun+.48*(h-low)/30));
                        baseTone=lerp(baseTone,float3(1,.55,.31),sunset*.50);
                        float alpha=1-exp(-density*stride*.16);
                        radiance+=transmission*alpha*baseTone*(.13+.87*_ValLight.w);
                        transmission*=1-alpha;
                    }
                    cl=1-transmission;
                    c=lerp(c,c*transmission+radiance,smoothstep(.02,.19,dir.y));
                }
                if (_ValGraphics.x<=2.5) c=lerp(c,lerp(float3(.89,.92,.99),float3(1,.992,.935),cl),
                   max(cl,shade)*(.87-.8*night)*smoothstep(.03,.24,dir.y));
                if (length(moon)<.053) c=float3(.83,.96,1);
                if (d<.058) c=float3(1,1,.87);
                if (_ValGraphics.x>.5) {
                    // Warm sunset colours and a faint halo; retain the original pixelated clouds and stars.
                    c+=float3(.18,.065,.018)*exp(-abs(sun.y)*9)*pow(saturate(dot(dir,sun)),6)*smoothstep(0,.15,dir.y);
                    // Selective HDR on sun/moon; no full-screen exposure boost.
                    c+=_ValGraphics.y*(float3(.85,.68,.38)*(1-smoothstep(.048,.070,d))
                        +float3(.16,.27,.39)*(1-smoothstep(.044,.065,length(moon))));
                }
                if (_ValVisuals.x>0 && dir.y>.08) {
                    float2 highCloud=dir.xz/max(.08,dir.y)*31+float2(-_Time.y*.20,_Time.y*.08);
                    float wisps=smoothstep(.54,.82,noise(highCloud*.09)+.12*noise(highCloud*.32));
                    c=lerp(c,lerp(float3(.29,.38,.55),float3(1,.93,.84),_ValLight.w),
                        wisps*.20*_ValVisuals.x*smoothstep(.08,.38,dir.y)*(1-cl));
                    float polar=_ValAurora*_ValVisuals.x*smoothstep(.55,.95,night)*(1-WeatherAmount())*(1-cl);
                    if (polar>.001) {
                        float angle=atan2(dir.z,dir.x);
                        // Pixelated ribbons bend slowly across the sky, brightest near their lower edge.
                        float a=angle+.045*sin(angle*5+_Time.y*.17);
                        float y=dir.y;
                        float baseHeight=.33+.10*sin(a*3+_Time.y*.09)+.045*sin(a*7-_Time.y*.13);
                        float curtain=smoothstep(baseHeight-.025,baseHeight+.025,y)*(1-smoothstep(baseHeight+.035,baseHeight+.24,y));
                        float rays=.53+.47*pow(saturate(sin(a*39+sin(a*8)*2+_Time.y*.25)),2);
                        float3 tint=lerp(float3(.09,.65,.38),float3(.31,.22,.68),saturate((y-baseHeight)*5));
                        float second=.57+.08*cos(a*4-_Time.y*.14)+.045*sin(a*8+_Time.y*.2);
                        float band=smoothstep(second-.035,second,y)*(1-smoothstep(second,second+.21,y));
                        float strands=.55+.45*sin(a*78+sin(a*9+_Time.y*.29)*4);
                        c+=polar*(tint*curtain*rays*.94+float3(.22,.31,.76)*band*strands*.54);
                    }
                }
                // Clouds hide the bright sun/stars in a storm; no full-screen lightning flash.
                float weather=WeatherAmount();
                if (weather>.001) {
                    float cloudShade=.72+.20*cl+.08*shade;
                    float3 overcast=WeatherTint()*_ValLight.rgb*cloudShade;
                    c=lerp(c,overcast,weather*(_ValWeather.x>1.5 && _ValWeather.x<2.5 ? .94 : .80));
                    if (_ValWeather.x>1.5 && _ValWeather.x<2.5)
                        c+=float3(.12,.17,.24)*_ValWeather.z*weather*pow(saturate(dir.y),.8)*pow(saturate(dot(dir.xz,float2(.8,.6))),4);
                }
                // Match the distant sea and hide the edge of the streamed landscape.
                c=lerp(ValcraftHorizon()*ValcraftWeatherLight(),c,smoothstep(0,.15,dir.y));
                if (_ValSevenLight>.001 && dir.y>-.08) {
                    float az=atan2(dir.z,dir.x);
                    float wave=dir.y-.18-.08*sin(4*az+_Time.y*.52)-.035*sin(11*az-_Time.y);
                    float band=exp(-19*wave*wave);
                    float threads=.82+.18*sin(67*az+9*wave+_Time.y);
                    float3 spectrum=.55+.45*cos(float3(0.0,4.19,2.09)+az*3+wave*8+_Time.y*.76);
                    c=lerp(c,c*.38+spectrum*threads*1.17,band*_ValSevenLight*smoothstep(-.08,.14,dir.y));
                }
                if (_ValMoonNight>.5) {
                    float3 midnight=lerp(float3(.21,.12,.43),float3(.018,.035,.16),saturate(dir.y*1.6));
                    float3 tile=floor(dir*175.);
                    float sparkle=step(.996,frac(sin(dot(tile,float3(32.83,75.31,25.9)))*12741.3));
                    float disk=smoothstep(.988,.989,dot(dir,normalize(float3(-.2,.53,.9))));
                    c=lerp(midnight,c,.19)+.68*sparkle*saturate(dir.y*3)+disk*float3(.61,.71,.85);
                }
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
