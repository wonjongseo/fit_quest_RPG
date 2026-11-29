using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace FitQuest.Editor
{
    [InitializeOnLoad]
    public static class AdventureSceneBuilder
    {
        static AdventureSceneBuilder(){EditorApplication.update+=Requested;}
        private static void Requested()
        {
            const string file="Temp/fitquest-build-adventure-scene.request";
            if(!File.Exists(file)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;return;}
            File.Delete(file);Build();
        }
        [MenuItem("Tools/FitQuest/Build Adventure Scene")]
        public static void Build()
        {
            if(EditorApplication.isPlaying)return;
            Directory.CreateDirectory("Backups/BeforeAdventure");
            const string main="Assets/_Project/Scenes/Main.unity";
            if(!File.Exists("Backups/BeforeAdventure/Main.unity"))File.Copy(main,"Backups/BeforeAdventure/Main.unity");
            AdventureAssetImporter.Import();
            var scene=EditorSceneManager.OpenScene(main);
            var view=UnityEngine.Object.FindAnyObjectByType<GameView>();
            LocalizationService.SetLanguage("ko");new AdventureUI(view);
            var camera=Camera.main;if(camera!=null&&camera.GetComponent<AudioListener>()==null)camera.gameObject.AddComponent<AudioListener>();
            PrefabUtility.SaveAsPrefabAsset(view.gameObject,"Assets/_Project/Prefabs/AdventureCanvas.prefab");
            PrefabUtility.SaveAsPrefabAsset(view.Hero.gameObject,"Assets/_Project/Prefabs/Adventurer.prefab");
            PrefabUtility.SaveAsPrefabAsset(view.Enemy.gameObject,"Assets/_Project/Prefabs/ForestSlime.prefab");
            EditorSceneManager.SaveScene(scene,main);AssetDatabase.SaveAssets();Debug.Log("FITQUEST_ADVENTURE_SCENE_SAVED");
        }
    }
}
