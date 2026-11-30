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
        public const string RoomSceneFolder = SceneFolder + "/Rooms";
        public const string MeshFolder = "Assets/Babel/Generated/Meshes";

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
            EnsureFolder(MeshFolder);
            Visuals.MeshFactory = SaveMesh;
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
                Visuals.MeshFactory = null;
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
            BuildRoomScenes();
            AddToBuild(ScenePath);
            EditorSceneManager.OpenScene(ScenePath);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<Object>(PrefabFolder);
            Debug.Log("Babel : scène créée (" + ScenePath + "). Appuie sur Play pour jouer.");
        }

        /// <summary>
        /// One scene per room after the main one (Assets/Babel/Scenes/Rooms/Room_municipal...), added to the build:
        /// the game loads each one only when its passage opens. Open a room scene to rework that room by hand.
        /// </summary>
        [MenuItem("Babel/Créer les scènes des salles qui manquent", false, 3)]
        public static void BuildMissingRoomScenesMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var current = EditorSceneManager.GetActiveScene().path;
            BuildRoomScenes();
            if (!string.IsNullOrEmpty(current)) EditorSceneManager.OpenScene(current);
        }

        [MenuItem("Babel/Recréer toutes les scènes des salles (efface ton travail dedans)", false, 4)]
        public static void RebuildRoomScenesMenu()
        {
            if (!EditorUtility.DisplayDialog("Babel", "Recréer les scènes de la bibliothèque municipale, de la bibliothèque des Belmont et des backrooms ?\n\nTout ce que tu y as construit sera perdu.", "Tout recréer", "Annuler")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var current = EditorSceneManager.GetActiveScene().path;
            BuildRoomScenes(true);
            if (!string.IsNullOrEmpty(current)) EditorSceneManager.OpenScene(current);
        }

        /// <summary>Makes the room scenes that don't exist yet (or all of them with `overwrite`). Never touches a scene you built unless asked.</summary>
        public static void BuildRoomScenes(bool overwrite = false)
        {
            if (!AssetDatabase.IsValidFolder(PrefabFolder)) CreatePrefabs();
            EnsureFolder(RoomSceneFolder);
            EnsureFolder(MaterialsFolder);
            foreach (var id in Floor1Builder.RoomIds)
            {
                string path = RoomSceneFolder + "/Room_" + id + ".unity";
                if (!overwrite && File.Exists(path)) { AddToBuild(path); continue; }
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Visuals.Greyscale = true;
                Visuals.ClearCache();
                Visuals.MaterialFactory = SaveMaterial;
                try { Floor1Builder.BuildRoom(id, InstantiatePiece); }
                finally
                {
                    Visuals.MaterialFactory = null;
                    Visuals.Greyscale = false;
                    Visuals.ClearCache();
                }
                EditorSceneManager.SaveScene(scene, path);
                AddToBuild(path);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Babel : scènes des salles prêtes dans " + RoomSceneFolder + " (celles qui existaient déjà n'ont pas été touchées) et ajoutées au build.");
        }

        /// <summary>Adds a scene to File > Build Profiles (Build Settings) if it isn't there, so the game can load it.</summary>
        public static void AddToBuild(string path)
        {
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in list) if (s.path == path) return;
            list.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        static Mesh SaveMesh(Mesh mesh)
        {
            string path = AssetDatabase.GenerateUniqueAssetPath(MeshFolder + "/" + mesh.name + ".asset");
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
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
