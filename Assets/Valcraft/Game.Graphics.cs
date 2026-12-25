using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        const string GraphicsPrefs="Valcraft.Graphics.";
        static readonly string[] GraphicsNames={"Classique","Équilibré","Ultra","Ultra+"};
        static readonly int ViewDistanceId=Shader.PropertyToID("_ValViewDistance");
        int distanceChoice; // 0 follows the preset, 1..4 select an independent local override.
        int ViewDistance => 128<<(distanceChoice==0 ? graphicsQuality : distanceChoice-1);
        string ViewLabel => ViewDistance==1024 ? "1 024" : ViewDistance.ToString();
        int preload;
        string PreloadTitle=>preload==1?"Léger":preload==2?"Max":"Auto";
        void CyclePreload()
        {
            preload=(preload+1)%3;
            ApplyVisuals();
            SaveGraphics();
        }
        void CycleDistance()
        {
            distanceChoice=(distanceChoice+1)%5;
            ApplyVisuals();
            SaveGraphics();
        }
        static readonly int UltraPlusId=Shader.PropertyToID("_ValUltraPlus");
        CameraOverrideOption originalColorOption;
        bool screenReflections=true, cloudShadows=true;
        static readonly int[] FrameLimits={60,120,165,240,-1};
        static readonly int GraphicsId=Shader.PropertyToID("_ValGraphics");
        static readonly int HazeId=Shader.PropertyToID("_ValHaze");
        static readonly int WaterId=Shader.PropertyToID("_ValWater");
        static readonly int VisualsId=Shader.PropertyToID("_ValVisuals");
        static readonly int AuroraId=Shader.PropertyToID("_ValAurora");
        Texture2D detailAtlas;
        CameraOverrideOption originalDepthOption;
        bool detailEnabled=true, vegetationWind=true;
        float auroraAmount;
        static readonly Vector3 StandardHaze=new Vector3(.69f,.85f,.96f);
        static readonly Vector3[] RegionalHaze={new Vector3(.94f,.78f,.55f),new Vector3(.73f,.48f,.44f),
            new Vector3(.72f,.87f,.98f),new Vector3(.75f,.69f,.91f),new Vector3(.56f,.90f,.88f)};
        readonly UniversalRenderPipelineAsset[] graphicsPipelines=new UniversalRenderPipelineAsset[3];
        readonly VolumeProfile[] graphicsVolumes=new VolumeProfile[3];
        RenderPipelineAsset previousGraphicsOverride;
        Volume graphicsVolume;
        UniversalAdditionalCameraData graphicsCamera;
        bool graphicsInitialized, showFps, bloomEnabled=true, waterEnabled=true, particlesEnabled=true, vSyncEnabled;
        int graphicsQuality,frameLimit=1, fpsFrames;
        float fpsSeconds, averageFps, maxFrameMs, windowMaxFrameMs;
        Vector3 currentHaze=StandardHaze;
        bool GraphicsReady => graphicsPipelines[1]!=null && graphicsPipelines[2]!=null && graphicsVolumes[1]!=null && graphicsVolumes[2]!=null;

        void InitGraphics()
        {
            previousGraphicsOverride=QualitySettings.renderPipeline;
            graphicsPipelines[0]=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            graphicsPipelines[1]=Resources.Load<UniversalRenderPipelineAsset>("ValcraftGraphics/Balanced");
            graphicsPipelines[2]=Resources.Load<UniversalRenderPipelineAsset>("ValcraftGraphics/Ultra");
            graphicsVolumes[1]=Resources.Load<VolumeProfile>("ValcraftGraphics/BalancedBloom");
            graphicsVolumes[2]=Resources.Load<VolumeProfile>("ValcraftGraphics/UltraBloom");
            graphicsCamera=eye.GetUniversalAdditionalCameraData();
            originalDepthOption=graphicsCamera.requiresDepthOption;
            originalColorOption=graphicsCamera.requiresColorOption;
            graphicsVolume=new GameObject("Valcraft - ambiance graphique").AddComponent<Volume>();
            graphicsVolume.transform.SetParent(transform,false);
            graphicsVolume.isGlobal=true;
            graphicsVolume.priority=10;
            graphicsVolume.enabled=false;
            graphicsCamera.volumeLayerMask=1; // Explicitly include the default layer of our global volume.
            graphicsInitialized=true;
            InitWeather();
            int selected=testing ? 0 : Clamp(PlayerPrefs.GetInt(GraphicsPrefs+"Quality",1),0,3);
            if (!testing)
            {
                preload=Clamp(PlayerPrefs.GetInt(GraphicsPrefs+"Preload0551",0),0,2);
                distanceChoice=Clamp(PlayerPrefs.GetInt(GraphicsPrefs+"View038",0),0,4);
                detailEnabled=PlayerPrefs.GetInt(GraphicsPrefs+"Detail017",1)!=0;
                screenReflections=PlayerPrefs.GetInt(GraphicsPrefs+"Reflections020",1)!=0;
                cloudShadows=PlayerPrefs.GetInt(GraphicsPrefs+"Clouds020",1)!=0;
                vegetationWind=PlayerPrefs.GetInt(GraphicsPrefs+"Wind017",1)!=0;
                showFps=PlayerPrefs.GetInt(GraphicsPrefs+"Fps",0)!=0;
                bloomEnabled=PlayerPrefs.GetInt(GraphicsPrefs+"Bloom",1)!=0;
                waterEnabled=PlayerPrefs.GetInt(GraphicsPrefs+"Water",1)!=0;
                shaftsEnabled=PlayerPrefs.GetInt(GraphicsPrefs+"Shafts",1)!=0;
                particlesEnabled=PlayerPrefs.GetInt(GraphicsPrefs+"Particles",1)!=0;
                vSyncEnabled=PlayerPrefs.GetInt(GraphicsPrefs+"VSync",0)!=0;
                frameLimit=Clamp(PlayerPrefs.GetInt(GraphicsPrefs+"FrameLimit",1),0,FrameLimits.Length-1);
            }
            // The original suite uses Classic unless an explicit graphics level is requested.
            foreach (string arg in Environment.GetCommandLineArgs())
                if (arg.StartsWith("-valcraftGraphics=",StringComparison.Ordinal) &&
                    int.TryParse(arg.Substring("-valcraftGraphics=".Length),out int requested))
                    selected=Clamp(requested,0,3);
            if (!GraphicsReady) Debug.LogWarning("Valcraft: graphics presets missing. Classic remains available; run Valcraft/Configurer URP.");
            ApplyGraphics(selected);
            ApplyFrameLimit();
        }

        void ApplyGraphics(int requested)
        {
            int previousQuality=graphicsQuality;
            graphicsQuality=GraphicsReady ? Clamp(requested,0,3) : 0;
            int assetQuality=Min(2,graphicsQuality);
            if (graphicsQuality!=previousQuality) ClearWeatherParticles();
            // Use saved native pipeline assets rather than mutating the user's asset at runtime.
            // The reference mode restores the initial override (usually null).
            var targetPipeline=graphicsQuality==0 ? previousGraphicsOverride : graphicsPipelines[assetQuality];
            if (QualitySettings.renderPipeline!=targetPipeline) QualitySettings.renderPipeline=targetPipeline;
            bool enhanced=graphicsQuality>0;
            graphicsCamera.renderPostProcessing=enhanced && bloomEnabled;
            eye.allowHDR=enhanced && bloomEnabled;
            eye.allowMSAA=true;
            graphicsVolume.enabled=false;
            graphicsVolume.sharedProfile=enhanced ? graphicsVolumes[assetQuality] : null;
            graphicsVolume.enabled=enhanced && bloomEnabled;
            // x=quality, y=emission strength, z=extra corner AO, w=local coloured light gain.
            Shader.SetGlobalVector(GraphicsId,new Vector4(graphicsQuality,
                enhanced && bloomEnabled ? (graphicsQuality>=2 ? .64f : .68f) : 0,
                graphicsQuality>=2 ? .33f : enhanced ? .13f : 0,
                graphicsQuality>=2 ? 1.22f : enhanced ? 1.10f : 1f));
            Shader.SetGlobalFloat(WaterId,enhanced && waterEnabled ? graphicsQuality : 0);
            ApplyVisuals();
            if (!enhanced) Shader.SetGlobalVector(MediumId,Vector4.zero);
            if (!enhanced || !particlesEnabled) StopAmbientParticles();
            if (!enhanced) HideWeather();
            // Re-evaluate the particle budget on a quality change.
            nextParticleSurvey=0;
            if (!enhanced) currentHaze=StandardHaze;
            Shader.SetGlobalVector(HazeId,new Vector4(currentHaze.x,currentHaze.y,currentHaze.z,0));
        }

        void ApplyVisuals()
        {
            bool enhanced=graphicsQuality>0;
            bool detail=enhanced && detailEnabled;
            bool shore=detail && waterEnabled;
            // x = detailed textures and creature scales, y = maximum plant sway in blocks,
            // z = depth-aware water, w reserved. Classic bypasses all additions.
            Shader.SetGlobalVector(VisualsId,new Vector4(detail ? (graphicsQuality>=2 ? 1f : .65f) : 0,
                enhanced && vegetationWind ? (graphicsQuality>=2 ? .11f : .065f) : 0,
                shore ? 1 : 0,0));
            bool plus=graphicsQuality==3;
            bool reflection=plus && screenReflections && waterEnabled;
            graphicsCamera.requiresDepthOption=shore || reflection ? CameraOverrideOption.On : originalDepthOption;
            graphicsCamera.requiresColorOption=reflection ? CameraOverrideOption.On : originalColorOption;
            Shader.SetGlobalVector(UltraPlusId,new Vector4(1,reflection?1:0,plus && cloudShadows?1:0,0));
            Shader.SetGlobalFloat(ViewDistanceId,ViewDistance);
            eye.farClipPlane=Max(400,ViewDistance+192);
            terrain.SetRadius(ChunkMesh.RadiusFor(graphicsQuality,ViewDistance,preload));
            terrain.SetViewDistance(ViewDistance);
            if (!detail) auroraAmount=0;
            Shader.SetGlobalFloat(AuroraId,auroraAmount);
        }
        void ToggleScreenReflections() { screenReflections=!screenReflections; ApplyVisuals(); SaveGraphics(); }
        void ToggleCloudShadows() { cloudShadows=!cloudShadows; ApplyVisuals(); SaveGraphics(); }
        void ToggleDetail() { detailEnabled=!detailEnabled; ApplyVisuals(); SaveGraphics(); }
        void ToggleVegetationWind() { vegetationWind=!vegetationWind; ApplyVisuals(); SaveGraphics(); }

        void SelectGraphics(int quality)
        {
            ApplyGraphics(quality);
            SaveGraphics();
        }
        void ToggleFps() { showFps=!showFps; SaveGraphics(); }
        void ToggleBloom() { bloomEnabled=!bloomEnabled; ApplyGraphics(graphicsQuality); SaveGraphics(); }
        void ToggleWater() { waterEnabled=!waterEnabled; ApplyGraphics(graphicsQuality); SaveGraphics(); }
        void ToggleParticles() { particlesEnabled=!particlesEnabled; if (!particlesEnabled) StopAmbientParticles(); nextParticleSurvey=0; SaveGraphics(); }
        void ToggleVSync() { vSyncEnabled=!vSyncEnabled; ApplyFrameLimit(); SaveGraphics(); }
        void CycleFrameLimit() { frameLimit=(frameLimit+1)%FrameLimits.Length; ApplyFrameLimit(); SaveGraphics(); }
        void ApplyFrameLimit()
        {
            QualitySettings.vSyncCount=vSyncEnabled ? 1 : 0;
            Application.targetFrameRate=vSyncEnabled ? -1 : FrameLimits[frameLimit];
        }
        void SaveGraphics()
        {
            if (testing) return;
            PlayerPrefs.SetInt(GraphicsPrefs+"Quality",graphicsQuality);
            PlayerPrefs.SetInt(GraphicsPrefs+"View038",distanceChoice);
            PlayerPrefs.SetInt(GraphicsPrefs+"Preload0551",preload);
            PlayerPrefs.SetInt(GraphicsPrefs+"Weather",(int)weatherChoice);
            PlayerPrefs.SetInt(GraphicsPrefs+"Fps",showFps?1:0);
            PlayerPrefs.SetInt(GraphicsPrefs+"Detail017",detailEnabled?1:0);
            PlayerPrefs.SetInt(GraphicsPrefs+"Reflections020",screenReflections?1:0);
            PlayerPrefs.SetInt(GraphicsPrefs+"Clouds020",cloudShadows?1:0);
            PlayerPrefs.SetInt(GraphicsPrefs+"Wind017",vegetationWind?1:0);
            PlayerPrefs.SetInt(GraphicsPrefs+"Bloom",bloomEnabled?1:0);
            PlayerPrefs.SetInt(GraphicsPrefs+"Water",waterEnabled?1:0);
            PlayerPrefs.SetInt(GraphicsPrefs+"Shafts",shaftsEnabled?1:0);
            PlayerPrefs.SetInt(GraphicsPrefs+"Particles",particlesEnabled?1:0);
            PlayerPrefs.SetInt(GraphicsPrefs+"VSync",vSyncEnabled?1:0);
            PlayerPrefs.SetInt(GraphicsPrefs+"FrameLimit",frameLimit);
            PlayerPrefs.Save();
        }
        void UpdateGraphics()
        {
            if (!graphicsInitialized) return;
            if (Input.GetKeyDown(KeyCode.F3)) ToggleFps();
            if (lanOptions==null && mode==ScreenMode.Playing && Input.GetKeyDown(KeyCode.F8))
            {
                natureWildlifeEnabled=!natureWildlifeEnabled;
                if (!natureWildlifeEnabled) HideNatureWildlife();
                Notify(natureWildlifeEnabled?"Faune sauvage : active":"Faune sauvage : masquée");
            }
            if (mode==ScreenMode.Playing && graphicsQuality>0 && Input.GetKeyDown(KeyCode.F7))
            {
                CycleWeather(); Notify("Météo : "+WeatherChoices[(int)weatherChoice]);
            }
            fpsSeconds+=Time.unscaledDeltaTime;
            windowMaxFrameMs=Max(windowMaxFrameMs,Time.unscaledDeltaTime*1000);
            fpsFrames++;
            if (fpsSeconds>=.5f)
            {
                averageFps=fpsFrames/Max(.001f,fpsSeconds);
                maxFrameMs=windowMaxFrameMs; windowMaxFrameMs=0;
                fpsSeconds=0; fpsFrames=0;
            }
        }
        void UpdateGraphicsAtmosphere()
        {
            if (!graphicsInitialized || graphicsQuality==0 || valley==null || !eye) return;
            // Blend in/out of a region gradually using the real camera location, including dragon flight.
            // The old sea/sky/terrain fog distances stay aligned; only their shared horizon tint changes.
            Vector3 p=eye.transform.position;
            DepthLight(p,Time.unscaledDeltaTime);
            int region=valley.Region(FloorToInt(p.x),FloorToInt(p.z));
            Vector3 target=region>=0 && region<RegionalHaze.Length ? RegionalHaze[region] : StandardHaze;
            target=Vector3.Lerp(StandardHaze,target,graphicsQuality>=2 ? .85f : .60f);
            currentHaze=Vector3.Lerp(currentHaze,target,1-Exp(-Max(0,Time.unscaledDeltaTime)*2f));
            Shader.SetGlobalVector(HazeId,new Vector4(currentHaze.x,currentHaze.y,currentHaze.z,0));
            UpdateWeather(region,p,Time.unscaledDeltaTime);
            // Cold mountains and the enchanted forest only; a gradual transition at biome borders.
            float auroraTarget=detailEnabled ? (region==2 ? 1f : region==3 ? .55f : 0) : 0;
            auroraAmount=Lerp(auroraAmount,auroraTarget,1-Exp(-Max(0,Time.unscaledDeltaTime)*1.5f));
            Shader.SetGlobalFloat(AuroraId,auroraAmount);
            // Avoid two overlapping particle systems in the same storm; G1 ambience returns after it clears.
            if (immersion<.3f && chamber<.45f && weatherStrength>.15f && weatherChoice!=WeatherChoice.Off && (!testing || weatherCheck)) StopAmbientParticles();
            else UpdateAmbientParticles(region,p);
        }
        void ReleaseGraphics()
        {
            if (!graphicsInitialized) return;
            if (QualitySettings.renderPipeline==graphicsPipelines[1] || QualitySettings.renderPipeline==graphicsPipelines[2])
                QualitySettings.renderPipeline=previousGraphicsOverride;
            Shader.SetGlobalVector(GraphicsId,new Vector4(0,0,0,1));
            Shader.SetGlobalVector(MediumId,Vector4.zero);
            Shader.SetGlobalFloat(WaterId,0);
            Shader.SetGlobalVector(VisualsId,Vector4.zero);
            Shader.SetGlobalFloat(AuroraId,0);
            Shader.SetGlobalFloat(SevenLight,0);
            if (ribbonMaterial) Destroy(ribbonMaterial);
            Shader.SetGlobalVector(UltraPlusId,new Vector4(1,0,0,0));
            Shader.SetGlobalFloat(ViewDistanceId,128);
            if (graphicsCamera) { graphicsCamera.requiresDepthOption=originalDepthOption; graphicsCamera.requiresColorOption=originalColorOption; }
            Shader.SetGlobalVector(HazeId,new Vector4(StandardHaze.x,StandardHaze.y,StandardHaze.z,0));
            StopAmbientParticles();
            ReleaseWeather();
            if (ambientParticleMaterial) Destroy(ambientParticleMaterial);
            graphicsInitialized=false;
        }
        void DrawPerformanceHud()
        {
            if (!showFps) return;
            Frame(20,318,250,116,Glass);
            Text(145,331,averageFps>0 ? $"{averageFps:0} FPS  •  {1000f/averageFps:0.0} ms" : "Mesure…",16,Mint);
            Text(145,349,$"Pic image (0,5 s) : {maxFrameMs:0.0} ms",13,Cream);
            Text(145,367,$"{terrain.Visible} secteurs  •  {terrain.PendingCount} en attente",13,Cream);
            Text(145,384,$"Détail {terrain.StreamRadius*16} m  •  Chargement {terrain.LastStreamMs:0.0} ms",13,Cream);
            Text(145,401,$"Vue {ViewLabel}  •  Horizon {terrain.HorizonCount}  •  File {terrain.HorizonPending}",12,Cream);
            Text(145,419,graphicsQuality==0 || weatherChoice==WeatherChoice.Off ? "Météo désactivée" :
                $"{WeatherNames[(int)weatherKind]}  •  {WeatherChoices[(int)weatherChoice]}",14,Mint);
        }
        void DrawGraphicsMenu()
        {
            Frame(mid-337,61,674,596,Ink);
            Frame(mid-333,65,666,588,RGB(0x152d41));
            Text(mid,100,"GRAPHISMES",30,Cream);
            Text(mid,136,$"Terrain détaillé   {terrain.StreamRadius*Valley.Chunk} blocs      •      Horizon   {ViewLabel} blocs",18,Mint);
            CraftButton(new Rect(mid-308,166,200,45),"CLASSIQUE",MenuAction.GraphicsClassic,true,graphicsQuality==0);
            CraftButton(new Rect(mid-100,166,200,45),"ÉQUILIBRÉ",MenuAction.GraphicsBalanced,GraphicsReady,graphicsQuality==1);
            CraftButton(new Rect(mid+108,166,200,45),"ULTRA",MenuAction.GraphicsUltra,GraphicsReady,graphicsQuality==2);
            Text(mid,234,!GraphicsReady ? "Configurer URP dans Unity pour les autres profils" :
                graphicsQuality==0 ? "Rendu d’origine  •  MSAA 2×  •  ombres 2048" :
                graphicsQuality==1 ? "Eau animée  •  HDR et bloom  •  ombres 2048" :
                graphicsQuality==3 ? "Ultra+  •  Reflets et ombres des nuages  •  MSAA 4×" : "Eau détaillée  •  MSAA 4×  •  ombres 4096",16,Cream);
            CraftButton(new Rect(mid-303,250,170,35),"ULTRA+",MenuAction.GraphicsUltraPlus,GraphicsReady,graphicsQuality==3);
            CraftButton(new Rect(mid-125,250,220,35),"Reflets : "+(screenReflections?"OUI":"NON"),MenuAction.GraphicsReflections,graphicsQuality==3 && waterEnabled);
            CraftButton(new Rect(mid+103,250,200,35),"Nuages : "+(cloudShadows?"OUI":"NON"),MenuAction.GraphicsClouds,graphicsQuality==3);
            CraftButton(new Rect(mid-303,294,294,47),"Bloom : "+(bloomEnabled?"ACTIF":"NON"),MenuAction.GraphicsBloom,graphicsQuality>0);
            CraftButton(new Rect(mid+9,294,294,47),"Eau avancée : "+(waterEnabled?"OUI":"NON"),MenuAction.GraphicsWater,graphicsQuality>0);
            CraftButton(new Rect(mid-303,358,294,47),"FPS [F3] : "+(showFps?"OUI":"NON"),MenuAction.GraphicsFps);
            CraftButton(new Rect(mid+9,358,294,47),"VSync : "+(vSyncEnabled?"OUI":"NON"),MenuAction.GraphicsVSync);
            CraftButton(new Rect(mid-303,422,294,47),"Ambiance : "+(particlesEnabled?"OUI":"NON"),MenuAction.GraphicsParticles,graphicsQuality>0);
            CraftButton(new Rect(mid+9,422,294,47),vSyncEnabled ? "FPS : synchronisés" :
                "Limite FPS : "+(FrameLimits[frameLimit]<0?"ILLIMITÉE":FrameLimits[frameLimit].ToString()),
                MenuAction.GraphicsFrameLimit,!vSyncEnabled);
            CraftButton(new Rect(mid-303,480,294,46),"F7   "+(graphicsQuality==0?"NON (CLASSIQUE)":WeatherChoices[(int)weatherChoice]),
                MenuAction.GraphicsWeather,graphicsQuality>0);
            CraftButton(new Rect(mid+9,480,294,46),"Rayons volumétriques   "+(shaftsEnabled?"OUI":"NON"),MenuAction.Shafts,graphicsQuality>=2);
            CraftButton(new Rect(mid-303,533,294,35),"Détails   "+(detailEnabled?"OUI":"NON"),MenuAction.GraphicsDetail,graphicsQuality>0);
            CraftButton(new Rect(mid+9,533,294,35),"Vent végétal : "+(vegetationWind?"OUI":"NON"),MenuAction.GraphicsWind,graphicsQuality>0);
            CraftButton(new Rect(mid-303,583,194,47),"Vue   "+(distanceChoice==0?"Auto":" "+ViewLabel),MenuAction.GraphicsDistance);
            CraftButton(new Rect(mid-101,583,244,47),"Préchargement   "+PreloadTitle,MenuAction.GraphicsPreload);
            CraftButton(new Rect(mid+151,583,152,47),"RETOUR",MenuAction.Back,true,true);
        }
    }
}
