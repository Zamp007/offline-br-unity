#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OfflineBR.EditorTools
{
    public static class OfflineBRMenu
    {
        [MenuItem("Tools/Offline BR/Criar e Abrir Cena Offline")]
        public static void CreateAndOpenOfflineScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var boot = new GameObject("OfflineBR_Bootstrap");
            boot.AddComponent<AutoSceneBootstrap>();

            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            string scenePath = "Assets/Scenes/OfflineIsland.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.Refresh();
            Debug.Log("[OfflineBR] Cena criada em " + scenePath + ". Clique em Play para jogar offline!");
        }
    }
}
#endif
