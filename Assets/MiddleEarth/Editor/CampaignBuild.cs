using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MiddleEarth {
    public static class CampaignBuild {
        const string Scene="Assets/Scenes/MiddleEarth.unity";

        [MenuItem("Middle-earth/Open Campaign Scene")]
        public static void Open(){
            if(UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Scene);
        }

        [MenuItem("Middle-earth/Build Windows x64")]
        public static void Windows(){
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Scene)==null)
                throw new InvalidOperationException("Campaign scene failed to import.");
            foreach(string name in new[]{"CampaignTerrain","TerrainScenery","MarchLine","FieldLit","WorldSky","ContactShadow","FieldPrecipitation","MedievalProps","DistantSettlement"}){
                Shader shader=Resources.Load<Shader>(name);
                if(shader==null||ShaderUtil.ShaderHasError(shader))
                    throw new InvalidOperationException("Campaign shader failed to import: "+name);
            }
            PlayerSettings.productName="Middle-earth";
            Directory.CreateDirectory("Builds/Windows");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{Scene},locationPathName="Builds/Windows/MiddleEarth.exe",
                target=BuildTarget.StandaloneWindows64,options=BuildOptions.None
            });
            if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new InvalidOperationException("The Middle-earth Windows player failed to build.");
        }
    }
}
