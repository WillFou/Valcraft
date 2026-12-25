using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Valcraft;

public static class ValcraftBuild
{
    const string ScenePath = "Assets/Valcraft.unity";

    [MenuItem("Valcraft/Construire pour Windows")]
    public static void Windows()
    {
        ValcraftUrpSetup.Configure();
        if (!System.IO.File.Exists(ScenePath))
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Valcraft").AddComponent<Game>();
            EditorSceneManager.SaveScene(scene,ScenePath);
            EditorBuildSettings.scenes=new[] { new EditorBuildSettingsScene(ScenePath,true) };
        }

        BuildReport report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=new[] { ScenePath },
            target=BuildTarget.StandaloneWindows64,
            locationPathName="Build/Valcraft.exe"
        });
        if (report.summary.result!=BuildResult.Succeeded)
            throw new System.Exception("Compilation de Valcraft interrompue");
        Debug.Log("VALCRAFT WINDOWS BUILD 0552 PASSED");
    }
}
