using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Babel.EditorTools
{
    /// <summary>Menu Babel > Test de charge: makes and opens the scene Assets/Babel/Scenes/StressTest.unity.</summary>
    public static class StressTestMenu
    {
        const string ScenePath = GreyboxGenerator.SceneFolder + "/StressTest.unity";

        [MenuItem("Babel/Test de charge (grande carte)", false, 40)]
        static void Open()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Camera");
            camGo.tag = "MainCamera";
            camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            var test = new GameObject("Test de charge").AddComponent<StressTest>();

            // Textured walls, floors and wood when a style has already been made (menu Babel > Styles).
            foreach (var folder in new[] { "Style_Babel", "Style_Bureau" })
                foreach (var guid in AssetDatabase.FindAssets("Surface_ t:Material", new[] { "Assets/Babel/Generated/" + folder + "/Materials" }))
                {
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                    if (mat == null || !mat.name.StartsWith("Surface_")) continue;
                    test.surfaces.Add(new StressTest.SurfaceEntry { key = mat.name.Substring("Surface_".Length), material = mat });
                }

            EditorSceneManager.SaveScene(scene, ScenePath);
            Selection.activeGameObject = test.gameObject;
            Debug.Log("Babel : scène de test de charge créée (" + ScenePath + "). Appuie sur Play.");
        }
    }
}
