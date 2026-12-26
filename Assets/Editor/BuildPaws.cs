using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Paws.Editor {
public static class BuildPaws {
    public const string Scene="Assets/Scenes/Start.unity";
    static void Configure(){
        PlayerSettings.companyName="HajimiStudio";
        PlayerSettings.productName="Five Paws";
        PlayerSettings.bundleVersion="0.4.0";
        PlayerSettings.defaultScreenWidth=1280;
        PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.runInBackground=true;
        EditorSettings.defaultBehaviorMode=EditorBehaviorMode.Mode2D;
        if(!AssetDatabase.IsValidFolder("Assets/Scenes"))AssetDatabase.CreateFolder("Assets","Scenes");
        var doc=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/Routes.json");
        if(!doc||JsonUtility.FromJson<Atlas>(doc.text).maps.Length!=10)throw new Exception("Routes import failure");
        if(!File.Exists(Scene))throw new FileNotFoundException(Scene);
        for(int i=0;i<10;i++)if(!StageLayout.Template(i))throw new Exception("未同步场景 "+StageLayout.Key(i));
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
        AssetDatabase.SaveAssets();
    }
    static void Build(bool qa){
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        Configure();
        var folder=Directory.GetParent(Application.dataPath).Parent.FullName;
        var target=Path.Combine(folder,qa?"Validation":"Windows","FivePaws.exe");
        var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{Scene},target=BuildTarget.StandaloneWindows64,locationPathName=target,
            options=BuildOptions.None,extraScriptingDefines=qa?new[]{"PAWS_REPLAY"}:new string[0]
        });
        Debug.Log("WINDOWS "+target+" "+rep.summary.result+" bytes="+rep.summary.totalSize+" errors="+rep.summary.totalErrors);
        if(rep.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed");
    }
    public static void TestBuild(){Build(true);}
    public static void Release(){Build(false);}
}
[InitializeOnLoad]
static class FirstScene {
    static FirstScene(){
        if(!Application.isBatchMode)EditorApplication.delayCall+=()=>{
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(scene.path==""&&!scene.isDirty&&File.Exists(BuildPaws.Scene)&&!EditorApplication.isPlayingOrWillChangePlaymode)
                EditorSceneManager.OpenScene(BuildPaws.Scene);
        };
    }
}
}
