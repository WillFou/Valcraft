Shader "Valcraft/Valley"
{
    Properties {
        _MainTex ("Atlas", 2D) = "white" {}
        _ValDetailTex ("Atlas 32", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "ValcraftWind.hlsl"
            #include "ValcraftVolume.hlsl"
            #include "ValcraftFrost.hlsl"
            struct v2f {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                half4 tint : COLOR;
                float3 glow : TEXCOORD3;
            };
            TEXTURE2D(_MainTex);
            TEXTURE2D(_ValDetailTex);
            SAMPLER(sampler_MainTex);
            struct Attributes {
                float4 vertex : POSITION;
                float2 texcoord : TEXCOORD0;
                float3 texcoord1 : TEXCOORD1;
                half4 color : COLOR;
            };
            v2f vert(Attributes v) {
                v2f o;
                o.world = ValcraftWindPosition(TransformObjectToWorld(v.vertex.xyz),v.texcoord);
                o.pos = TransformWorldToHClip(o.world);
                o.uv = v.texcoord.xy;
                o.tint = v.color;
                o.glow=v.texcoord1.xyz;
                return o;
            }
            // The atlas is point sampled; emission follows its bright pixels rather than making a whole block white.
            float3 ValcraftEmission(float tile,float3 albedo,float2 position) {
                if (_ValGraphics.y<=0) return 0;
                float strength=0;
                if(tile==9 || tile==13) strength=1.15;
                if(tile==16) strength=.72;
                if(tile>=33 && tile<=36) strength=1.40;
                if(tile==60 || tile==62) strength=1.35+.10*sin(_Time.y*1.6+position.x*.17+position.y*.23);
                float mask=smoothstep(.35,.80,max(albedo.r,max(albedo.g,albedo.b)));
                return albedo*mask*strength*_ValGraphics.y;
            }
            half4 frag(v2f i) : SV_Target {
                ValcraftNear(i.pos.xy);
                half4 albedo=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                clip(albedo.a-.45);
                if (_ValVisuals.x>0) {
                    float detail=_ValVisuals.x*(1-smoothstep(18,36,length(i.world-_WorldSpaceCameraPos)));
                    // Fade the second atlas out before its smaller pixels become distracting at distance.
                    if (detail>.001) albedo.rgb=lerp(albedo.rgb,SAMPLE_TEXTURE2D(_ValDetailTex,sampler_MainTex,i.uv).rgb,detail);
                }
                float tile=ValcraftTile(i.uv);
                // Derivatives must be computed before branching on the material.
                // Ice (11, 61) uses the atlas directly on every face.
                float3 faceNormal=cross(ddy(i.world),ddx(i.world));
                if (_ValVisuals.x>.01 && tile==8) {
                    faceNormal*=rsqrt(max(1e-14,dot(faceNormal,faceNormal)));
                    float3 toEye=normalize(_WorldSpaceCameraPos-i.world);
                    if (dot(faceNormal,toEye)<0) faceNormal=-faceNormal;
                    albedo.rgb=SnowSurface(i.world,faceNormal,toEye,albedo.rgb);
                }
                float sh=GetMainLight(TransformWorldToShadowCoord(i.world),i.world,half4(1,1,1,1)).shadowAttenuation;
                float3 light=lerp(float3(.64,.73,.87),float3(1.09,1.025,.965),sh);
                float3 c=albedo.rgb*i.tint.rgb*light*(1-_ValGraphics.z*(1-i.tint.a))*ValcraftCloudShade(i.world);
                // The lantern face (tile 13 of the 8-column atlas) stays bright in shadow.
                if (all(floor(i.uv*8)==float2(5,1))) c=albedo.rgb;
                float3 relative=i.world-_WorldSpaceCameraPos;
                float dist=length(relative);
                float range=length(relative.xz);
                float haze=ValcraftViewFog(range);
                c=lerp(c,float3(.07,.55,.64),.8*saturate((16.88-i.world.y)*.27));
                float3 horizon=ValcraftHorizon();
                float glow=all(floor(i.uv*8)==float2(5,1)) || all(floor(i.uv*8)==float2(1,1));

                if(tile==60 || tile==62) glow=1;
                float3 emission=ValcraftEmission(tile,albedo.rgb,i.world.xz);
                if(tile>=33 && tile<=36) glow=1;
                float3 lit=c*lerp(ValcraftWeatherLight(),float3(1,1,1),glow)+i.glow*ValcraftLightGain()*(1-.74*_ValLight.w)*(1-glow)+emission;
                if(tile>=33 && tile<=36) lit=albedo.rgb*(.82+.22*i.tint.rgb)+emission;
                if (_ValGraphics.x>.5 && glow>.5) {
                    float peak=max(lit.r,max(lit.g,lit.b));
                    lit/=1+.65*max(0,peak-.91);
                }
                lit=ValcraftMedium(lit,i.world,relative,dist,i.pos.xy,glow);
                lit+=i.glow*_ValMedium.x*(1-glow)*.84;
                return half4(lerp(ValcraftRealm(lit,i.world),horizon*ValcraftWeatherLight(),haze),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ValcraftDepthVertex
            #pragma fragment ValcraftDepthFragment
            #define VALCRAFT_ALPHA_CLIP
            #include "ValcraftDepth.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ValcraftShadowVertex
            #pragma fragment ValcraftShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #define VALCRAFT_ALPHA_CLIP
            #include "ValcraftShadow.hlsl"
            ENDHLSL
        }
    }
}
