using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Babel.EditorTools
{
    /// <summary>
    /// Creates one grey prefab per piece of furniture and character (Assets/Babel/Prefabs/Greybox),
    /// then the scene Assets/Babel/Scenes/Floor1_Greybox.unity built from those prefabs.
    /// To swap in a 3D model: open the prefab, put your model inside, delete or hide the grey boxes.
    /// Every copy in the scene updates.
    /// </summary>
    [InitializeOnLoad]
    public static class GreyboxGenerator
    {
        public const string PrefabFolder = "Assets/Babel/Prefabs/Greybox";
        public const string MaterialsFolder = "Assets/Babel/Generated/Materials";
        public const string SceneFolder = "Assets/Babel/Scenes";
        public const string ScenePath = SceneFolder + "/Floor1_Greybox.unity";

        // The first time the project opens, offer to create everything.
        static GreyboxGenerator()
        {
            EditorApplication.delayCall += () =>
            {
                if (SessionState.GetBool("Babel.GreyboxAsked", false)) return;
                SessionState.SetBool("Babel.GreyboxAsked", true);
                if (AssetDatabase.IsValidFolder(PrefabFolder)) return;
                if (EditorUtility.DisplayDialog("Babel",
                    "Créer les prefabs gris (un par meuble et par personnage) et la scène de l'étage 1 ?\n\nTu pourras le refaire avec le menu Babel.",
                    "Créer", "Plus tard"))
                    Generate();
            };
        }

        [MenuItem("Babel/Créer les prefabs gris et la scène", false, 1)]
        public static void Generate()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.IsValidFolder(PrefabFolder) &&
                !EditorUtility.DisplayDialog("Babel", "Les prefabs gris existent déjà. Les recréer ? Les modèles que tu as mis dedans seront perdus.", "Recréer", "Annuler"))
            {
                BuildScene();
                return;
            }
            CreatePrefabs();
            BuildScene();
        }

        [MenuItem("Babel/Reconstruire la scène avec les prefabs", false, 2)]
        public static void RebuildSceneOnly()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!AssetDatabase.IsValidFolder(PrefabFolder)) { CreatePrefabs(); }
            BuildScene();
        }

        internal static void CreatePrefabs()
        {
            EnsureFolder(PrefabFolder);
            EnsureFolder(MaterialsFolder);
            Visuals.Greyscale = true;
            Visuals.ClearCache();
            Visuals.MaterialFactory = SaveMaterial;
            try
            {
                foreach (var piece in Floor1Builder.Pieces)
                {
                    var go = piece.make();
                    go.name = piece.name;
                    PrefabUtility.SaveAsPrefabAsset(go, PrefabPath(piece.name));
                    Object.DestroyImmediate(go);
                }
            }
            finally
            {
                Visuals.MaterialFactory = null;
                Visuals.Greyscale = false;
                Visuals.ClearCache();
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Babel : " + Floor1Builder.Pieces.Length + " prefabs gris créés dans " + PrefabFolder);
        }

        static void BuildScene()
        {
            EnsureFolder(SceneFolder);
            EnsureFolder(MaterialsFolder);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Visuals.Greyscale = true;
            Visuals.ClearCache();
            Visuals.MaterialFactory = SaveMaterial;
            GameObject[] roots;
            try { roots = Floor1Builder.Build(null, InstantiatePiece); }
            finally
            {
                Visuals.MaterialFactory = null;
                Visuals.Greyscale = false;
                Visuals.ClearCache();
            }

            var gm = roots[0].GetComponent<GameManager>();
            gm.writerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath("Character_Monkey"));
            gm.bookkeeperPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath("Character_Bookkeeper"));
            gm.bookPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath("Book"));
            EditorUtility.SetDirty(gm);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<Object>(PrefabFolder);
            Debug.Log("Babel : scène créée (" + ScenePath + "). Appuie sur Play pour jouer.");
        }

        static GameObject InstantiatePiece(string name)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(name));
            return asset != null ? (GameObject)PrefabUtility.InstantiatePrefab(asset) : null;
        }

        static string PrefabPath(string name) { return PrefabFolder + "/" + name + ".prefab"; }

        static Material SaveMaterial(Material m, Color c)
        {
            string path = MaterialsFolder + "/Grey_" + ColorUtility.ToHtmlStringRGB(c) + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
