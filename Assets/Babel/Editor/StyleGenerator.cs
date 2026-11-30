using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Babel.EditorTools
{
    /// <summary>
    /// Menu Babel > Styles: makes the detailed furniture of one style as prefabs
    /// (Assets/Babel/Prefabs/Style_Babel or Style_Bureau) and a scene of floor 1 dressed in that style
    /// (Assets/Babel/Scenes/Floor1_Babel or Floor1_Bureau), with its wallpaper, floor and ceiling.
    /// The grey prefabs and the grey scene are left as they are.
    /// </summary>
    public static class StyleGenerator
    {
        const string TextureFolder = "Assets/Babel/Art/Textures";
        const string ShaderName = "Babel/World Tiled";

        // Surface key -> (width of one repeat in metres, smoothness).
        static readonly Dictionary<string, Vector2> SurfaceSettings = new Dictionary<string, Vector2>
        {
            { FurnitureStyles.BabelWall, new Vector2(1.6f, 0.05f) },
            { FurnitureStyles.BabelWood, new Vector2(1.0f, 0.35f) },
            { FurnitureStyles.BabelFloor, new Vector2(3.0f, 0.3f) },
            { FurnitureStyles.BabelCeiling, new Vector2(3.0f, 0.02f) },
            { FurnitureStyles.OfficeWall, new Vector2(2.0f, 0.12f) },
            { FurnitureStyles.OfficeFabric, new Vector2(0.8f, 0.02f) },
            { FurnitureStyles.OfficeCarpet, new Vector2(2.0f, 0.0f) },
            { FurnitureStyles.OfficeCeiling, new Vector2(1.2f, 0.05f) },
        };

        [MenuItem("Babel/Styles/Babel classique : prefabs et scène", false, 20)]
        static void MakeBabel() { Generate(FurnitureStyle.Babel); }

        [MenuItem("Babel/Styles/Bureau (Stanley Parable) : prefabs et scène", false, 21)]
        static void MakeOffice() { Generate(FurnitureStyle.Office); }

        public static void Generate(FurnitureStyle style)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!AssetDatabase.IsValidFolder(GreyboxGenerator.PrefabFolder)) GreyboxGenerator.CreatePrefabs();

            string name = FurnitureStyles.FolderName(style);
            string prefabFolder = "Assets/Babel/Prefabs/" + name;
            string generated = "Assets/Babel/Generated/" + name;
            string matFolder = generated + "/Materials";
            string meshFolder = generated + "/Meshes";
            string scenePath = GreyboxGenerator.SceneFolder + "/Floor1_" + (style == FurnitureStyle.Babel ? "Babel" : "Bureau") + ".unity";
            EnsureFolder(prefabFolder);
            EnsureFolder(matFolder);
            // Merged meshes are remade each time: drop the old ones so they don't pile up.
            if (AssetDatabase.IsValidFolder(meshFolder)) AssetDatabase.DeleteAsset(meshFolder);
            EnsureFolder(meshFolder);

            var surfaces = new Dictionary<string, Material>();
            Visuals.Greyscale = false;
            Visuals.ClearCache();
            Visuals.SurfaceFactory = key => SurfaceMaterial(key, matFolder, surfaces);
            Visuals.MaterialFactory = (m, c) => SaveColour(m, c, matFolder);
            Visuals.MeshFactory = m => SaveMesh(m, meshFolder);
            try
            {
                foreach (var piece in FurnitureStyles.Pieces(style))
                {
                    var go = piece.make();
                    go.name = piece.name;
                    PrefabUtility.SaveAsPrefabAsset(go, prefabFolder + "/" + piece.name + ".prefab");
                    Object.DestroyImmediate(go);
                }
                AssetDatabase.SaveAssets();

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var roots = Floor1Builder.Build(null, piece => Instantiate(prefabFolder, piece));
                Dress(roots[1].transform, style, matFolder, surfaces);
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = FurnitureStyles.Ambient(style);

                var gm = roots[0].GetComponent<GameManager>();
                gm.writerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GreyboxGenerator.PrefabFolder + "/Character_Monkey.prefab");
                gm.bookkeeperPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GreyboxGenerator.PrefabFolder + "/Character_Bookkeeper.prefab");
                gm.bookPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabFolder + "/Book.prefab");
                EditorUtility.SetDirty(gm);

                EditorSceneManager.SaveScene(scene, scenePath);
                AssetDatabase.SaveAssets();
                GreyboxGenerator.AddToBuild(scenePath);
                if (!System.IO.File.Exists(GreyboxGenerator.RoomSceneFolder + "/Room_municipal.unity"))
                {
                    GreyboxGenerator.BuildRoomScenes();
                    EditorSceneManager.OpenScene(scenePath);
                }
                Debug.Log("Babel : style « " + name + " » créé. Prefabs dans " + prefabFolder + ", scène " + scenePath + ".");
            }
            finally
            {
                Visuals.SurfaceFactory = null;
                Visuals.MaterialFactory = null;
                Visuals.MeshFactory = null;
                Visuals.ClearCache();
            }
        }

        /// <summary>The style's prefab when it has one, otherwise the grey prefab.</summary>
        static GameObject Instantiate(string prefabFolder, string piece)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabFolder + "/" + piece + ".prefab");
            if (asset == null) asset = AssetDatabase.LoadAssetAtPath<GameObject>(GreyboxGenerator.PrefabFolder + "/" + piece + ".prefab");
            return asset != null ? (GameObject)PrefabUtility.InstantiatePrefab(asset) : null;
        }

        /// <summary>Puts wallpaper on every wall and on the pillar, and the style's floor and ceiling.</summary>
        static void Dress(Transform floorRoot, FurnitureStyle style, string matFolder, Dictionary<string, Material> surfaces)
        {
            var wall = SurfaceMaterial(FurnitureStyles.WallSurface(style), matFolder, surfaces);
            var floor = SurfaceMaterial(FurnitureStyles.FloorSurface(style), matFolder, surfaces);
            var ceiling = SurfaceMaterial(FurnitureStyles.CeilingSurface(style), matFolder, surfaces);
            foreach (var r in floorRoot.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (PrefabUtility.IsPartOfPrefabInstance(r) && !IsPillarBody(r)) continue;
                var room = r.GetComponentInParent<Room>();
                if (room != null && room.roomId != "main") continue; // the other rooms keep their own look
                string n = r.gameObject.name.ToLowerInvariant();
                Material m = null;
                if (n.Contains("wall") || n.Contains("lintel") || n.Contains("shaft") || IsPillarBody(r)) m = wall;
                else if (n == "floor") m = floor;
                else if (n.Contains("ceiling")) m = ceiling;
                if (m != null) r.sharedMaterial = m;
            }
            foreach (var l in floorRoot.GetComponentsInChildren<Light>(true))
                if (!PrefabUtility.IsPartOfPrefabInstance(l)) l.color = FurnitureStyles.LightColor(style);
        }

        static bool IsPillarBody(Renderer r)
        {
            return r.gameObject.name == "Body" && r.transform.parent != null && r.transform.parent.name == "Pillar";
        }

        // ---------- assets ----------

        static Material SurfaceMaterial(string key, string matFolder, Dictionary<string, Material> made)
        {
            Material m;
            if (made.TryGetValue(key, out m)) return m;
            Vector2 settings;
            if (!SurfaceSettings.TryGetValue(key, out settings)) return null;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "/" + key + ".png");
            var shader = Shader.Find(ShaderName);
            if (tex == null || shader == null)
            {
                Debug.LogWarning("Babel : texture « " + key + " » ou shader « " + ShaderName + " » introuvable, couleur unie à la place.");
                made[key] = null;
                return null;
            }
            string path = matFolder + "/Surface_" + key + ".mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            m.SetTexture("_MainTex", tex);
            m.SetFloat("_TileSize", settings.x);
            m.SetFloat("_Glossiness", settings.y);
            EditorUtility.SetDirty(m);
            made[key] = m;
            return m;
        }

        static Material SaveColour(Material m, Color c, string matFolder)
        {
            string path = matFolder + "/Colour_" + ColorUtility.ToHtmlStringRGB(c) + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static Mesh SaveMesh(Mesh mesh, string meshFolder)
        {
            string path = AssetDatabase.GenerateUniqueAssetPath(meshFolder + "/" + mesh.name + ".asset");
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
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
