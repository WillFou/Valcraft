using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Valcraft;

// Create native URP assets using this editor's own factory instead of guessing YAML
// or shipping package-specific serialized object IDs. Safe to run repeatedly.
public static class ValcraftUrpSetup
{
    const string Folder="Assets/ValcraftRendering";
    const string PipelinePath=Folder+"/ValcraftURP.asset";
    const string RendererPath=Folder+"/ValcraftRenderer.asset";
    const string FactoryRendererPath="Assets/UniversalRenderer.asset";
    const string QualityFolder="Assets/Resources/ValcraftGraphics";

    public static bool GraphicsAssetsReady(UniversalRendererData renderer)
    {
        foreach (var name in new[]{"Balanced","Ultra"})
        {
            var asset=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(QualityFolder+"/"+name+".asset");
            var volume=AssetDatabase.LoadAssetAtPath<VolumeProfile>(QualityFolder+"/"+name+"Bloom.asset");
            if (!asset || !asset.supportsHDR || asset.rendererDataList.Length==0 || asset.rendererDataList[0]!=renderer ||
                !volume || !volume.TryGet<Bloom>(out var bloom) || !bloom.active || !bloom.intensity.overrideState || bloom.intensity.value<=0)
                return false;
        }
        return true;
    }

    static void SetPipelineDefaults(UniversalRenderPipelineAsset pipeline,bool hdr,int msaa,float shadowDistance,int shadowResolution)
    {
        pipeline.supportsHDR=hdr;
        pipeline.msaaSampleCount=msaa;
        pipeline.renderScale=1f;
        pipeline.shadowDistance=shadowDistance;
        // Both profiles retain the same cascade shader variants as the reference pipeline.
        pipeline.shadowCascadeCount=2;
        pipeline.shadowDepthBias=.035f;
        pipeline.shadowNormalBias=.2f;
        pipeline.mainLightShadowmapResolution=shadowResolution;
        pipeline.useSRPBatcher=true;
        var serializedPipeline=new SerializedObject(pipeline);
        SetBool(serializedPipeline,"m_MainLightShadowsSupported",true);
        SetBool(serializedPipeline,"m_SoftShadowsSupported",true);
        serializedPipeline.ApplyModifiedPropertiesWithoutUndo();
    }

    static bool EnsureGraphicsPreset(UniversalRendererData renderer,string name,bool ultra)
    {
        bool changed=false;
        string path=QualityFolder+"/"+name+".asset";
        var asset=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
        if (!asset)
        {
            asset=UniversalRenderPipelineAsset.Create(renderer);
            SetPipelineDefaults(asset,true,ultra ? 4 : 2,ultra ? 105f : 90f,ultra ? 4096 : 2048);
            AssetDatabase.CreateAsset(asset,path);
            changed=true;
        }
        if (asset.rendererDataList.Length==0 || asset.rendererDataList[0]!=renderer || !asset.supportsHDR)
            throw new InvalidOperationException("Invalid Valcraft graphics preset: "+path);
        string volumePath=QualityFolder+"/"+name+"Bloom.asset";
        var volume=AssetDatabase.LoadAssetAtPath<VolumeProfile>(volumePath);
        if (!volume)
        {
            volume=ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(volume,volumePath);
            var bloom=volume.Add<Bloom>(false);
            bloom.name="Valcraft Bloom";
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(ultra ? .24f : .15f);
            bloom.scatter.Override(ultra ? .66f : .58f);
            bloom.highQualityFiltering.Override(ultra);
            bloom.downscale.Override(ultra ? BloomDownscaleMode.Half : BloomDownscaleMode.Quarter);
            bloom.maxIterations.Override(ultra ? 6 : 4);
            AssetDatabase.AddObjectToAsset(bloom,volume);
            EditorUtility.SetDirty(bloom);
            EditorUtility.SetDirty(volume);
            changed=true;
        }
        return changed;
    }

    [InitializeOnLoadMethod]
    static void ScheduleSetup()
    {
        if (!AssetDatabase.IsAssetImportWorkerProcess()) EditorApplication.delayCall+=AutoSetup;
    }

    static void AutoSetup()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall+=AutoSetup;
            return;
        }
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        try { Configure(); }
        catch (Exception ex) { Debug.LogError("Valcraft URP setup: "+ex); }
    }

    [MenuItem("Valcraft/Configurer URP")]
    public static void Configure()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before configuring URP.");
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets","ValcraftRendering");

        var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
        var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
        bool changed=false;
        if (!renderer)
        {
            // LoadBuiltinRendererData calls the native renderer factory, including resource setup.
            // Move the generated renderer asset into our own folder, preserving its GUID.
            if (AssetDatabase.LoadMainAssetAtPath(FactoryRendererPath))
                throw new InvalidOperationException("Assets/UniversalRenderer.asset already exists. Move it before configuring Valcraft URP.");
            var temporaryPipeline=UniversalRenderPipelineAsset.Create();
            try
            {
                renderer=(UniversalRendererData)temporaryPipeline.LoadBuiltinRendererData();
                var error=AssetDatabase.MoveAsset(FactoryRendererPath,RendererPath);
                if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
            }
            finally { UnityEngine.Object.DestroyImmediate(temporaryPipeline); }
            changed=true;
        }

        // The lake reads the opaque depth buffer, never a post-transparent copy.
        if (renderer.copyDepthMode!=CopyDepthMode.AfterOpaques)
        {
            renderer.copyDepthMode=CopyDepthMode.AfterOpaques;
            EditorUtility.SetDirty(renderer);
            changed=true;
        }
        if (!renderer.TryGetRendererFeature<OverlayRendererFeature>(out var feature))
        {
            feature=ScriptableObject.CreateInstance<OverlayRendererFeature>();
            feature.name="Valcraft interface";
            feature.hideFlags=HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(feature,renderer);
            renderer.rendererFeatures.Add(feature);
            // Keep the feature map in sync with the subasset so Unity can repair missing references.
            var serializedRenderer=new SerializedObject(renderer);
            var map=serializedRenderer.FindProperty("m_RendererFeatureMap");
            if (map!=null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature,out string _,out long localId))
            {
                map.arraySize=renderer.rendererFeatures.Count;
                map.GetArrayElementAtIndex(map.arraySize-1).longValue=localId;
                serializedRenderer.ApplyModifiedPropertiesWithoutUndo();
            }
            renderer.SetDirty();
            EditorUtility.SetDirty(renderer);
            EditorUtility.SetDirty(feature);
            changed=true;
        }
        if (!feature.isActive)
        {
            feature.SetActive(true); renderer.SetDirty(); EditorUtility.SetDirty(feature); changed=true;
        }

        if (!pipeline)
        {
            pipeline=UniversalRenderPipelineAsset.Create(renderer);
            // HDR is available for build-time shader variants; Classic still disables HDR on its camera.
            SetPipelineDefaults(pipeline,true,2,75f,2048);
            AssetDatabase.CreateAsset(pipeline,PipelinePath);
            changed=true;
        }
        if (pipeline.rendererDataList.Length==0 || pipeline.rendererDataList[0]!=renderer)
            throw new InvalidOperationException("Valcraft URP asset does not reference its renderer. Check "+PipelinePath);

        // Upgrade the already-generated URP asset in an existing candidate, without changing its other settings.
        if (!pipeline.supportsHDR)
        {
            pipeline.supportsHDR=true;
            EditorUtility.SetDirty(pipeline);
            changed=true;
        }
        if (!AssetDatabase.IsValidFolder(QualityFolder))
        {
            AssetDatabase.CreateFolder("Assets/Resources","ValcraftGraphics");
            changed=true;
        }
        changed|=EnsureGraphicsPreset(renderer,"Balanced",false);
        changed|=EnsureGraphicsPreset(renderer,"Ultra",true);
        if (!GraphicsAssetsReady(renderer)) throw new InvalidOperationException("Valcraft graphics assets are incomplete.");

        // The original project has no per-quality pipeline overrides.
        // A runtime preset is restored on shutdown. Recover our own leftover override if Play was interrupted.
        if (GraphicsSettings.defaultRenderPipeline!=pipeline)
        {
            GraphicsSettings.defaultRenderPipeline=pipeline;
            changed=true;
        }
        if (QualitySettings.renderPipeline!=null && QualitySettings.renderPipeline!=pipeline)
        {
            string overridePath=AssetDatabase.GetAssetPath(QualitySettings.renderPipeline);
            if (overridePath==QualityFolder+"/Balanced.asset" || overridePath==QualityFolder+"/Ultra.asset")
            {
                QualitySettings.renderPipeline=null;
                changed=true;
            }
            else throw new InvalidOperationException("Remove the current Quality Render Pipeline override or select ValcraftURP.");
        }
        if (changed)
        {
            AssetDatabase.SaveAssets();
            Debug.Log("Valcraft URP configured: "+PipelinePath);
        }
    }

    static void SetBool(SerializedObject obj,string name,bool value)
    {
        var property=obj.FindProperty(name);
        if (property==null) throw new InvalidOperationException("Missing URP setting: "+name);
        property.boolValue=value;
    }
}

public sealed class ValcraftUrpBuildGuard : IPreprocessBuildWithReport
{
    public int callbackOrder => -1000;
    public void OnPreprocessBuild(BuildReport report)
    {
        // Build callbacks should validate, not mutate project assets mid-build.
        var pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (!pipeline || pipeline.rendererDataList.Length==0 ||
            !(pipeline.rendererDataList[0] is UniversalRendererData renderer) ||
            !renderer.TryGetRendererFeature<OverlayRendererFeature>(out var feature) || !feature.isActive ||
            !pipeline.supportsHDR || !ValcraftUrpSetup.GraphicsAssetsReady(renderer))
            throw new BuildFailedException("Valcraft requires its URP renderer and graphics presets. Run Valcraft/Configurer URP before building.");
    }
}
