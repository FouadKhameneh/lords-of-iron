using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MiddleEarth {
    public static class CampaignBuild {
        const string Scene="Assets/Scenes/MiddleEarth.unity";

        [MenuItem("Lords of Iron/Open Campaign Scene")]
        public static void Open(){
            if(UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene);
        }

        [MenuItem("Lords of Iron/Build Windows x64")]
        public static void Windows(){
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Scene)==null)
                throw new InvalidOperationException("Campaign scene failed to import.");
            foreach(string name in new[]{"MarchLine","UnitSprite","WorldSky","ContactShadow","FieldPrecipitation"}){
                Shader shader=Resources.Load<Shader>(name);
                if(shader==null||ShaderUtil.ShaderHasError(shader))
                    throw new InvalidOperationException("Campaign shader failed to import: "+name);
            }
            PlayerSettings.productName="Lords of Iron";
            Directory.CreateDirectory("Builds/Windows");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{Scene},locationPathName="Builds/Windows/LordsOfIron.exe",
                target=BuildTarget.StandaloneWindows64,options=BuildOptions.None
            });
            if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new InvalidOperationException("The Lords of Iron Windows player failed to build.");
        }
    }
}
