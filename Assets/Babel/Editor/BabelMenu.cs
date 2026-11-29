using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Babel.EditorTools
{
    /// <summary>The Babel menu in Unity's top bar.</summary>
    public static class BabelMenu
    {
        const string GeneratedFolder = "Assets/Babel/Generated";
        const string MaterialsFolder = GeneratedFolder + "/Materials";

        [MenuItem("Babel/Construire l'étage 1 dans la scène", false, 0)]
        static void BuildFloor1()
        {
            if (Object.FindObjectsByType<GameManager>(FindObjectsSortMode.None).Length > 0 &&
                !EditorUtility.DisplayDialog("Babel", "La scène contient déjà un Game Manager. Construire quand même un deuxième étage 1 ?", "Construire", "Annuler"))
                return;

            EnsureFolder(MaterialsFolder);
            Visuals.MaterialFactory = SaveMaterial;
            GameObject[] roots;
            try { roots = Floor1Builder.Build(FindConfigAsset()); }
            finally { Visuals.MaterialFactory = null; AssetDatabase.SaveAssets(); }

            foreach (var r in roots) Undo.RegisterCreatedObjectUndo(r, "Construire l'étage 1");
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Selection.activeObject = roots[0];
            Debug.Log("Babel : étage 1 construit. Appuie sur Play pour jouer, ou modifie les objets dans la scène.");
        }

        [MenuItem("Babel/Créer un Game Config", false, 20)]
        static void CreateConfig()
        {
            EnsureFolder("Assets/Babel");
            var cfg = ScriptableObject.CreateInstance<GameConfig>();
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/Babel/BabelGameConfig.asset");
            AssetDatabase.CreateAsset(cfg, path);
            AssetDatabase.SaveAssets();

            var gms = Object.FindObjectsByType<GameManager>(FindObjectsSortMode.None);
            foreach (var gm in gms)
            {
                Undo.RecordObject(gm, "Relier le Game Config");
                gm.SetConfig(cfg);
                EditorUtility.SetDirty(gm);
            }
            foreach (var b in Object.FindObjectsByType<BabelBootstrap>(FindObjectsSortMode.None))
            {
                Undo.RecordObject(b, "Relier le Game Config");
                b.config = cfg;
                EditorUtility.SetDirty(b);
            }
            Selection.activeObject = cfg;
            Debug.Log("Babel : Game Config créé dans " + path + (gms.Length > 0 ? " et relié au Game Manager." : "."));
        }

        [MenuItem("Babel/Effacer la sauvegarde", false, 40)]
        static void EraseSave()
        {
            string path = SavePath();
            if (!File.Exists(path)) { EditorUtility.DisplayDialog("Babel", "Aucune sauvegarde à effacer.\n" + path, "OK"); return; }
            if (!EditorUtility.DisplayDialog("Babel", "Effacer la sauvegarde ?\n" + path, "Effacer", "Annuler")) return;
            if (Application.isPlaying && GameManager.Instance != null) GameManager.Instance.EraseSaveAndRestart();
            else File.Delete(path);
            Debug.Log("Babel : sauvegarde effacée.");
        }

        [MenuItem("Babel/Ouvrir le dossier de sauvegarde", false, 41)]
        static void OpenSaveFolder() { EditorUtility.RevealInFinder(Application.persistentDataPath); }

        [MenuItem("Babel/Renuméroter bureaux et étagères", false, 60)]
        static void Renumber()
        {
            var gms = Object.FindObjectsByType<GameManager>(FindObjectsSortMode.None);
            if (gms.Length == 0) { EditorUtility.DisplayDialog("Babel", "Il faut un Game Manager dans la scène.", "OK"); return; }
            gms[0].RenumberWorld();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        // ---------- helpers ----------

        static string SavePath()
        {
            var cfg = FindConfigAsset();
            var gms = Object.FindObjectsByType<GameManager>(FindObjectsSortMode.None);
            if (gms.Length > 0 && gms[0].Config != null) cfg = gms[0].Config;
            return Path.Combine(Application.persistentDataPath, cfg != null ? cfg.saveFileName : "babel-save.json");
        }

        static GameConfig FindConfigAsset()
        {
            var b = Object.FindObjectsByType<BabelBootstrap>(FindObjectsSortMode.None);
            if (b.Length > 0 && b[0].config != null) return b[0].config;
            return null;
        }

        static Material SaveMaterial(Material m, Color c)
        {
            string path = MaterialsFolder + "/Babel_" + ColorUtility.ToHtmlStringRGB(c) + ".mat";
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
